using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Product;
using ProBix.Entity.Sale;
using ProBix.Repository;
using ProBix.Service;
using ProBix.Service.Access;

namespace ProBix.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Microsoft.AspNetCore.Authorization.Authorize]
    public class ReportController : ControllerBase
    {
        private readonly IReportRepository _reportRepository;
        private readonly AppDbContext _db;
        private readonly IMenuPermissionChecker _permissions;

        public ReportController(IReportRepository reportRepository, AppDbContext db, IMenuPermissionChecker permissions)
        {
            _reportRepository = reportRepository;
            _db = db;
            _permissions = permissions;
        }

        [HttpGet("product-follow-up")]
        [RequirePermission("daily_activity", EPermissionType.Read)]
        public async Task<IActionResult> GetProductFollowUpReport(int? branchId = null, int? userId = null, DateTime? fromDate = null, DateTime? toDate = null)
        {
            var reportData = await _reportRepository.GetProductFollowUpAsync(branchId, userId, fromDate, toDate);
            return Ok(reportData);
        }

        [HttpGet("lead-follow-up")]
        [RequirePermission("daily_activity", EPermissionType.Read)]
        public async Task<IActionResult> GetLeadFollowUpReport(int? branchId = null, int? userId = null, DateTime? fromDate = null, DateTime? toDate = null)
        {
            var reportData = await _reportRepository.GetLeadFollowUpAsync(branchId, userId, fromDate, toDate);
            return Ok(reportData);
        }

        [HttpGet("data-entry")]
        [RequirePermission("daily_activity", EPermissionType.Read)]
        public async Task<IActionResult> GetDataEntryReport(int? branchId = null, int? userId = null, DateTime? fromDate = null, DateTime? toDate = null)
        {
            var reportData = await _reportRepository.GetDataEntryReportAsync(branchId, userId, fromDate, toDate);
            return Ok(reportData);
        }

        [HttpGet("lead-entry")]
        [RequirePermission("daily_activity", EPermissionType.Read)]
        public async Task<IActionResult> GetLeadEntryReport(int? branchId = null, int? userId = null, DateTime? fromDate = null, DateTime? toDate = null)
        {
            var reportData = await _reportRepository.GetLeadEntryReportAsync(branchId, userId, fromDate, toDate);
            return Ok(reportData);
        }

        /// <summary>
        /// Quarterly commission achievement per sales advisor and purpose: the quarter's three monthly branch targets (split evenly over
        /// the branch's advisors, as the Sales report does) against the commission the advisor earned on confirmed sales in that quarter.
        /// Needs read access to Monthly Targets.
        /// </summary>
        [HttpGet("QuarterlyCommissionAchievement")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> GetQuarterlyCommissionAchievement([FromQuery] int year, [FromQuery] int quarter)
        {
            if (quarter < 1 || quarter > 4 || year < 2000 || year > 2100)
                return BadRequest(new { success = false, message = "Pick a quarter (1-4) and a valid year." });
            if (!await _permissions.HasAsync(User, "monthly_target", EPermissionType.Read))
                return StatusCode(403, new { success = false, message = "You don't have permission to view targets and achievement." });

            var months = Enumerable.Range((quarter - 1) * 3 + 1, 3).ToList();
            static long ToMs(DateTime local) => new DateTimeOffset(local).ToUnixTimeMilliseconds();

            var branches = await _db.Branches.AsNoTracking().Select(b => new { b.Id, b.Name }).ToListAsync();
            var branchNames = branches.ToDictionary(b => b.Id, b => b.Name);

            var advisorRoles = RowAccess.RolesWith(_db, AccessKeys.PoolSalesAdvisor);
            var advisors = (await (from ur in _db.UserRoles.AsNoTracking()
                                   where advisorRoles.Contains(ur.RoleId) && ur.User!.IsActive != false && ur.User.IsSuper != true
                                   select new { ur.UserId, ur.BranchId, Name = ur.User!.Name }).ToListAsync())
                .GroupBy(a => a.UserId).Select(g => g.First()).ToList();
            var advisorsPerBranch = advisors.Where(a => a.BranchId.HasValue).GroupBy(a => a.BranchId!.Value).ToDictionary(g => g.Key, g => g.Count());

            var allTargets = await _db.MonthlyTargets.AsNoTracking().Where(t => t.IsActive).ToListAsync();
            decimal BranchQuarterTarget(int branchId, PurposeType purpose)
            {
                decimal total = 0;
                foreach (var m in months)
                {
                    var monthEnd = ToMs(new DateTime(year, m, 1).AddMonths(1));
                    var t = allTargets
                        .Where(x => x.Purpose == purpose && x.EffectiveFrom < monthEnd && (x.BranchId == branchId || x.BranchId == null))
                        .OrderByDescending(x => x.BranchId == null ? 0 : 1).ThenByDescending(x => x.EffectiveFrom)
                        .FirstOrDefault();
                    if (t != null) total += t.TargetAmount;
                }
                return total;
            }

            var earned = (await (from e in _db.SaleCommissionEntries.AsNoTracking()
                                 join s in _db.Sales.AsNoTracking() on e.SaleId equals s.Id
                                 where s.Status == ESaleStatus.Confirmed && s.Year == year && months.Contains(s.Month)
                                 select new { e.UserId, s.BranchId, Purpose = s.Product!.Purpose, e.Amount }).ToListAsync())
                .GroupBy(x => (x.UserId, x.Purpose))
                .ToDictionary(g => g.Key, g => (Amount: g.Sum(x => x.Amount), Branch: g.GroupBy(x => x.BranchId).OrderByDescending(b => b.Count()).First().Key));

            var userNames = advisors.ToDictionary(a => a.UserId, a => a.Name);
            var earnerIds = earned.Keys.Select(k => k.UserId).Except(userNames.Keys).ToList();
            if (earnerIds.Count > 0)
                foreach (var u in await _db.Users.AsNoTracking().Where(u => earnerIds.Contains(u.Id)).Select(u => new { u.Id, u.Name }).ToListAsync())
                    userNames[u.Id] = u.Name;

            var rows = new List<object>();
            foreach (var userId in userNames.Keys)
            {
                var advisorBranch = advisors.FirstOrDefault(a => a.UserId == userId)?.BranchId;
                foreach (var purpose in Enum.GetValues<PurposeType>())
                {
                    earned.TryGetValue((userId, purpose), out var got);
                    var branchId = advisorBranch ?? (got.Amount > 0 ? got.Branch : (int?)null);
                    decimal target = 0;
                    if (branchId.HasValue && advisorsPerBranch.TryGetValue(branchId.Value, out var n) && n > 0)
                        target = BranchQuarterTarget(branchId.Value, purpose) / n;
                    if (target == 0 && got.Amount == 0) continue;
                    rows.Add(new
                    {
                        user_id = userId,
                        user_name = userNames[userId],
                        branch_id = branchId,
                        branch_name = branchId.HasValue ? branchNames.GetValueOrDefault(branchId.Value) : null,
                        purpose = (int)purpose,
                        target_amount = Math.Round(target, 2),
                        earned_amount = Math.Round(got.Amount, 2),
                        achievement_percent = target > 0 ? Math.Round(got.Amount / target * 100, 1) : 0m
                    });
                }
            }
            return Ok(new { success = true, data = rows });
        }
    }
}
