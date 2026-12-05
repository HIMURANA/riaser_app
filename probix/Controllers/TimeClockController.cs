using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using ProBix.Entity.Product;
using ProBix.Entity.TimeClock;
using ProBix.Hubs;
using ProBix.Model.Product;
using ProBix.Model.TimeClock;
using ProBix.Repository;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;

using ProBix.Service;
using ProBix.Service.Access;

namespace ProBix.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TimeClockController : ControllerBase
    {
        private readonly ILogger<TimeClockController> _logger;

        private readonly IHubContext<TimeClockHub> _hub;

        private readonly IUserRepository _userRoleRepository;
        private readonly IRepository<TimeClock> _timeClockRepository;
        private readonly IRepository<TimeClockEvent> _timeClockEventRepository;
        private readonly IRepository<TimeClockSettings> _timeClockSettingsRepository;
        private readonly AppDbContext _db;

        public TimeClockController(
            ILogger<TimeClockController> logger,
            IHubContext<TimeClockHub> hub,
            AppDbContext db,
            IUserRepository userRoleRepository,
            IRepository<TimeClock> timeClockRepository,
            IRepository<TimeClockEvent> timeClockEventRepository,
            IRepository<TimeClockSettings> timeClockSettingsRepository)
        {
            _logger = logger;
            _hub = hub;
            _db = db;
            _userRoleRepository = userRoleRepository;
            _timeClockRepository = timeClockRepository;
            _timeClockEventRepository = timeClockEventRepository;
            _timeClockSettingsRepository = timeClockSettingsRepository;
        }

        [HttpGet("")]
        [Authorize]
        [SelfService("own time clock")]
        public async Task<IActionResult> Clock()
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRoleIdClaim = User.Claims.FirstOrDefault(c => c.Type == "user_role_id")?.Value;

                if (string.IsNullOrEmpty(userIdClaim) || string.IsNullOrEmpty(userRoleIdClaim))
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                if (!int.TryParse(userIdClaim, out int userId))
                    return Unauthorized(new { success = false, message = "Invalid User Id" });

                var userRole = await _userRoleRepository.GetUserRolesByIdAsync(userRoleIdClaim);

                if (userRole == null || !userRole.BranchId.HasValue)
                    return Ok(new { success = false, message = "Role not found!" });

                var todayStart = new DateTimeOffset(DateTime.UtcNow.Date).ToUnixTimeMilliseconds();
                var todayEnd = new DateTimeOffset(DateTime.UtcNow.Date.AddDays(1)).ToUnixTimeMilliseconds();

                // Scoped to today: a past day's shift can legitimately still be open (no punch-out
                // was ever found for it), and must not be surfaced here as if it were today's session.
                var activeTimeClock = await _db.TimeClock
                    .Include(tc => tc.TimeClockEvents)
                    .FirstOrDefaultAsync(tc => tc.UserId == userId && !tc.ClockEndTime.HasValue
                        && tc.ClockStartTime.HasValue && tc.ClockStartTime >= todayStart && tc.ClockStartTime < todayEnd);

                if (activeTimeClock == null)
                {
                    return Ok(new
                    {
                        success = false,
                        message = "No Active Clock Found!"
                    });
                }

                return Ok(new
                {
                    success = true,
                    data = activeTimeClock
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpGet("settings")]
        [Authorize]
        [SelfService("own time clock")]
        public async Task<IActionResult> getTimeClockSettings()
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRoleIdClaim = User.Claims.FirstOrDefault(c => c.Type == "user_role_id")?.Value;

                if (string.IsNullOrEmpty(userIdClaim) || string.IsNullOrEmpty(userRoleIdClaim))
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                if (!int.TryParse(userIdClaim, out int userId))
                    return Unauthorized(new { success = false, message = "Invalid User Id" });

                var userRole = await _userRoleRepository.GetUserRolesByIdAsync(userRoleIdClaim);

                if (userRole == null || !userRole.BranchId.HasValue)
                    return Ok(new { success = false, message = "Role not found!" });

                var timeClockSettings = await _timeClockSettingsRepository.GetByIdAsync(1);

                if (timeClockSettings == null)
                {
                    return Ok(new
                    {
                        success = false,
                        message = "Time Clock Settings Not Found!"
                    });
                }

                return Ok(new
                {
                    success = true,
                    data = timeClockSettings
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpGet("user/{userId}")]
        [Authorize]
        [PermissionCheckedInCode("own attendance, or others' with an attendance screen")]
        public async Task<IActionResult> GetAttendanceByUser(int userId)
        {
            try
            {
                if (!await this.IsSelfOrHasAsync(userId, EPermissionType.Read, "attendance_overview", AccessKeys.AttendanceSheet, "daily_attendance", "attendance_report"))
                    return this.Forbidden("You can only see your own attendance.");
                var timeSheet = await _db.TimeClock
                    .Include(tc => tc.TimeClockEvents)
                    .Where(tc => tc.UserId == userId && tc.ClockStartTime.HasValue)
                    .ToListAsync();

                return Ok(new
                {
                    success = true,
                    data = timeSheet
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpGet("hr-overview")]
        [Authorize]
        [PermissionCheckedInCode("own attendance, or others' with an attendance screen")]
        public async Task<IActionResult> GetHrOverview([FromQuery] long startDate, [FromQuery] long endDate)
        {
            try
            {
                if (!await this.HasAnyPermissionAsync(EPermissionType.Read, "attendance_overview", AccessKeys.AttendanceSheet, "daily_attendance", "attendance_report"))
                    return this.Forbidden();
                var timeSheet = await _db.TimeClock
                    .Include(tc => tc.TimeClockEvents)
                    .Where(tc =>
                        (tc.ClockStartTime.HasValue && tc.ClockStartTime >= startDate && tc.ClockStartTime <= endDate) ||
                        (tc.PreClockTime.HasValue && tc.PreClockTime >= startDate && tc.PreClockTime <= endDate))
                    .ToListAsync();

                return Ok(new
                {
                    success = true,
                    data = timeSheet
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpPatch("settings")]
        [Authorize]
        [RequirePermission("time_clock_settings", EPermissionType.Write)]
        public async Task<IActionResult> updateTimeClockSettings([FromBody] TimeClockSettingsRequest timeClockSettingsRequest)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRoleIdClaim = User.Claims.FirstOrDefault(c => c.Type == "user_role_id")?.Value;

                if (string.IsNullOrEmpty(userIdClaim) || string.IsNullOrEmpty(userRoleIdClaim))
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                if (!int.TryParse(userIdClaim, out int userId))
                    return Unauthorized(new { success = false, message = "Invalid User Id" });

                var userRole = await _userRoleRepository.GetUserRolesByIdAsync(userRoleIdClaim);

                if (userRole == null || !userRole.BranchId.HasValue)
                    return Ok(new { success = false, message = "Role not found!" });

                var existing = await _timeClockSettingsRepository.GetByIdAsync(1);

                if (existing == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Settings not found!"
                    });


                existing.OfficeStartTime  = timeClockSettingsRequest.OfficeStartTime;
                existing.OfficeEndTime = timeClockSettingsRequest.OfficeEndTime;
                existing.OffDay = timeClockSettingsRequest.OffDay;
                existing.LateGraceTime = timeClockSettingsRequest.LateGraceTime;
                existing.EarlyExitGraceTime = timeClockSettingsRequest.EarlyExitGraceTime;
                existing.DeviceIps = timeClockSettingsRequest.DeviceIps ?? existing.DeviceIps;
                existing.LeadFollowUpHours = timeClockSettingsRequest.LeadFollowUpHours ?? existing.LeadFollowUpHours;
                existing.QueryFollowUpHours = timeClockSettingsRequest.QueryFollowUpHours ?? existing.QueryFollowUpHours;
                existing.DangerRateThreshold = timeClockSettingsRequest.DangerRateThreshold ?? existing.DangerRateThreshold;
                existing.DangerLateCount = timeClockSettingsRequest.DangerLateCount ?? existing.DangerLateCount;
                existing.DangerAbsentDays = timeClockSettingsRequest.DangerAbsentDays ?? existing.DangerAbsentDays;
                existing.WarningRateThreshold = timeClockSettingsRequest.WarningRateThreshold ?? existing.WarningRateThreshold;
                existing.WarningLateCount = timeClockSettingsRequest.WarningLateCount ?? existing.WarningLateCount;
                existing.WarningAbsentDays = timeClockSettingsRequest.WarningAbsentDays ?? existing.WarningAbsentDays;
                existing.VeryGoodRateThreshold = timeClockSettingsRequest.VeryGoodRateThreshold ?? existing.VeryGoodRateThreshold;
                existing.VeryGoodLateCount = timeClockSettingsRequest.VeryGoodLateCount ?? existing.VeryGoodLateCount;
                existing.WarningLeaveDays = timeClockSettingsRequest.WarningLeaveDays ?? existing.WarningLeaveDays;
                existing.DangerLeaveDays = timeClockSettingsRequest.DangerLeaveDays ?? existing.DangerLeaveDays;
                existing.LateCountPerDeductionDay = timeClockSettingsRequest.LateCountPerDeductionDay ?? existing.LateCountPerDeductionDay;
                existing.LateExitGraceTime = timeClockSettingsRequest.LateExitGraceTime ?? existing.LateExitGraceTime;
                existing.RosterHalfDayMinHours = timeClockSettingsRequest.RosterHalfDayMinHours ?? existing.RosterHalfDayMinHours;
                existing.RosterFullDayMinHours = timeClockSettingsRequest.RosterFullDayMinHours ?? existing.RosterFullDayMinHours;
                existing.RosterMonthlyLimit = timeClockSettingsRequest.RosterMonthlyLimit ?? existing.RosterMonthlyLimit;
                existing.RosterCarryLastWeek = timeClockSettingsRequest.RosterCarryLastWeek ?? existing.RosterCarryLastWeek;
                existing.RosterCarryDays = timeClockSettingsRequest.RosterCarryDays ?? existing.RosterCarryDays;
                existing.AllowEditOffDayAttendance = timeClockSettingsRequest.AllowEditOffDayAttendance ?? existing.AllowEditOffDayAttendance;

                var updateResult = await _timeClockSettingsRepository.UpdateAsync(existing);

                if (updateResult == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Settings update failed!"
                    });

                return Ok(new
                {
                    success = true,
                    data = updateResult
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpPut("pre-clockIn")]
        [Authorize]
        [SelfService("own time clock")]
        public async Task<IActionResult> PreClockIn()
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var usereRoleId = User.Claims.FirstOrDefault(c => c.Type == "user_role_id")?.Value;

                var userRole = await _userRoleRepository.GetUserRolesByIdAsync(usereRoleId!);

                if (userRole == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Role not found!"
                    });

                if (usereRoleId == null || userId == null || !userRole.BranchId.HasValue)
                {
                    return Unauthorized(new { success = false, message = "Unauthorized User" });
                }

                var user = await _db.Users.FindAsync(int.Parse(userId));
                if (user == null || user.IsActive == false)
                {
                    return Ok(new { success = false, message = "Your account is deactivated. You cannot perform this action." });
                }

                TimeClock timeClock = new TimeClock
                {
                    UserId = int.Parse(userId),
                    PreClockTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                };

                var createResult = await _timeClockRepository.AddAsync(timeClock);

                if (createResult == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Pre ClockIn failed!"
                    });

                var todayStart = new DateTimeOffset(DateTime.UtcNow.Date).ToUnixTimeMilliseconds();
                var todayEnd = new DateTimeOffset(DateTime.UtcNow.Date.AddDays(1)).ToUnixTimeMilliseconds();

                var timeSheet = await _db.TimeClock
                    .Include(tc => tc.TimeClockEvents)
                    .Where(tc =>
                        (tc.ClockStartTime.HasValue && tc.ClockStartTime >= todayStart && tc.ClockStartTime < todayEnd) ||
                        (tc.PreClockTime.HasValue && tc.PreClockTime >= todayStart && tc.PreClockTime < todayEnd))
                    .ToListAsync();

                await _hub.Clients.All.SendAsync("timeclockhub:update", timeSheet);

                return Ok(new
                {
                    success = true,
                    data = createResult
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPut("clockIn")]
        [Authorize]
        [SelfService("own time clock")]
        public async Task<IActionResult> ClockIn([FromBody] ClockInRequest clockInRequest)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRoleIdClaim = User.Claims.FirstOrDefault(c => c.Type == "user_role_id")?.Value;

                if (string.IsNullOrEmpty(userIdClaim) || string.IsNullOrEmpty(userRoleIdClaim))
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                if (!int.TryParse(userIdClaim, out int userId))
                    return Unauthorized(new { success = false, message = "Invalid User Id" });

                var userRole = await _userRoleRepository.GetUserRolesByIdAsync(userRoleIdClaim);

                if (userRole == null || !userRole.BranchId.HasValue)
                    return Ok(new { success = false, message = "Role not found!" });

                var user = await _db.Users.FindAsync(userId);
                if (user == null || user.IsActive == false)
                {
                    return Ok(new { success = false, message = "Your account is deactivated. You cannot perform this action." });
                }

                var existingTimeClock = await _timeClockRepository.FindOneAsync(tc =>
                    tc.UserId == userId &&
                    tc.PreClockTime.HasValue &&
                    !tc.ClockStartTime.HasValue);

                TimeClock timeClock;

                if (existingTimeClock != null)
                {
                    // Update existing record instead of re-adding it
                    existingTimeClock.ClockStartTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                    existingTimeClock.ClockInRequestIp = HttpContext.Connection.RemoteIpAddress?.ToString();
                    existingTimeClock.ClockinLatitude = clockInRequest.ClockinLatitude;
                    existingTimeClock.ClockinLongitude = clockInRequest.ClockinLongitude;

                    timeClock = await _timeClockRepository.UpdateAsync(existingTimeClock);
                }
                else
                {
                    timeClock = new TimeClock
                    {
                        UserId = userId,
                        ClockStartTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                        ClockInRequestIp = HttpContext.Connection.RemoteIpAddress?.ToString(),
                        ClockinLatitude = clockInRequest.ClockinLatitude,
                        ClockinLongitude = clockInRequest.ClockinLongitude
                    };

                    timeClock = await _timeClockRepository.AddAsync(timeClock);
                }

                if (timeClock == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Clock In failed!"
                    });

                var todayStart = new DateTimeOffset(DateTime.UtcNow.Date).ToUnixTimeMilliseconds();
                var todayEnd = new DateTimeOffset(DateTime.UtcNow.Date.AddDays(1)).ToUnixTimeMilliseconds();

                var timeSheet = await _db.TimeClock
                    .Include(tc => tc.TimeClockEvents)
                    .Where(tc =>
                        (tc.ClockStartTime.HasValue && tc.ClockStartTime >= todayStart && tc.ClockStartTime < todayEnd) ||
                        (tc.PreClockTime.HasValue && tc.PreClockTime >= todayStart && tc.PreClockTime < todayEnd))
                    .ToListAsync();

                await _hub.Clients.All.SendAsync("timeclockhub:update", timeSheet);

                return Ok(new
                {
                    success = true,
                    data = timeClock
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpPut("break")]
        [Authorize]
        [SelfService("own time clock")]
        public async Task<IActionResult> OnBreakOn([FromBody] BreakOnRequest breakOnRequest)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRoleIdClaim = User.Claims.FirstOrDefault(c => c.Type == "user_role_id")?.Value;

                if (string.IsNullOrEmpty(userIdClaim) || string.IsNullOrEmpty(userRoleIdClaim))
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                if (!int.TryParse(userIdClaim, out int userId))
                    return Unauthorized(new { success = false, message = "Invalid User Id" });

                var userRole = await _userRoleRepository.GetUserRolesByIdAsync(userRoleIdClaim);

                if (userRole == null || !userRole.BranchId.HasValue)
                    return Ok(new { success = false, message = "Role not found!" });

                var user = await _db.Users.FindAsync(userId);
                if (user == null || user.IsActive == false)
                {
                    return Ok(new { success = false, message = "Your account is deactivated. You cannot perform this action." });
                }

                var timeClock = new TimeClockEvent
                {
                    TimeClockId = breakOnRequest.TimeClockId,
                    BreakStartTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    Note = HttpContext.Connection.RemoteIpAddress?.ToString(),
                };

                var createResult = await _timeClockEventRepository.AddAsync(timeClock);

                if (createResult == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Take Break failed!"
                    });

                return Ok(new
                {
                    success = true,
                    data = createResult
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpPatch("break")]
        [Authorize]
        [SelfService("own time clock")]
        public async Task<IActionResult> BreakOut([FromBody] BreakOutRequest breakOutRequest)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRoleIdClaim = User.Claims.FirstOrDefault(c => c.Type == "user_role_id")?.Value;

                if (string.IsNullOrEmpty(userIdClaim) || string.IsNullOrEmpty(userRoleIdClaim))
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                if (!int.TryParse(userIdClaim, out int userId))
                    return Unauthorized(new { success = false, message = "Invalid User Id" });

                var userRole = await _userRoleRepository.GetUserRolesByIdAsync(userRoleIdClaim);

                if (userRole == null || !userRole.BranchId.HasValue)
                    return Ok(new { success = false, message = "Role not found!" });

                var user = await _db.Users.FindAsync(userId);
                if (user == null || user.IsActive == false)
                {
                    return Ok(new { success = false, message = "Your account is deactivated. You cannot perform this action." });
                }

                var existingBreakEvent = await _timeClockEventRepository.GetByIdAsync(breakOutRequest.Id);

                if (existingBreakEvent == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Break event not found!"
                    });

                existingBreakEvent.BreakEndTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                existingBreakEvent.TotalBreakDuration = existingBreakEvent.BreakStartTime.HasValue && existingBreakEvent.BreakEndTime.HasValue
                    ? (int)(existingBreakEvent.BreakEndTime.Value - existingBreakEvent.BreakStartTime.Value)
                    : (int?)null;

                var updateResult = await _timeClockEventRepository.UpdateAsync(existingBreakEvent);

                if (updateResult == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Break Out failed!"
                    });

                return Ok(new
                {
                    success = true,
                    data = updateResult
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpPut("clockOut")]
        [Authorize]
        [SelfService("own time clock")]
        public async Task<IActionResult> ClockOut([FromBody] ClockOutRequest clockOutRequest)
        {
            try
            {
                _logger.LogInformation("ClockOut endpoint hit. RequestId: {Id}", clockOutRequest?.ClockoutLongitude);

                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRoleIdClaim = User.Claims.FirstOrDefault(c => c.Type == "user_role_id")?.Value;

                if (string.IsNullOrEmpty(userIdClaim) || string.IsNullOrEmpty(userRoleIdClaim))
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                if (!int.TryParse(userIdClaim, out int userId))
                    return Unauthorized(new { success = false, message = "Invalid User Id" });

                var userRole = await _userRoleRepository.GetUserRolesByIdAsync(userRoleIdClaim);

                if (userRole == null || !userRole.BranchId.HasValue)
                    return Ok(new { success = false, message = "Role not found!" });

                var user = await _db.Users.FindAsync(userId);
                if (user == null || user.IsActive == false)
                {
                    return Ok(new { success = false, message = "Your account is deactivated. You cannot perform this action." });
                }

                var existingTimeClock = await _timeClockRepository.FindOneAsync(tc => tc.Id == clockOutRequest.Id);
                if (existingTimeClock == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Time clock record not found!"
                    });

                existingTimeClock.ClockEndTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                existingTimeClock.ClockoutRequestIp = HttpContext.Connection.RemoteIpAddress?.ToString();
                existingTimeClock.ClockoutLatitude = clockOutRequest.ClockoutLatitude;
                existingTimeClock.ClockoutLongitude = clockOutRequest.ClockoutLongitude;
                existingTimeClock.TotalClockDuration = existingTimeClock.ClockEndTime.HasValue && existingTimeClock.ClockStartTime.HasValue
                    ? (int)(existingTimeClock.ClockEndTime.Value - existingTimeClock.ClockStartTime.Value)
                    : (int?)null;
                existingTimeClock.TotalBreakDuration = existingTimeClock.TimeClockEvents != null
                    ? (int)existingTimeClock.TimeClockEvents.Where(e => e.BreakStartTime.HasValue && e.BreakEndTime.HasValue)
                        .Sum(e => e.BreakEndTime.Value - e.BreakStartTime.Value)
                    : (int?)null;
                existingTimeClock.TotalBreakTaken = existingTimeClock.TimeClockEvents != null
                    ? existingTimeClock.TimeClockEvents.Count(e => e.BreakStartTime.HasValue && e.BreakEndTime.HasValue)
                    : (int?)null;

                var clockOut = await _timeClockRepository.UpdateAsync(existingTimeClock);

                if (clockOut == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Clock Out failed!"
                    });

                var todayStart = new DateTimeOffset(DateTime.UtcNow.Date).ToUnixTimeMilliseconds();
                var todayEnd = new DateTimeOffset(DateTime.UtcNow.Date.AddDays(1)).ToUnixTimeMilliseconds();

                var timeSheet = await _db.TimeClock
                    .Include(tc => tc.TimeClockEvents)
                    .Where(tc =>
                        (tc.ClockStartTime.HasValue && tc.ClockStartTime >= todayStart && tc.ClockStartTime < todayEnd) ||
                        (tc.PreClockTime.HasValue && tc.PreClockTime >= todayStart && tc.PreClockTime < todayEnd))
                    .ToListAsync();

                await _hub.Clients.All.SendAsync("timeclockhub:update", timeSheet);

                return Ok(new
                {
                    success = true,
                    data = clockOut
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        // HR correction: create/update a user's punch-in/out for a given local calendar day
        // (including a day with no TimeClock row at all, i.e. an absent day), gated by Write
        // permission on the "attendance_overview" menu and logged to TimeClockEditLog.
        [HttpPatch("user/{userId}/day/{dateMs}")]
        [Authorize]
        [PermissionCheckedInCode("attendance_overview write, checked in the action")]
        public async Task<IActionResult> EditAttendance(int userId, long dateMs, [FromBody] AttendanceEditRequest request)
        {
            try
            {
                var editorIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRoleIdClaim = User.Claims.FirstOrDefault(c => c.Type == "user_role_id")?.Value;

                if (string.IsNullOrEmpty(editorIdStr) || string.IsNullOrEmpty(userRoleIdClaim))
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                if (!int.TryParse(editorIdStr, out int editorId))
                    return Unauthorized(new { success = false, message = "Invalid User Id" });

                var userRole = await _userRoleRepository.GetUserRolesByIdAsync(userRoleIdClaim);
                if (userRole == null)
                    return Ok(new { success = false, message = "Role not found!" });

                var canEdit = await _db.MenuPermissions.AnyAsync(p =>
                    p.RoleId == userRole.RoleId && p.IsWrite && p.Menu!.ContentKey == "attendance_overview");
                if (!canEdit)
                    return StatusCode(403, new { success = false, message = "You don't have permission to edit attendance." });

                if (request.ClockStartTime.HasValue && request.ClockEndTime.HasValue && request.ClockEndTime < request.ClockStartTime)
                    return Ok(new { success = false, message = "Punch-out time cannot be before punch-in time." });

                if (string.IsNullOrWhiteSpace(request.Reason))
                    return Ok(new { success = false, message = "A reason is required to edit attendance." });

                // Same local-day-boundary convention used by MonthlyAttendanceSummaryService: TimeClock
                // timestamps are true UTC instants, so the target day must be resolved via local time.
                // Prefer the client's own day window: the server's time zone may differ from the user's,
                // which previously made the edit land on (or miss) the wrong day's record.
                long dayStart, dayEnd;
                if (request.DayStart.HasValue && request.DayEnd.HasValue && request.DayEnd > request.DayStart)
                {
                    dayStart = request.DayStart.Value;
                    dayEnd = request.DayEnd.Value;
                }
                else
                {
                    var localDay = DateTimeOffset.FromUnixTimeMilliseconds(dateMs).LocalDateTime.Date;
                    dayStart = new DateTimeOffset(localDay).ToUnixTimeMilliseconds();
                    dayEnd = new DateTimeOffset(localDay.AddDays(1)).ToUnixTimeMilliseconds();
                }

                // Weekly off days and holidays are locked unless HR turned on "Allow editing on off days and holidays" in Time Clock Settings.
                // The calendar day is the client's own: its local midnight + 12 h is local noon, whose UTC date is that same day in every time zone
                // (so the check does not depend on the server's time zone). Same off-day / holiday rules the office schedule uses everywhere else.
                var allowOffDayEdit = await _db.TimeClockSettings.AsNoTracking().Select(s => s.AllowEditOffDayAttendance).FirstOrDefaultAsync() == true;
                if (!allowOffDayEdit)
                {
                    var targetDay = DateTimeOffset.FromUnixTimeMilliseconds(dayStart + 12L * 60 * 60 * 1000).UtcDateTime.Date;
                    var schedule = await ProBix.Service.OfficeSchedule.LoadAsync(_db);
                    if (!schedule.IsWorkingDay(targetDay))
                        return Ok(new { success = false, message = "Punch times on off days and holidays are locked. Turn on \"Allow editing on off days and holidays\" in Time Clock Settings to edit them." });
                }

                var timeClock = await _db.TimeClock
                    .Include(t => t.TimeClockEvents)
                    .Where(t => t.UserId == userId
                        && ((t.ClockStartTime.HasValue && t.ClockStartTime >= dayStart && t.ClockStartTime < dayEnd)
                         || (t.PreClockTime.HasValue && t.PreClockTime >= dayStart && t.PreClockTime < dayEnd)))
                    // Same row the attendance page shows for the day: the latest punch-in wins.
                    .OrderByDescending(t => t.ClockStartTime ?? t.PreClockTime)
                    .FirstOrDefaultAsync();

                long? oldStart = null;
                long? oldEnd = null;

                if (timeClock == null)
                {
                    timeClock = new TimeClock { UserId = userId };
                    _db.TimeClock.Add(timeClock);
                }
                else
                {
                    oldStart = timeClock.ClockStartTime;
                    oldEnd = timeClock.ClockEndTime;
                }

                if (request.ClockStartTime.HasValue) timeClock.ClockStartTime = request.ClockStartTime;
                if (request.ClockEndTime.HasValue) timeClock.ClockEndTime = request.ClockEndTime;

                timeClock.TotalClockDuration = timeClock.ClockStartTime.HasValue && timeClock.ClockEndTime.HasValue
                    ? (int)(timeClock.ClockEndTime.Value - timeClock.ClockStartTime.Value)
                    : (int?)null;
                timeClock.IsManuallyEdited = true;

                await _db.SaveChangesAsync();

                _db.TimeClockEditLogs.Add(new TimeClockEditLog
                {
                    TimeClockId = timeClock.Id,
                    UserId = userId,
                    OldClockStartTime = oldStart,
                    NewClockStartTime = timeClock.ClockStartTime,
                    OldClockEndTime = oldEnd,
                    NewClockEndTime = timeClock.ClockEndTime,
                    Reason = request.Reason
                });
                await _db.SaveChangesAsync();

                var timeSheet = await _db.TimeClock
                    .Include(tc => tc.TimeClockEvents)
                    .Where(tc => tc.UserId == userId && ((tc.ClockStartTime.HasValue && tc.ClockStartTime >= dayStart && tc.ClockStartTime < dayEnd)
                        || (tc.PreClockTime.HasValue && tc.PreClockTime >= dayStart && tc.PreClockTime < dayEnd)))
                    .ToListAsync();
                await _hub.Clients.All.SendAsync("timeclockhub:update", timeSheet);

                return Ok(new { success = true, data = timeClock });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpGet("{timeClockId}/edit-history")]
        [Authorize]
        [PermissionCheckedInCode("own attendance, or others' with an attendance screen")]
        public async Task<IActionResult> GetAttendanceEditHistory(int timeClockId)
        {
            try
            {
                if (!await this.HasAnyPermissionAsync(EPermissionType.Read, "attendance_overview", AccessKeys.AttendanceSheet, "daily_attendance", "attendance_report"))
                    return this.Forbidden();
                var history = await _db.TimeClockEditLogs
                    .Where(l => l.TimeClockId == timeClockId)
                    .OrderByDescending(l => l.CreatedAt)
                    .ToListAsync();

                return Ok(new { success = true, data = history });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
    }
}
