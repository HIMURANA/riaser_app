using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Lead;
using ProBix.Entity.Auth;
using ProBix.Repository;
using ProBix.Service;
using ProBix.Service.Access;
using System.Security.Claims;

namespace ProBix.Controllers
{
    /// <summary>
    /// Lead follow-up SLA reporting: how many assigned leads each seller followed up in time,
    /// how many they missed, and how long they took on average (office minutes).
    /// Managers, QC and admins see everyone; a sales advisor only sees their own numbers.
    /// </summary>
    [Route("api/lead-sla")]
    [ApiController]
    [Authorize]
    public class LeadSlaController : ControllerBase
    {

        private readonly AppDbContext _db;
        private readonly IUserRepository _userRoleRepository;

        public LeadSlaController(AppDbContext db, IUserRepository userRoleRepository)
        {
            _db = db;
            _userRoleRepository = userRoleRepository;
        }

        /// <summary>Per-seller totals + average time to follow up (completed days only).</summary>
        [HttpGet("summary")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> GetSummary([FromQuery] int? branchId, [FromQuery] int? userId, [FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate)
        {
            var scope = await ResolveScopeAsync(userId);
            if (scope.Error != null) return scope.Error;

            var rangeError = ValidateRange(fromDate, toDate);
            if (rangeError != null) return rangeError;

            var query = Filter(scope.UserId, branchId, fromDate, toDate, await this.BusinessLinesAsync(_db));

            var rows = await query
                .Where(s => s.Status != ELeadFollowUpSlaStatus.Superseded)
                .GroupBy(s => s.AssignedTo)
                .Select(g => new
                {
                    userId = g.Key,
                    totalAssigned = g.Count(),
                    followedUp = g.Count(s => s.Status == ELeadFollowUpSlaStatus.FollowedUp),
                    missed = g.Count(s => s.Status == ELeadFollowUpSlaStatus.Missed || s.Status == ELeadFollowUpSlaStatus.MissedHistorical),
                    pending = g.Count(s => s.Status == ELeadFollowUpSlaStatus.Pending),
                    responded = g.Count(s => s.ResponseMinutes != null),
                    avgResponseMinutes = g.Where(s => s.ResponseMinutes != null)
                        .Average(s => (double?)s.ResponseMinutes)
                })
                .OrderByDescending(r => r.missed)
                .ToListAsync();

            return Ok(new { success = true, data = rows });
        }

        /// <summary>The missed-follow-up log (one row per lead that fell off a seller's panel).</summary>
        [HttpGet("missed")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> GetMissed([FromQuery] int? branchId, [FromQuery] int? userId, [FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate)
        {
            var scope = await ResolveScopeAsync(userId);
            if (scope.Error != null) return scope.Error;

            var rangeError = ValidateRange(fromDate, toDate);
            if (rangeError != null) return rangeError;

            var query = Filter(scope.UserId, branchId, fromDate, toDate, await this.BusinessLinesAsync(_db));

            var rows = await query
                .Where(s => s.Status == ELeadFollowUpSlaStatus.Missed || s.Status == ELeadFollowUpSlaStatus.MissedHistorical)
                .OrderByDescending(s => s.MissedAt)
                .Select(s => new
                {
                    s.Id,
                    s.LeadId,
                    clientName = _db.Leads.Where(l => l.Id == s.LeadId).Select(l => l.ClientInformation!.FullName).FirstOrDefault(),
                    assignedTo = s.AssignedTo,
                    s.AssignedAt,
                    s.DueAt,
                    s.MissedAt,
                    s.FollowedUpAt,
                    isHistorical = s.Status == ELeadFollowUpSlaStatus.MissedHistorical,
                    s.LimitMinutes
                })
                .ToListAsync();

            return Ok(new { success = true, data = rows });
        }

        private const int MaxRangeDays = 366;

        /// <summary>Reports only cover finished days: today and the future are never included.</summary>
        private IActionResult? ValidateRange(DateTime? fromDate, DateTime? toDate)
        {
            var today = DateTime.Today;
            if (fromDate.HasValue && fromDate.Value.Date >= today)
                return BadRequest(new { success = false, message = "Start date must be before today. Today and future dates are not included." });
            if (fromDate.HasValue && toDate.HasValue && fromDate.Value.Date > toDate.Value.Date)
                return BadRequest(new { success = false, message = "Start date cannot be after end date." });
            if (fromDate.HasValue && toDate.HasValue && (toDate.Value.Date - fromDate.Value.Date).TotalDays > MaxRangeDays)
                return BadRequest(new { success = false, message = $"Date range cannot be longer than {MaxRangeDays} days." });
            return null;
        }

        private IQueryable<LeadFollowUpSla> Filter(int? userId, int? branchId, DateTime? fromDate, DateTime? toDate, BusinessLines lines)
        {
            var allLines = lines.All;
            var lineList = lines.List;
            var query = _db.LeadFollowUpSla.AsNoTracking().Where(s => allLines || lineList.Contains(s.Lead!.ClientRequirment!.Purpose));

            // Never include today or later, whatever range was asked for.
            var todayStart = new DateTimeOffset(DateTime.Today).ToUnixTimeMilliseconds();
            query = query.Where(s => s.AssignedAt < todayStart);

            if (userId.HasValue) query = query.Where(s => s.AssignedTo == userId.Value);

            if (branchId.HasValue)
            {
                var branchUsers = _db.UserRoles.Where(ur => ur.BranchId == branchId.Value).Select(ur => ur.UserId);
                query = query.Where(s => branchUsers.Contains(s.AssignedTo));
            }

            if (fromDate.HasValue)
            {
                var from = new DateTimeOffset(fromDate.Value.Date).ToUnixTimeMilliseconds();
                query = query.Where(s => s.AssignedAt >= from);
            }
            if (toDate.HasValue)
            {
                var to = new DateTimeOffset(toDate.Value.Date.AddDays(1)).ToUnixTimeMilliseconds();
                query = query.Where(s => s.AssignedAt < to);
            }

            return query;
        }

        private async Task<(int? UserId, IActionResult? Error)> ResolveScopeAsync(int? requestedUserId)
        {
            var callerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var userRoleId = User.FindFirstValue("user_role_id");
            if (string.IsNullOrEmpty(callerId) || string.IsNullOrEmpty(userRoleId))
                return (null, Unauthorized(new { success = false, message = "User identity not found" }));

            var userRole = await _userRoleRepository.GetUserRolesByIdAsync(userRoleId);
            var role = userRole?.Role;
            if (role == null)
                return (null, Ok(new { success = false, message = "User role not found" }));

            // Data scope of "lead_follow_up_speed" / "lead_follow_up_sla" in the Role Permission screen (the wider of the two wins).
            // These numbers are per person, so Branch counts as the whole team here, as before.
            var speed = await this.DataScopeAsync(AccessKeys.LeadFollowUpSpeed);
            var sla = await this.DataScopeAsync(AccessKeys.LeadFollowUpSla);
            EDataScope? scope = speed == null ? sla : sla == null ? speed : (EDataScope)Math.Max((int)speed, (int)sla);
            return scope switch
            {
                EDataScope.All or EDataScope.Branch => (requestedUserId, null),
                EDataScope.Own => (int.Parse(callerId), null),
                _ => (null, StatusCode(403, new { success = false, message = "Not allowed" }))
            };
        }
    }
}
