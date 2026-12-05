using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.TimeClock;
using ProBix.Model.TimeClock;
using ProBix.Repository;
using System.Security.Claims;

using ProBix.Service;
using ProBix.Service.Access;

namespace ProBix.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class HolidayController : ControllerBase
    {
        private readonly IRepository<Holiday> _holidayRepository;
        private readonly AppDbContext _db;

        public HolidayController(IRepository<Holiday> holidayRepository, AppDbContext db)
        {
            _holidayRepository = holidayRepository;
            _db = db;
        }

        /// <summary>
        /// GET /api/Holiday?year=2026
        /// Returns all holidays for the given year, including recurring ones.
        /// </summary>
        [HttpGet]
        [SelfService("holiday calendar is visible to every employee")]
        public async Task<IActionResult> GetHolidays([FromQuery] int? year)
        {
            try
            {
                var targetYear = year ?? DateTime.UtcNow.Year;

                // Build the year's date range in Unix ms
                var yearStart = new DateTimeOffset(targetYear, 1, 1, 0, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds();
                var yearEnd   = new DateTimeOffset(targetYear + 1, 1, 1, 0, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds();

                var allHolidays = await _db.Holidays.ToListAsync();

                // Include holidays whose exact date falls in the year OR
                // recurring holidays whose month/day falls within the year
                var result = allHolidays.Where(h =>
                {
                    var hDate = DateTimeOffset.FromUnixTimeMilliseconds(h.Date).UtcDateTime;

                    if (h.IsRecurringYearly)
                    {
                        // Create an instance for the target year
                        return hDate.Month >= 1 && hDate.Month <= 12; // always match month/day
                    }
                    else
                    {
                        return h.Date >= yearStart && h.Date < yearEnd;
                    }
                }).Select(h =>
                {
                    var hDate = DateTimeOffset.FromUnixTimeMilliseconds(h.Date).UtcDateTime;
                    long displayDate = h.IsRecurringYearly
                        ? new DateTimeOffset(targetYear, hDate.Month, hDate.Day, 0, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds()
                        : h.Date;

                    return new
                    {
                        h.Id,
                        h.Name,
                        h.Description,
                        h.HolidayType,
                        h.IsRecurringYearly,
                        date = displayDate,
                        originalDate = h.Date
                    };
                }).OrderBy(h => h.date).ToList();

                return Ok(new { success = true, data = result });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        /// <summary>
        /// GET /api/Holiday/dates?year=2026
        /// Returns a flat list of Unix ms timestamps for all holiday dates in the year.
        /// Used by the frontend to disable dates in the date-picker.
        /// </summary>
        [HttpGet("dates")]
        [SelfService("holiday calendar is visible to every employee")]
        public async Task<IActionResult> GetHolidayDates([FromQuery] int? year)
        {
            try
            {
                var targetYear = year ?? DateTime.UtcNow.Year;

                var yearStart = new DateTimeOffset(targetYear, 1, 1, 0, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds();
                var yearEnd   = new DateTimeOffset(targetYear + 1, 1, 1, 0, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds();

                var allHolidays = await _db.Holidays.ToListAsync();

                var dates = allHolidays
                    .Where(h =>
                    {
                        var hDate = DateTimeOffset.FromUnixTimeMilliseconds(h.Date).UtcDateTime;
                        if (h.IsRecurringYearly) return true;
                        return h.Date >= yearStart && h.Date < yearEnd;
                    })
                    .Select(h =>
                    {
                        var hDate = DateTimeOffset.FromUnixTimeMilliseconds(h.Date).UtcDateTime;
                        return h.IsRecurringYearly
                            ? new DateTimeOffset(targetYear, hDate.Month, hDate.Day, 0, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds()
                            : h.Date;
                    })
                    .Distinct()
                    .OrderBy(d => d)
                    .ToList();

                return Ok(new { success = true, data = dates });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        /// <summary>
        /// POST /api/Holiday — create a new holiday
        /// </summary>
        [HttpPost]
        [RequirePermission("holiday")]
        public async Task<IActionResult> CreateHoliday([FromBody] HolidayRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                    return BadRequest(new { success = false, message = "Invalid data.", errors = ModelState });

                var createdHolidays = new List<Holiday>();
                
                var startDate = DateTimeOffset.FromUnixTimeMilliseconds(request.Date).UtcDateTime.Date;
                var endDate = request.EndDate.HasValue 
                    ? DateTimeOffset.FromUnixTimeMilliseconds(request.EndDate.Value).UtcDateTime.Date 
                    : startDate;

                if (endDate < startDate)
                    endDate = startDate; // fallback

                for (var d = startDate; d <= endDate; d = d.AddDays(1))
                {
                    var holiday = new Holiday
                    {
                        Name              = request.Name,
                        Date              = new DateTimeOffset(d, TimeSpan.Zero).ToUnixTimeMilliseconds(),
                        IsRecurringYearly = request.IsRecurringYearly,
                        HolidayType       = request.HolidayType,
                        Description       = request.Description
                    };

                    var created = await _holidayRepository.AddAsync(holiday);
                    createdHolidays.Add(created);
                }

                return Ok(new { success = true, data = createdHolidays.First() }); // frontend typically expects single object, but we just return the first
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        /// <summary>
        /// PUT /api/Holiday/{id} — update a holiday
        /// </summary>
        [HttpPut("{id}")]
        [RequirePermission("holiday")]
        public async Task<IActionResult> UpdateHoliday(int id, [FromBody] HolidayRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                    return BadRequest(new { success = false, message = "Invalid data.", errors = ModelState });

                var existing = await _holidayRepository.GetByIdAsync(id);
                if (existing == null)
                    return Ok(new { success = false, message = "Holiday not found." });

                existing.Name              = request.Name;
                existing.Date              = request.Date;
                existing.IsRecurringYearly = request.IsRecurringYearly;
                existing.HolidayType       = request.HolidayType;
                existing.Description       = request.Description;

                var updated = await _holidayRepository.UpdateAsync(existing);
                return Ok(new { success = true, data = updated });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        /// <summary>
        /// DELETE /api/Holiday/{id} — delete a holiday
        /// </summary>
        [HttpDelete("{id}")]
        [RequirePermission("holiday")]
        public async Task<IActionResult> DeleteHoliday(int id)
        {
            try
            {
                var existing = await _holidayRepository.GetByIdAsync(id);
                if (existing == null)
                    return Ok(new { success = false, message = "Holiday not found." });

                await _holidayRepository.DeleteAsync(existing);
                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        /// <summary>
        /// GET /api/Holiday/check?date=1753574400000
        /// Check if a specific Unix ms date is a holiday. Returns holiday info or null.
        /// </summary>
        [HttpGet("check")]
        [SelfService("holiday calendar is visible to every employee")]
        public async Task<IActionResult> CheckHoliday([FromQuery] long date)
        {
            try
            {
                var checkDate = DateTimeOffset.FromUnixTimeMilliseconds(date).UtcDateTime;
                var dayStart  = new DateTimeOffset(checkDate.Year, checkDate.Month, checkDate.Day, 0, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds();
                var dayEnd    = new DateTimeOffset(checkDate.Year, checkDate.Month, checkDate.Day, 23, 59, 59, 999, TimeSpan.Zero).ToUnixTimeMilliseconds();

                var allHolidays = await _db.Holidays.ToListAsync();

                var match = allHolidays.FirstOrDefault(h =>
                {
                    var hDate = DateTimeOffset.FromUnixTimeMilliseconds(h.Date).UtcDateTime;
                    if (h.IsRecurringYearly)
                        return hDate.Month == checkDate.Month && hDate.Day == checkDate.Day;
                    return h.Date >= dayStart && h.Date <= dayEnd;
                });

                return Ok(new { success = true, isHoliday = match != null, data = match });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }
    }
}
