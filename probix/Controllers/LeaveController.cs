using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProBix.Entity.Leave;
using ProBix.Entity.Notification;
using ProBix.Model.Leave;
using ProBix.Repository;
using ProBix.Data;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Microsoft.AspNetCore.SignalR;
using ProBix.Hubs;
using ProBix.Service;
using ProBix.Service.Access;

namespace ProBix.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class LeaveController : ControllerBase
    {
        private readonly IMapper _mapper;
        private readonly IRepository<Leave> _leaveRepository;
        private readonly IRepository<LeaveBalance> _leaveBalanceRepository;
        private readonly IRepository<LeaveType> _leaveTypeRepository;
        private readonly AppDbContext _db;
        private readonly IHubContext<TimeClockHub> _hub;
        private readonly INotificationService _notificationService;
        private readonly IWhatsAppNotificationService _waNotificationService;
        private readonly IWebHostEnvironment _environment;
        private readonly ILeaveBalanceService _balances;
        private readonly string _uploadFolderPath;
        private readonly string[] _allowedAttachmentExtensions = new[] { ".jpg", ".jpeg", ".png", ".pdf" };

        public LeaveController(IMapper mapper,
            IRepository<Leave> leaveRepository,
            IRepository<LeaveBalance> leaveBalanceRepository,
            IRepository<LeaveType> leaveTypeRepository,
            AppDbContext db,
            IHubContext<TimeClockHub> hub,
            INotificationService notificationService,
            IWhatsAppNotificationService waNotificationService,
            IWebHostEnvironment environment,
            ILeaveBalanceService balances)
        {
            _balances = balances;
            _mapper = mapper;
            _leaveRepository = leaveRepository;
            _leaveBalanceRepository = leaveBalanceRepository;
            _leaveTypeRepository = leaveTypeRepository;
            _db = db;
            _hub = hub;
            _notificationService = notificationService;
            _waNotificationService = waNotificationService;
            _environment = environment;
            _uploadFolderPath = Path.Combine(_environment.ContentRootPath, "uploads");

            if (!Directory.Exists(_uploadFolderPath))
            {
                Directory.CreateDirectory(_uploadFolderPath);
            }
        }

        // POST /api/Leave/upload-attachment — image/PDF supporting document (medical
        // certificate, approval letter, etc.) attached to a leave request.
        [HttpPost("upload-attachment")]
        [SelfService("own leave request")]
        public async Task<IActionResult> UploadAttachment(IFormFile file)
        {
            try
            {
                if (file == null || file.Length == 0)
                    return BadRequest(new { success = false, message = "No file uploaded" });

                var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (!_allowedAttachmentExtensions.Contains(extension))
                    return BadRequest(new { success = false, message = $"Invalid file type: {extension}. Allowed: {string.Join(", ", _allowedAttachmentExtensions)}" });

                if (file.Length > 10 * 1024 * 1024)
                    return BadRequest(new { success = false, message = "File exceeds the 10MB limit" });

                var uniqueFileName = $"{Guid.NewGuid():N}{extension}";
                var filePath = Path.Combine(_uploadFolderPath, uniqueFileName);

                await using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                return Ok(new
                {
                    success = true,
                    data = new { url = uniqueFileName, name = file.FileName }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Attachment upload failed", error = ex.Message });
            }
        }

        // GET /api/Leave?userId=1  — get leaves for a user
        [HttpGet]
        [PermissionCheckedInCode("own records, or another user's with leave approval")]
        public async Task<IActionResult> GetLeaves([FromQuery] int userId)
        {
            try
            {
                var tokenUserIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (tokenUserIdStr == null)
                {
                    return Unauthorized(new { success = false, message = "Unauthorized User" });
                }
                if (!await this.IsSelfOrHasAsync(userId, EPermissionType.Read, AccessKeys.LeaveApproval) && !await this.HasPermissionAsync(AccessKeys.LeaveOverview, EPermissionType.Write))
                    return this.Forbidden("You can only see your own leaves.");

                var leaves = await _db.leaves
                    .Include(l => l.User)
                    .Include(l => l.LeaveType)
                    .Where(l => l.UserId == userId)
                    .ToListAsync();
                return Ok(new { success = true, data = leaves });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        // POST /api/Leave  — Create leave request
        [HttpPost]
        [SelfService("own leave request")]
        public async Task<IActionResult> CreateLeave([FromBody] LeaveCreateRequest request)
        {
            try
            {
                var tokenUserIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (tokenUserIdStr == null)
                {
                    return Unauthorized(new { success = false, message = "Unauthorized User" });
                }

                if (!ModelState.IsValid)
                    return BadRequest(new { success = false, message = "Invalid data.", errors = ModelState });

                if (request.AssignTo.HasValue && request.AssignTo.Value == request.UserId)
                    return Ok(new { success = false, message = "You cannot assign responsibilities to yourself." });

                // Validate advance days requirement
                var leaveType = await _leaveTypeRepository.FindOneAsync(lt => lt.Id == request.LeaveTypeId);
                if (leaveType == null)
                    return Ok(new { success = false, message = "Leave type not found." });

                // Half-day validation
                if (request.IsPartialDay)
                {
                    if (!leaveType.IsPartialDayRequestAllowed)
                        return Ok(new { success = false, message = "This leave type does not allow half-day requests." });

                    if (request.PartialDayPeriod == null)
                        return Ok(new { success = false, message = "Please select morning or afternoon for a half-day leave." });
                }

                // Past date validation
                if (!leaveType.IsPastDateLeaveAllowed && request.StartDate.HasValue)
                {
                    var startDate = DateTimeOffset.FromUnixTimeMilliseconds(request.StartDate.Value).UtcDateTime;
                    if (startDate.Date < DateTime.UtcNow.Date)
                    {
                        return Ok(new
                        {
                            success = false,
                            message = "This leave type does not allow requests for past dates."
                        });
                    }
                }

                // Advance days validation
                if (leaveType.IsLeaveInAdvanceDaysEnabled && leaveType.LeaveInAdvanceDays.HasValue && request.StartDate.HasValue)
                {
                    var startDate = DateTimeOffset.FromUnixTimeMilliseconds(request.StartDate.Value).UtcDateTime;
                    var advanceDaysRequired = leaveType.LeaveInAdvanceDays.Value;
                    var daysUntilLeave = (startDate.Date - DateTime.UtcNow.Date).TotalDays;

                    if (daysUntilLeave >= 0 && daysUntilLeave < advanceDaysRequired)
                        return Ok(new
                        {
                            success = false,
                            message = $"This leave type requires at least {advanceDaysRequired} day(s) advance notice. Please apply at least {advanceDaysRequired} days before your leave start date."
                        });
                }

                // For non-roster leave types: recalculate working days server-side
                // to ensure holidays/off-days are excluded regardless of client value.
                if (!leaveType.IsRoaster && request.StartDate.HasValue && request.EndDate.HasValue && !request.IsPartialDay)
                {
                    // Load settings for off-days
                    var settings = await _db.TimeClockSettings.FirstOrDefaultAsync();
                    var offDays  = settings?.OffDay ?? new int[] { 5, 6 };

                    // Load holidays for the date range
                    var rangeStart = request.StartDate.Value;
                    var rangeEnd   = request.EndDate.Value;
                    
                    // Add 12 hours (43200000 ms) to rangeStart/rangeEnd to find the correct calendar dates in client local time
                    var adjustedRangeStart = rangeStart + 43200000;
                    var adjustedRangeEnd = rangeEnd + 43200000;
                    
                    var year       = DateTimeOffset.FromUnixTimeMilliseconds(adjustedRangeStart).UtcDateTime.Year;
                    var yearStart  = new DateTimeOffset(year, 1, 1, 0, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds();
                    var yearEnd    = new DateTimeOffset(year + 1, 1, 1, 0, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds();

                    var allHolidays = await _db.Holidays.ToListAsync();

                    var recurringHolidays = allHolidays
                        .Where(h => h.IsRecurringYearly)
                        .Select(h => DateTimeOffset.FromUnixTimeMilliseconds(h.Date + 43200000).UtcDateTime)
                        .Select(d => (d.Month, d.Day))
                        .ToHashSet();

                    var specificHolidayDays = allHolidays
                        .Where(h => !h.IsRecurringYearly && h.Date >= yearStart && h.Date < yearEnd)
                        .Select(h => DateTimeOffset.FromUnixTimeMilliseconds(h.Date + 43200000).UtcDateTime.Date)
                        .ToHashSet();

                    // Count actual working days
                    var startDt = DateTimeOffset.FromUnixTimeMilliseconds(adjustedRangeStart).UtcDateTime.Date;
                    var endDt   = DateTimeOffset.FromUnixTimeMilliseconds(adjustedRangeEnd).UtcDateTime.Date;
                    int workingDays = 0;
                    for (var d = startDt; d <= endDt; d = d.AddDays(1))
                    {
                        int dow = (int)d.DayOfWeek;
                        if (offDays.Contains(dow)) continue;
                        if (recurringHolidays.Contains((d.Month, d.Day))) continue;
                        if (specificHolidayDays.Contains(d)) continue;
                        workingDays++;
                    }

                    // Override client-calculated value with server-calculated
                    request.TotalLeaveDurationDays = workingDays;
                }
                else if (leaveType.IsRoaster)
                {
                    // Roaster leave is a single-day leave (for one specific off-day / holiday) —
                    // unless it's a half-day roster leave, in which case it deducts 0.5 day
                    // so the balance query (which sums this field for approved leaves) is correct.
                    request.TotalLeaveDurationDays = (request.IsPartialDay && leaveType.IsPartialDayRequestAllowed) ? 0.5m : 1m;

                    // Client only sends RoasterDate for roaster leave — StartDate and EndDate
                    // would be null otherwise. Mirror RoasterDate into both fields so the
                    // saved record always has a meaningful date range.
                    if (request.RoasterDate.HasValue)
                    {
                        request.StartDate = request.RoasterDate.Value;
                        request.EndDate   = request.RoasterDate.Value;
                    }
                }

                // Roster leave: when "monthly limit" is on in Time Clock Settings, it can only use roster days earned in the
                // month of the leave date (plus last-week days carried from the month before, if that is switched on).
                if (leaveType.IsRoaster && request.StartDate.HasValue)
                {
                    var rosterCheck = await _balances.CheckRosterRequestAsync(request.UserId, request.StartDate.Value, request.TotalLeaveDurationDays ?? 1m);
                    if (!rosterCheck.Allowed)
                        return Ok(new { success = false, message = rosterCheck.Message });
                }

                // Balance check (skip for roster leave)
                // Checked against the same per-leave-year balance the leave screens show, for the year the leave starts in
                // (so next year's leave is measured against next year's allowance).
                if (!leaveType.IsRoaster && leaveType.MaxDaysAllowed.HasValue && request.TotalLeaveDurationDays.HasValue && request.StartDate.HasValue)
                {
                    var leaveYear = _balances.LeaveYearOfMs(request.StartDate.Value);
                    var balance = (await _balances.GetAsync(request.UserId, leaveYear)).FirstOrDefault(b => b.LeaveTypeId == request.LeaveTypeId);

                    if (balance != null && balance.Remaining < request.TotalLeaveDurationDays.Value)
                        return Ok(new
                        {
                            success = false,
                            message = $"Insufficient leave balance. You have {balance.Remaining} day(s) remaining for {leaveYear} but requested {request.TotalLeaveDurationDays} day(s)."
                        });
                }

                var leaveEntity = _mapper.Map<Leave>(request);
                leaveEntity.Status = ELeaveStatusType.Pending;
                leaveEntity.IsApproved = false;
                leaveEntity.IsReviewRequested = request.AssignTo.HasValue;

                var created = await _leaveRepository.AddAsync(leaveEntity);

                await _hub.Clients.All.SendAsync("leave:refresh");

                // Notify the assigned colleague in real time so they can approve/decline
                // taking on the requester's responsibilities while they're on leave.
                if (request.AssignTo.HasValue)
                {
                    var createdWithRelations = await _db.leaves
                        .Include(l => l.User)
                        .Include(l => l.LeaveType)
                        .FirstOrDefaultAsync(l => l.Id == created.Id);

                    await _hub.Clients.User(request.AssignTo.Value.ToString())
                        .SendAsync("leave:assignment-request", createdWithRelations);
                }

                // Notify HR so they know a new leave request needs review.
                var requester = await _db.Users.FindAsync(request.UserId);
                var leaveTypeForNotice = await _leaveTypeRepository.FindOneAsync(lt => lt.Id == request.LeaveTypeId);
                await _notificationService.NotifyHrAsync(
                    ENotificationType.LeaveRequested,
                    "New leave request",
                    $"{requester?.Name ?? "An employee"} requested {leaveTypeForNotice?.Name ?? "leave"} and needs your approval.",
                    link: "/",
                    relatedId: created.Id
                );

                await _waNotificationService.NotifyLeaveRequestedAsync(created.Id);

                return Ok(new { success = true, data = created });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        // DELETE /api/Leave/{id}  — Cancel a leave request (only if Pending)
        [HttpDelete("{id}")]
        [PermissionCheckedInCode("own records, or another user's with leave approval")]
        public async Task<IActionResult> CancelLeave(int id)
        {
            try
            {
                var tokenUserIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (tokenUserIdStr == null)
                {
                    return Unauthorized(new { success = false, message = "Unauthorized User" });
                }

                var leave = await _leaveRepository.FindOneAsync(l => l.Id == id);
                if (leave == null)
                    return Ok(new { success = false, message = "Leave not found." });
                if (leave.UserId != int.Parse(tokenUserIdStr) && !await this.HasPermissionAsync(AccessKeys.LeaveApproval, EPermissionType.Write))
                    return this.Forbidden("You can only cancel your own leave.");

                if (leave.Status != ELeaveStatusType.Pending)
                    return Ok(new { success = false, message = "Only pending leave requests can be cancelled." });

                await _leaveRepository.DeleteAsync(leave);
                await _hub.Clients.All.SendAsync("leave:refresh");
                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        // GET /api/Leave/All  — get all leaves across organization with robust filtering
        [HttpGet("All")]
        [PermissionCheckedInCode("own records, or another user's with leave approval")]
        public async Task<IActionResult> GetAllLeaves([FromQuery] int? branchId, [FromQuery] int? departmentId, [FromQuery] string? search, [FromQuery] int? month, [FromQuery] int? year, [FromQuery] long? startDate, [FromQuery] long? endDate)
        {
            try
            {
                var tokenUserIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (tokenUserIdStr == null)
                {
                    return Unauthorized(new { success = false, message = "Unauthorized User" });
                }
                if (!await this.HasAnyPermissionAsync(EPermissionType.Read, AccessKeys.LeaveOverview, AccessKeys.LeaveApproval, AccessKeys.AttendanceSheet))
                    return this.Forbidden();

                var leaves = await _db.leaves
                    .Include(l => l.User)
                    .Include(l => l.LeaveType)
                    .ToListAsync();

                return Ok(new { success = true, data = leaves });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        // GET /api/Leave/PendingReview?userId=  — leave requests where this user was
        // asked to take on the requester's responsibilities and hasn't responded yet.
        [HttpGet("PendingReview")]
        [PermissionCheckedInCode("own records, or another user's with leave approval")]
        public async Task<IActionResult> GetPendingReviews([FromQuery] int userId)
        {
            try
            {
                var tokenUserIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (tokenUserIdStr == null)
                {
                    return Unauthorized(new { success = false, message = "Unauthorized User" });
                }
                if (!await this.IsSelfOrHasAsync(userId, EPermissionType.Read, AccessKeys.LeaveApproval) && !await this.HasPermissionAsync(AccessKeys.LeaveOverview, EPermissionType.Write))
                    return this.Forbidden("You can only see your own leaves.");

                var pending = await _db.leaves
                    .Include(l => l.User)
                    .Include(l => l.LeaveType)
                    .Where(l => l.AssignTo == userId && l.IsReviewRequested && !l.IsReviewAccepted && !l.IsReviewRejected)
                    .OrderByDescending(l => l.CreatedAt)
                    .ToListAsync();

                return Ok(new { success = true, data = pending });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        public class LeaveActionRequest
        {
            public string? Note { get; set; }
        }

        // PUT /api/Leave/{id}/approve
        [HttpPut("{id}/approve")]
        [RequirePermission(AccessKeys.LeaveApproval, EPermissionType.Write)]
        public async Task<IActionResult> ApproveLeave(int id, [FromBody] LeaveActionRequest request)
        {
            try
            {
                var tokenUserIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (tokenUserIdStr == null) return Unauthorized(new { success = false });

                var leave = await _leaveRepository.FindOneAsync(l => l.Id == id);
                if (leave == null) return Ok(new { success = false, message = "Leave not found." });

                leave.Status = ELeaveStatusType.Approved;
                leave.IsApproved = true;
                leave.ApprovedBy = int.Parse(tokenUserIdStr);
                leave.ApprovedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                leave.ApprovedNote = request.Note;

                await _leaveRepository.UpdateAsync(leave);
                await _hub.Clients.All.SendAsync("leave:refresh");

                var leaveTypeForApproval = await _leaveTypeRepository.FindOneAsync(lt => lt.Id == leave.LeaveTypeId);
                await _notificationService.NotifyUserAsync(
                    leave.UserId,
                    ENotificationType.LeaveApproved,
                    "Leave approved",
                    $"Your {leaveTypeForApproval?.Name ?? "leave"} request has been approved.{(string.IsNullOrWhiteSpace(request.Note) ? "" : $" Note: {request.Note}")}",
                    link: "/leave",
                    relatedId: leave.Id
                );

                await _waNotificationService.NotifyLeaveDecisionAsync(leave.Id, approved: true);

                return Ok(new { success = true, data = leave });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        // PUT /api/Leave/{id}/reject
        [HttpPut("{id}/reject")]
        [RequirePermission(AccessKeys.LeaveApproval, EPermissionType.Write)]
        public async Task<IActionResult> RejectLeave(int id, [FromBody] LeaveActionRequest request)
        {
            try
            {
                var tokenUserIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (tokenUserIdStr == null) return Unauthorized(new { success = false });

                var leave = await _leaveRepository.FindOneAsync(l => l.Id == id);
                if (leave == null) return Ok(new { success = false, message = "Leave not found." });

                leave.Status = ELeaveStatusType.Rejected;
                leave.IsRejected = true;
                leave.RejectedBy = int.Parse(tokenUserIdStr);
                leave.RejectedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                leave.RejectedNote = request.Note;

                await _leaveRepository.UpdateAsync(leave);
                await _hub.Clients.All.SendAsync("leave:refresh");

                var leaveTypeForRejection = await _leaveTypeRepository.FindOneAsync(lt => lt.Id == leave.LeaveTypeId);
                await _notificationService.NotifyUserAsync(
                    leave.UserId,
                    ENotificationType.LeaveRejected,
                    "Leave rejected",
                    $"Your {leaveTypeForRejection?.Name ?? "leave"} request was rejected.{(string.IsNullOrWhiteSpace(request.Note) ? "" : $" Reason: {request.Note}")}",
                    link: "/leave",
                    relatedId: leave.Id
                );

                await _waNotificationService.NotifyLeaveDecisionAsync(leave.Id, approved: false);

                return Ok(new { success = true, data = leave });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        // PUT /api/Leave/{id}/review/accept — the assigned colleague accepts taking on responsibilities
        [HttpPut("{id}/review/accept")]
        [PermissionCheckedInCode("own records, or another user's with leave approval")]
        public async Task<IActionResult> AcceptReview(int id, [FromBody] LeaveActionRequest request)
        {
            return await RespondToReview(id, request, accept: true);
        }

        // PUT /api/Leave/{id}/review/reject — the assigned colleague declines
        [HttpPut("{id}/review/reject")]
        [PermissionCheckedInCode("own records, or another user's with leave approval")]
        public async Task<IActionResult> RejectReview(int id, [FromBody] LeaveActionRequest request)
        {
            return await RespondToReview(id, request, accept: false);
        }

        private async Task<IActionResult> RespondToReview(int id, LeaveActionRequest request, bool accept)
        {
            try
            {
                var tokenUserIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (tokenUserIdStr == null) return Unauthorized(new { success = false });

                var respondingUserId = int.Parse(tokenUserIdStr);

                var leave = await _leaveRepository.FindOneAsync(l => l.Id == id);
                if (leave == null) return Ok(new { success = false, message = "Leave not found." });

                if (!leave.IsReviewRequested || leave.AssignTo != respondingUserId)
                    return Ok(new { success = false, message = "You were not asked to review this leave request." });

                if (leave.IsReviewAccepted || leave.IsReviewRejected)
                    return Ok(new { success = false, message = "This assignment request has already been responded to." });

                leave.IsReviewAccepted = accept;
                leave.IsReviewRejected = !accept;
                leave.ReviewRespondedBy = respondingUserId;
                leave.ReviewRespondedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                leave.ReviewNote = request.Note;

                await _leaveRepository.UpdateAsync(leave);
                await _hub.Clients.All.SendAsync("leave:refresh");

                // Let the original requester know whether their colleague accepted or declined.
                var respondingUser = await _db.Users.FindAsync(respondingUserId);
                await _hub.Clients.User(leave.UserId.ToString()).SendAsync("leave:assignment-responded", new
                {
                    leaveId = leave.Id,
                    accepted = accept,
                    responderName = respondingUser?.Name,
                    note = leave.ReviewNote
                });

                return Ok(new { success = true, data = leave });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }
    }
}
