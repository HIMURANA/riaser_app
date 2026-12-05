using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Auth;
using ProBix.Model.TimeClock;
using ProBix.Repository;
using ProBix.Service;
using ProBix.Service.Access;
using System.Security.Claims;

namespace ProBix.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AttendanceReportController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IUserRepository _userRoleRepository;
        private readonly MonthlyAttendanceSummaryService _monthlyAttendanceSummaryService;

        public AttendanceReportController(
            AppDbContext db,
            IUserRepository userRoleRepository,
            MonthlyAttendanceSummaryService monthlyAttendanceSummaryService)
        {
            _db = db;
            _userRoleRepository = userRoleRepository;
            _monthlyAttendanceSummaryService = monthlyAttendanceSummaryService;
        }

        // Payroll-grade per-employee monthly summary (present/absent/paid-leave/late/early-exit),
        // reusing MonthlyAttendanceSummaryService.GetSummaryForUsersAsync so the numbers here always
        // agree with the single-employee page and payroll runs that share the same service.
        [HttpGet("monthly-summary")]
        [Authorize]
        [RequirePermission("attendance_report", EPermissionType.Read)]
        public async Task<IActionResult> GetMonthlySummary([FromQuery] int month, [FromQuery] int year, [FromQuery] int? branchId, [FromQuery] int? departmentId, [FromQuery] int? userId)
        {
            try
            {
                if (month < 1 || month > 12)
                    return Ok(new { success = false, message = "Month must be between 1 and 12." });

                var userRoleIdClaim = User.Claims.FirstOrDefault(c => c.Type == "user_role_id")?.Value;
                if (string.IsNullOrEmpty(userRoleIdClaim))
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                var callerRole = await _userRoleRepository.GetUserRolesByIdAsync(userRoleIdClaim);
                if (callerRole == null)
                    return Ok(new { success = false, message = "Role not found!" });

                var canRead = await _db.MenuPermissions.AnyAsync(p =>
                    p.RoleId == callerRole.RoleId && p.IsRead && p.Menu!.ContentKey == "attendance_report");
                if (!canRead)
                    return StatusCode(403, new { success = false, message = "You don't have permission to view attendance reports." });

                var users = await _db.Users
                    .AsNoTracking()
                    .Where(u => u.IsSuper != true && u.IsActive != false)
                    .ToListAsync();

                var userIds = users.Select(u => u.Id).ToList();

                var allRoles = (await _db.UserRoles
                        .AsNoTracking()
                        .Include(r => r.Role)!.ThenInclude(role => role.Department)
                        .Include(r => r.Branch)
                        .Where(r => userIds.Contains(r.UserId))
                        .ToListAsync())
                    .GroupBy(r => r.UserId)
                    .ToDictionary(g => g.Key, g => g.ToList());

                // A person can hold several roles (one per branch). They match a filter if ANY role does, and the row shows the matching role.
                bool Matches(UserRole r) => (!branchId.HasValue || r.BranchId == branchId.Value) && (!departmentId.HasValue || r.Role?.DepartmentId == departmentId.Value);
                UserRole? RoleOf(int uid) => allRoles.TryGetValue(uid, out var list) ? list.FirstOrDefault(Matches) ?? list.FirstOrDefault() : null;

                var scopedUsers = users.Where(u =>
                {
                    if (userId.HasValue && u.Id != userId.Value) return false;
                    if (!branchId.HasValue && !departmentId.HasValue) return true;
                    return allRoles.TryGetValue(u.Id, out var list) && list.Any(Matches);
                }).ToList();

                if (scopedUsers.Count == 0)
                    return Ok(new { success = true, data = Array.Empty<EmployeeAttendanceSummaryDto>() });

                var summaries = await _monthlyAttendanceSummaryService.GetSummaryForUsersAsync(
                    scopedUsers.Select(u => u.Id).ToList(), month, year);
                var timeClockSettings = await _db.TimeClockSettings.FirstOrDefaultAsync();

                var result = scopedUsers.Select(u =>
                {
                    var summary = summaries[u.Id];
                    var role = RoleOf(u.Id);

                    var leaveDays = summary.PaidLeaveDays + summary.UnpaidLeaveDays;
                    var attendanceRate = summary.WorkingDays > 0
                        ? Math.Round((summary.PresentDays + leaveDays) / summary.WorkingDays * 100m, 1)
                        : 100m;

                    var riskLevel = AttendanceRiskClassifier.Classify(attendanceRate, summary.LateCount, (int)summary.AbsentDays, (int)leaveDays, timeClockSettings);

                    return new EmployeeAttendanceSummaryDto
                    {
                        UserId = u.Id,
                        Name = u.Name ?? string.Empty,
                        EmployeeId = u.EmployeeId,
                        BranchName = role?.Branch?.Name,
                        DepartmentName = role?.Role?.Department?.Name,
                        CalendarDays = summary.CalendarDays,
                        OffDays = summary.OffDays,
                        HolidayDays = summary.HolidayDays,
                        WorkingDays = summary.WorkingDays,
                        PresentDays = summary.PresentDays,
                        PaidLeaveDays = summary.PaidLeaveDays,
                        UnpaidLeaveDays = summary.UnpaidLeaveDays,
                        LeaveDays = leaveDays,
                        AbsentDays = summary.AbsentDays,
                        LateCount = summary.LateCount,
                        LateDeductionDays = summary.LateDeductionDays,
                        EarlyExitCount = summary.EarlyExitCount,
                        EarlyInCount = summary.EarlyInCount,
                        LateExitCount = summary.LateExitCount,
                        AttendanceRatePercent = attendanceRate,
                        RiskLevel = riskLevel
                    };
                })
                .OrderBy(r => r.Name)
                .ToList();

                return Ok(new { success = true, data = result });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "The attendance report could not be built. Please try again." });
            }
        }
    }
}
