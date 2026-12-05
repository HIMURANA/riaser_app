using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using ProBix.Entity.TimeClock;
using ProBix.Hubs;
using ProBix.Repository;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using System;
using System.Linq;
using System.Threading.Tasks;

using ProBix.Service;
using ProBix.Service.Access;

namespace ProBix.Controllers
{
    public class PunchRequestDto
    {
        public EManualPunchRequestType RequestType { get; set; }
        public decimal? Latitude { get; set; }
        public decimal? Longitude { get; set; }
        public string? Note { get; set; }
    }

    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ManualPunchRequestController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IHubContext<TimeClockHub> _hub;

        public ManualPunchRequestController(AppDbContext db, IHubContext<TimeClockHub> hub)
        {
            _db = db;
            _hub = hub;
        }

        [HttpGet("my-pending")]
        [SelfService("own manual punch requests")]
        public async Task<IActionResult> GetMyPending()
        {
            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdStr, out int userId)) return Unauthorized();

            await CancelExpiredRequestsAsync();

            var todayStart = new DateTimeOffset(DateTime.UtcNow.Date).ToUnixTimeMilliseconds();

            var requests = await _db.ManualPunchRequests
                .Where(r => r.UserId == userId && r.Status == EPunchRequestStatus.Pending && r.RequestTime >= todayStart)
                .ToListAsync();

            return Ok(new { success = true, data = requests });
        }

        [HttpGet("all-pending")]
        [RequirePermission(AccessKeys.AttendanceSheet)]
        public async Task<IActionResult> GetAllPending()
        {
            await CancelExpiredRequestsAsync();

            var requests = await _db.ManualPunchRequests
                .Include(r => r.User)
                .Where(r => r.Status == EPunchRequestStatus.Pending)
                .OrderByDescending(r => r.RequestTime)
                .ToListAsync();

            return Ok(new { success = true, data = requests });
        }

        [HttpPost("request")]
        [SelfService("own manual punch requests")]
        public async Task<IActionResult> CreateRequest([FromBody] PunchRequestDto dto)
        {
            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdStr, out int userId)) return Unauthorized();

            // Cancel any existing pending requests for this type for this user today
            var todayStart = new DateTimeOffset(DateTime.UtcNow.Date).ToUnixTimeMilliseconds();
            var existing = await _db.ManualPunchRequests
                .Where(r => r.UserId == userId && r.RequestType == dto.RequestType && r.Status == EPunchRequestStatus.Pending && r.RequestTime >= todayStart)
                .ToListAsync();
            
            foreach (var req in existing) req.Status = EPunchRequestStatus.Cancelled;

            var newRequest = new ManualPunchRequest
            {
                UserId = userId,
                RequestType = dto.RequestType,
                Status = EPunchRequestStatus.Pending,
                RequestTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                Latitude = dto.Latitude,
                Longitude = dto.Longitude,
                Note = dto.Note,
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
            };

            _db.ManualPunchRequests.Add(newRequest);
            await _db.SaveChangesAsync();

            await BroadcastPendingRequestsAsync();

            return Ok(new { success = true, data = newRequest });
        }

        [HttpPost("{id}/approve")]
        [RequirePermission(AccessKeys.AttendanceSheet)]
        public async Task<IActionResult> ApproveRequest(int id)
        {
            var approverIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(approverIdStr, out int approverId)) return Unauthorized();

            var request = await _db.ManualPunchRequests.FirstOrDefaultAsync(r => r.Id == id);
            if (request == null) return Ok(new { success = false, message = "Request not found" });

            if (request.Status != EPunchRequestStatus.Pending)
                return Ok(new { success = false, message = "Request is not pending." });

            var twoHoursAgo = DateTimeOffset.UtcNow.AddHours(-2).ToUnixTimeMilliseconds();
            if (request.RequestTime < twoHoursAgo)
            {
                request.Status = EPunchRequestStatus.Cancelled;
                await _db.SaveChangesAsync();
                await BroadcastPendingRequestsAsync();
                return Ok(new { success = false, message = "Request expired (older than 2 hours) and was cancelled automatically." });
            }

            request.Status = EPunchRequestStatus.Approved;
            request.ApprovedBy = approverId;
            request.ApprovedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            // Apply to TimeClock
            var requestLocalTime = DateTimeOffset.FromUnixTimeMilliseconds(request.RequestTime).ToLocalTime().DateTime;
            var todayStart = new DateTimeOffset(requestLocalTime.Date).ToUnixTimeMilliseconds();
            var todayEnd = new DateTimeOffset(requestLocalTime.Date.AddDays(1)).ToUnixTimeMilliseconds();

            var tc = await _db.TimeClock
                .Include(t => t.TimeClockEvents)
                .Where(t => t.UserId == request.UserId && (t.ClockStartTime >= todayStart || t.PreClockTime >= todayStart) && (t.ClockStartTime < todayEnd || t.PreClockTime < todayEnd))
                .OrderByDescending(t => t.Id)
                .FirstOrDefaultAsync();

            bool isClosed = tc != null && tc.ClockEndTime.HasValue;

            if (request.RequestType == EManualPunchRequestType.PreClockIn)
            {
                if (tc == null || isClosed)
                {
                    tc = new TimeClock { UserId = request.UserId, PreClockTime = request.RequestTime };
                    _db.TimeClock.Add(tc);
                }
                else if (!tc.PreClockTime.HasValue) tc.PreClockTime = request.RequestTime;
            }
            else if (request.RequestType == EManualPunchRequestType.ClockIn)
            {
                if (tc == null || isClosed)
                {
                    tc = new TimeClock { UserId = request.UserId, ClockStartTime = request.RequestTime, ClockinLatitude = request.Latitude, ClockinLongitude = request.Longitude, ClockInRequestIp = request.IpAddress };
                    _db.TimeClock.Add(tc);
                }
                else if (!tc.ClockStartTime.HasValue)
                {
                    tc.ClockStartTime = request.RequestTime;
                    tc.ClockinLatitude = request.Latitude;
                    tc.ClockinLongitude = request.Longitude;
                    tc.ClockInRequestIp = request.IpAddress;
                }
            }
            else if (request.RequestType == EManualPunchRequestType.ClockOut)
            {
                if (tc != null && !tc.ClockEndTime.HasValue)
                {
                    tc.ClockEndTime = request.RequestTime;
                    tc.ClockoutLatitude = request.Latitude;
                    tc.ClockoutLongitude = request.Longitude;
                    tc.ClockoutRequestIp = request.IpAddress;
                    tc.TotalClockDuration = tc.ClockStartTime.HasValue ? (int)(tc.ClockEndTime.Value - tc.ClockStartTime.Value) : null;
                    tc.TotalBreakDuration = tc.TimeClockEvents?.Where(e => e.BreakStartTime.HasValue && e.BreakEndTime.HasValue).Sum(e => (int)(e.BreakEndTime.Value - e.BreakStartTime.Value));
                    tc.TotalBreakTaken = tc.TimeClockEvents?.Count(e => e.BreakStartTime.HasValue && e.BreakEndTime.HasValue);
                }
            }
            else if (request.RequestType == EManualPunchRequestType.BreakIn)
            {
                if (tc != null && !isClosed)
                {
                    if (tc.TimeClockEvents == null) tc.TimeClockEvents = new List<TimeClockEvent>();
                    tc.TimeClockEvents.Add(new TimeClockEvent { BreakStartTime = request.RequestTime, Note = request.Note });
                }
            }
            else if (request.RequestType == EManualPunchRequestType.BreakOut)
            {
                if (tc != null)
                {
                    var openBreak = tc.TimeClockEvents?.FirstOrDefault(e => e.BreakStartTime.HasValue && !e.BreakEndTime.HasValue);
                    if (openBreak != null)
                    {
                        openBreak.BreakEndTime = request.RequestTime;
                        openBreak.TotalBreakDuration = (int)(openBreak.BreakEndTime.Value - openBreak.BreakStartTime.Value);
                    }
                }
            }

            await _db.SaveChangesAsync();

            // Broadcast SignalR Update
            var currentTodayStart = new DateTimeOffset(DateTime.Now.Date).ToUnixTimeMilliseconds();
            var timeSheet = await _db.TimeClock.Where(t => (t.ClockStartTime.HasValue || t.PreClockTime.HasValue) && (t.ClockStartTime >= currentTodayStart || t.PreClockTime >= currentTodayStart)).Include(t => t.TimeClockEvents).ToListAsync();
            await _hub.Clients.All.SendAsync("timeclockhub:update", timeSheet);
            
            await BroadcastPendingRequestsAsync();

            return Ok(new { success = true });
        }

        [HttpPost("{id}/reject")]
        [RequirePermission(AccessKeys.AttendanceSheet)]
        public async Task<IActionResult> RejectRequest(int id)
        {
            var approverIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(approverIdStr, out int approverId)) return Unauthorized();

            var request = await _db.ManualPunchRequests.FirstOrDefaultAsync(r => r.Id == id);
            if (request == null) return Ok(new { success = false, message = "Request not found" });

            if (request.Status != EPunchRequestStatus.Pending)
                return Ok(new { success = false, message = "Request is not pending." });

            var twoHoursAgo = DateTimeOffset.UtcNow.AddHours(-2).ToUnixTimeMilliseconds();
            if (request.RequestTime < twoHoursAgo)
            {
                request.Status = EPunchRequestStatus.Cancelled;
                await _db.SaveChangesAsync();
                await BroadcastPendingRequestsAsync();
                return Ok(new { success = false, message = "Request expired (older than 2 hours) and was cancelled automatically." });
            }

            request.Status = EPunchRequestStatus.Rejected;
            request.RejectedBy = approverId;
            request.RejectedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            await _db.SaveChangesAsync();

            await BroadcastPendingRequestsAsync();

            return Ok(new { success = true });
        }

        private async Task BroadcastPendingRequestsAsync()
        {
            var pendingRequests = await _db.ManualPunchRequests.Where(r => r.Status == EPunchRequestStatus.Pending).Include(r => r.User).ToListAsync();
            await _hub.Clients.All.SendAsync("timeclockhub:requests", pendingRequests);
        }

        private async Task CancelExpiredRequestsAsync()
        {
            var twoHoursAgo = DateTimeOffset.UtcNow.AddHours(-2).ToUnixTimeMilliseconds();
            var expiredRequests = await _db.ManualPunchRequests
                .Where(r => r.Status == EPunchRequestStatus.Pending && r.RequestTime < twoHoursAgo)
                .ToListAsync();

            if (expiredRequests.Any())
            {
                foreach (var req in expiredRequests)
                {
                    req.Status = EPunchRequestStatus.Cancelled;
                }
                await _db.SaveChangesAsync();
                await BroadcastPendingRequestsAsync();
            }
        }
    }
}
