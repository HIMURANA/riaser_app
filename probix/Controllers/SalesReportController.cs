using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Lead;
using ProBix.Entity.Product;
using ProBix.Entity.Sale;
using ProBix.Entity.Auth;
using ProBix.Repository;
using ProBix.Service;
using ProBix.Service.Access;
using System.Globalization;
using System.Security.Claims;

namespace ProBix.Controllers
{
    /// <summary>
    /// Sales performance report: deals, commission, monthly-target attainment, lead funnel, follow-ups
    /// and follow-up SLA per seller. Any period (daily / weekly / monthly / custom), filterable by
    /// branch and seller. Access is scoped by role: advisors see only themselves, sales managers only
    /// their branch, heads / QC / admins everything, other roles need the "sales_report" menu permission.
    /// </summary>
    [Route("api/sales-report")]
    [ApiController]
    [Authorize]
    public class SalesReportController : ControllerBase
    {
        private const int MaxRangeDays = 366;

        private readonly AppDbContext _db;
        private readonly IUserRepository _userRoleRepository;

        public SalesReportController(AppDbContext db, IUserRepository userRoleRepository)
        {
            _db = db;
            _userRoleRepository = userRoleRepository;
        }

        private static long ToMs(DateTime local) => new DateTimeOffset(local).ToUnixTimeMilliseconds();

        [HttpGet]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Get([FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate, [FromQuery] int? branchId, [FromQuery] int? userId)
        {
            // ---- period validation -------------------------------------------------------------
            var today = DateTime.Today;
            var from = (fromDate ?? new DateTime(today.Year, today.Month, 1)).Date;
            var to = (toDate ?? today).Date;
            if (from > to) return BadRequest(new { success = false, message = "Start date cannot be after end date." });
            if (to > today) return BadRequest(new { success = false, message = "End date cannot be in the future." });
            if ((to - from).TotalDays > MaxRangeDays) return BadRequest(new { success = false, message = $"Date range cannot be longer than {MaxRangeDays} days." });

            var fromMs = ToMs(from);
            var toMs = ToMs(to.AddDays(1));
            var nowMs = ToMs(DateTime.Now);

            // ---- access scope ------------------------------------------------------------------
            var scope = await ResolveScopeAsync(branchId, userId);
            if (scope.Error != null) return scope.Error;
            branchId = scope.BranchId;
            userId = scope.UserId;

            // ---- reference data ----------------------------------------------------------------
            var branches = await _db.Branches.AsNoTracking()
                .Where(b => !branchId.HasValue || b.Id == branchId.Value)
                .Select(b => new { b.Id, b.Name }).ToListAsync();

            var advisorRoles = RowAccess.RolesWith(_db, AccessKeys.PoolSalesAdvisor);
            var advisorRows = await (from ur in _db.UserRoles.AsNoTracking()
                                     where advisorRoles.Contains(ur.RoleId)
                                           && ur.User!.IsActive != false && ur.User.IsSuper != true
                                     select new { ur.UserId, ur.BranchId }).ToListAsync();
            var advisorBranch = advisorRows
                .GroupBy(a => a.UserId).ToDictionary(g => g.Key, g => g.First().BranchId);

            // ---- sales in period ---------------------------------------------------------------
            // Business lines (purpose_sell / rent / land of the selected role): sales, lead work and targets of these lines only.
            var lines = await this.BusinessLinesAsync(_db);
            var allLines = lines.All;
            var lineList = lines.List;
            var salesQuery = _db.Sales.AsNoTracking().Where(s => s.SaleDate >= fromMs && s.SaleDate < toMs);
            salesQuery = salesQuery.Where(s => allLines || lineList.Contains(s.Product!.Purpose));
            if (branchId.HasValue) salesQuery = salesQuery.Where(s => s.BranchId == branchId.Value);
            if (userId.HasValue) salesQuery = salesQuery.Where(s => s.SalePersonId == userId.Value);

            var sales = await salesQuery.Select(s => new SaleRow
            {
                Id = s.Id,
                SaleDate = s.SaleDate,
                Status = s.Status,
                BranchId = s.BranchId,
                SalePersonId = s.SalePersonId,
                ProductId = s.ProductId,
                TotalCommission = s.TotalCommission,
                NetCommission = s.NetCommission,
                Purpose = s.Product!.Purpose,
                Title = s.Product.Title,
                PropertyCode = s.Product.PropertyId
            }).ToListAsync();

            var productIds = sales.Select(s => s.ProductId).Distinct().ToList();
            var offerPrices = (await _db.ProductPrice.AsNoTracking()
                    .Where(p => productIds.Contains(p.PropertyId))
                    .Select(p => new { p.PropertyId, p.OfferPrice, p.Id }).ToListAsync())
                .GroupBy(p => p.PropertyId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.Id).First().OfferPrice);

            var confirmed = sales.Where(s => s.Status == ESaleStatus.Confirmed).ToList();
            var confirmedIds = confirmed.Select(s => s.Id).ToList();

            var personalCommission = (await _db.SaleCommissionEntries.AsNoTracking()
                    .Where(e => confirmedIds.Contains(e.SaleId))
                    .Select(e => new { e.UserId, e.Amount }).ToListAsync())
                .GroupBy(e => e.UserId).ToDictionary(g => g.Key, g => g.Sum(e => e.Amount));

            // ---- candidate sellers -------------------------------------------------------------
            var sellerIds = advisorBranch
                .Where(a => (!branchId.HasValue || a.Value == branchId) && (!userId.HasValue || a.Key == userId))
                .Select(a => a.Key)
                .Union(sales.Select(s => s.SalePersonId))
                .Distinct().ToList();
            if (userId.HasValue) sellerIds = sellerIds.Where(id => id == userId.Value).ToList();

            // ---- lead assignment + funnel ------------------------------------------------------
            var assigned = (await _db.LeadActivities.AsNoTracking()
                    .Where(a => allLines || lineList.Contains(a.Lead!.ClientRequirment!.Purpose))
                    .Where(a => a.AssignTo != null && sellerIds.Contains(a.AssignTo.Value) && a.CreatedAt >= fromMs && a.CreatedAt < toMs
                                && (a.Status == LeadActivityStatus.Assign || a.Status == LeadActivityStatus.Transfer))
                    .Select(a => new { a.LeadId, AssignTo = a.AssignTo!.Value }).ToListAsync())
                .GroupBy(a => a.AssignTo).ToDictionary(g => g.Key, g => g.Select(x => x.LeadId).Distinct().Count());

            var progress = (await _db.LeadActivities.AsNoTracking()
                    .Where(a => allLines || lineList.Contains(a.Lead!.ClientRequirment!.Purpose))
                    .Where(a => sellerIds.Contains(a.CreatedBy) && a.CreatedAt >= fromMs && a.CreatedAt < toMs
                                && a.Status >= LeadActivityStatus.KYC && a.Status <= LeadActivityStatus.Junk)
                    .Select(a => new { a.CreatedBy, a.LeadId, a.Status, a.TokenAmount }).ToListAsync())
                .GroupBy(a => a.CreatedBy).ToDictionary(g => g.Key, g => g.ToList());

            // ---- follow-ups (credited to whoever completed them, else the lead's current assignee) ----
            var followUps = await _db.LeadFollowUp.AsNoTracking()
                    .Where(f => allLines || lineList.Contains(f.Lead!.ClientRequirment!.Purpose))
                .Where(f => f.FollowUpDate >= fromMs && f.FollowUpDate < toMs
                            && f.CompletedNote != "Lead reassigned" && f.CompletedNote != "Lead transferred")
                .Select(f => new { f.LeadId, f.IsCompleted, f.CompletedDate, f.FollowUpDate, f.UpdatedBy }).ToListAsync();
            var fuLeadIds = followUps.Select(f => f.LeadId).Distinct().ToList();
            var currentAssignee = (await _db.LeadActivities.AsNoTracking()
                    .Where(a => allLines || lineList.Contains(a.Lead!.ClientRequirment!.Purpose))
                    .Where(a => a.AssignTo != null && fuLeadIds.Contains(a.LeadId)
                                && (a.Status == LeadActivityStatus.Assign || a.Status == LeadActivityStatus.Transfer))
                    .Select(a => new { a.LeadId, AssignTo = a.AssignTo!.Value, a.CreatedAt, a.Id }).ToListAsync())
                .GroupBy(a => a.LeadId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id).First().AssignTo);

            // Same rule as the Lead report, so both reports credit a follow-up to the same person: whoever completed it,
            // otherwise the lead's current assignee.
            int? FollowUpOwner(int leadId, bool completed, int? completedBy) =>
                completed && completedBy.HasValue ? completedBy : currentAssignee.TryGetValue(leadId, out var asg) ? asg : null;

            var followUpBySeller = followUps
                .Select(f => (Owner: FollowUpOwner(f.LeadId, f.IsCompleted, f.UpdatedBy), F: f))
                .Where(x => x.Owner.HasValue && sellerIds.Contains(x.Owner.Value))
                .GroupBy(x => x.Owner!.Value)
                .ToDictionary(g => g.Key, g => new
                {
                    Total = g.Count(),
                    Completed = g.Count(x => x.F.IsCompleted),
                    OnTime = g.Count(x => x.F.IsCompleted && x.F.CompletedDate != null && x.F.CompletedDate <= x.F.FollowUpDate),
                    Overdue = g.Count(x => !x.F.IsCompleted && x.F.FollowUpDate < nowMs),
                    Upcoming = g.Count(x => !x.F.IsCompleted && x.F.FollowUpDate >= nowMs)
                });

            // ---- follow-up SLA -----------------------------------------------------------------
            var slaBySeller = (await _db.LeadFollowUpSla.AsNoTracking()
                    .Where(s => allLines || lineList.Contains(s.Lead!.ClientRequirment!.Purpose))
                    .Where(s => sellerIds.Contains(s.AssignedTo) && s.AssignedAt >= fromMs && s.AssignedAt < toMs
                                && s.Status != ELeadFollowUpSlaStatus.Superseded)
                    .Select(s => new { s.AssignedTo, s.Status, s.ResponseMinutes }).ToListAsync())
                .GroupBy(s => s.AssignedTo)
                .ToDictionary(g => g.Key, g => new
                {
                    OnTime = g.Count(s => s.Status == ELeadFollowUpSlaStatus.FollowedUp),
                    Missed = g.Count(s => s.Status == ELeadFollowUpSlaStatus.Missed || s.Status == ELeadFollowUpSlaStatus.MissedHistorical),
                    Avg = g.Where(s => s.ResponseMinutes != null).Select(s => (double)s.ResponseMinutes!.Value).DefaultIfEmpty(-1).Average()
                });

            // ---- monthly targets ---------------------------------------------------------------
            var months = new List<(int Year, int Month)>();
            for (var d = new DateTime(from.Year, from.Month, 1); d <= to; d = d.AddMonths(1)) months.Add((d.Year, d.Month));

            var allTargets = await _db.MonthlyTargets.AsNoTracking().Where(t => t.IsActive).ToListAsync();
            var monthAchieved = (await _db.Sales.AsNoTracking()
                    .Where(s => allLines || lineList.Contains(s.Product!.Purpose))
                    .Where(s => s.Status == ESaleStatus.Confirmed && (!branchId.HasValue || s.BranchId == branchId.Value)
                                && s.Year >= from.Year - 0 && s.Year <= to.Year)
                    .Select(s => new { s.BranchId, s.Year, s.Month, Purpose = s.Product!.Purpose, s.TotalCommission }).ToListAsync())
                .Where(s => months.Contains((s.Year, s.Month)))
                .GroupBy(s => (s.BranchId, s.Year, s.Month, s.Purpose))
                .ToDictionary(g => g.Key, g => g.Sum(x => x.TotalCommission));

            var targets = new List<object>();
            var branchMonthTarget = new Dictionary<(int Branch, int Year, int Month), decimal>();
            foreach (var (year, month) in months)
            {
                var monthEndMs = ToMs(new DateTime(year, month, 1).AddMonths(1));
                foreach (var b in branches)
                    foreach (var purpose in Enum.GetValues<PurposeType>())
                    {
                        var t = allTargets
                            .Where(x => x.Purpose == purpose && x.EffectiveFrom < monthEndMs && (x.BranchId == b.Id || x.BranchId == null))
                            .OrderByDescending(x => x.BranchId == null ? 0 : 1).ThenByDescending(x => x.EffectiveFrom)
                            .FirstOrDefault();
                        if (t == null) continue;

                        monthAchieved.TryGetValue((b.Id, year, month, purpose), out var achieved);
                        targets.Add(new { year, month, branchId = b.Id, purpose = purpose.ToString(), target = t.TargetAmount, achieved });
                        branchMonthTarget[(b.Id, year, month)] = branchMonthTarget.GetValueOrDefault((b.Id, year, month)) + t.TargetAmount;
                    }
            }

            // Prorated share of each branch's targets for the part of each month inside the period.
            decimal ProratedBranchTarget(int branch)
            {
                decimal total = 0;
                foreach (var (year, month) in months)
                {
                    if (!branchMonthTarget.TryGetValue((branch, year, month), out var monthly)) continue;
                    var monthStart = new DateTime(year, month, 1);
                    var monthEnd = monthStart.AddMonths(1).AddDays(-1);
                    var overlapStart = from > monthStart ? from : monthStart;
                    var overlapEnd = to < monthEnd ? to : monthEnd;
                    var days = (overlapEnd - overlapStart).TotalDays + 1;
                    total += monthly * (decimal)(days / DateTime.DaysInMonth(year, month));
                }
                return total;
            }

            // ---- per-seller rows ---------------------------------------------------------------
            var advisorsPerBranch = advisorBranch.Where(a => a.Value.HasValue).GroupBy(a => a.Value!.Value).ToDictionary(g => g.Key, g => g.Count());

            var sellers = sellerIds.Select(id =>
            {
                var mine = confirmed.Where(s => s.SalePersonId == id).ToList();
                var myBranch = mine.GroupBy(s => s.BranchId).OrderByDescending(g => g.Count()).Select(g => (int?)g.Key).FirstOrDefault()
                               ?? (advisorBranch.TryGetValue(id, out var ab) ? ab : null);
                var totalCommission = mine.Sum(s => s.TotalCommission);

                decimal targetShare = 0;
                if (myBranch.HasValue && advisorsPerBranch.TryGetValue(myBranch.Value, out var n) && n > 0)
                    targetShare = ProratedBranchTarget(myBranch.Value) / n;

                progress.TryGetValue(id, out var prog);
                prog ??= new();
                int Distinct(LeadActivityStatus st) => prog.Where(p => p.Status == st).Select(p => p.LeadId).Distinct().Count();

                followUpBySeller.TryGetValue(id, out var fu);
                slaBySeller.TryGetValue(id, out var sla);
                var leads = assigned.GetValueOrDefault(id);

                return new
                {
                    userId = id,
                    branchId = myBranch,
                    salesCount = mine.Count,
                    sellCount = mine.Count(s => s.Purpose == PurposeType.Sell),
                    rentCount = mine.Count(s => s.Purpose == PurposeType.Rent),
                    landCount = mine.Count(s => s.Purpose == PurposeType.Land),
                    draftCount = sales.Count(s => s.SalePersonId == id && s.Status == ESaleStatus.Draft),
                    totalCommission,
                    netCommission = mine.Sum(s => s.NetCommission),
                    dealValue = mine.Sum(s => offerPrices.GetValueOrDefault(s.ProductId)),
                    personalCommission = personalCommission.GetValueOrDefault(id),
                    targetShare,
                    targetPct = targetShare > 0 ? Math.Round(totalCommission / targetShare * 100, 1) : (decimal?)null,
                    leadsAssigned = leads,
                    conversionRate = leads > 0 ? Math.Round((double)mine.Count / leads * 100, 1) : (double?)null,
                    kyc = Distinct(LeadActivityStatus.KYC),
                    prospect = Distinct(LeadActivityStatus.Prospect),
                    highProspect = Distinct(LeadActivityStatus.HighProspect),
                    token = Distinct(LeadActivityStatus.Token),
                    registration = Distinct(LeadActivityStatus.Registration),
                    hold = Distinct(LeadActivityStatus.Hold),
                    junk = Distinct(LeadActivityStatus.Junk),
                    tokenAmount = prog.Where(p => p.Status == LeadActivityStatus.Token).Sum(p => p.TokenAmount ?? 0),
                    followUpsTotal = fu?.Total ?? 0,
                    followUpsCompleted = fu?.Completed ?? 0,
                    followUpsOnTime = fu?.OnTime ?? 0,
                    followUpsOverdue = fu?.Overdue ?? 0,
                    followUpsUpcoming = fu?.Upcoming ?? 0,
                    followUpRate = fu != null && fu.Total > 0 ? Math.Round((double)fu.Completed / fu.Total * 100, 1) : (double?)null,
                    slaOnTime = sla?.OnTime ?? 0,
                    slaMissed = sla?.Missed ?? 0,
                    avgResponseMinutes = sla != null && sla.Avg >= 0 ? Math.Round(sla.Avg, 0) : (double?)null
                };
            })
            // Hide sellers with nothing at all in the period so the table stays readable.
            .Where(s => s.salesCount > 0 || s.draftCount > 0 || s.leadsAssigned > 0 || s.followUpsTotal > 0 || s.slaOnTime + s.slaMissed > 0 || s.kyc + s.prospect + s.highProspect + s.token + s.registration > 0)
            .OrderByDescending(s => s.totalCommission).ThenByDescending(s => s.salesCount)
            .ToList();

            // ---- trend -------------------------------------------------------------------------
            var byMonth = (to - from).TotalDays > 92;
            var trendMap = confirmed
                .GroupBy(s => DateTimeOffset.FromUnixTimeMilliseconds(s.SaleDate).ToLocalTime().DateTime.ToString(byMonth ? "yyyy-MM" : "yyyy-MM-dd", CultureInfo.InvariantCulture))
                .ToDictionary(g => g.Key, g => new { count = g.Count(), commission = g.Sum(x => x.TotalCommission) });
            var trend = new List<object>();
            if (byMonth)
                for (var d = new DateTime(from.Year, from.Month, 1); d <= to; d = d.AddMonths(1))
                {
                    var key = d.ToString("yyyy-MM", CultureInfo.InvariantCulture);
                    trendMap.TryGetValue(key, out var v);
                    trend.Add(new { date = key, salesCount = v?.count ?? 0, commission = v?.commission ?? 0m });
                }
            else
                for (var d = from; d <= to; d = d.AddDays(1))
                {
                    var key = d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                    trendMap.TryGetValue(key, out var v);
                    trend.Add(new { date = key, salesCount = v?.count ?? 0, commission = v?.commission ?? 0m });
                }

            // ---- branch summary + deals --------------------------------------------------------
            var branchSummary = branches.Select(b =>
            {
                var bs = confirmed.Where(s => s.BranchId == b.Id).ToList();
                return new { branchId = b.Id, name = b.Name, salesCount = bs.Count, totalCommission = bs.Sum(s => s.TotalCommission), netCommission = bs.Sum(s => s.NetCommission) };
            }).ToList();

            var deals = sales.OrderByDescending(s => s.SaleDate).Take(300).Select(s => new
            {
                s.Id,
                saleDate = s.SaleDate,
                title = s.Title,
                propertyCode = s.PropertyCode,
                purpose = s.Purpose.ToString(),
                branchId = s.BranchId,
                salePersonId = s.SalePersonId,
                totalCommission = s.TotalCommission,
                netCommission = s.NetCommission,
                dealValue = offerPrices.GetValueOrDefault(s.ProductId),
                status = s.Status.ToString()
            }).ToList();

            var kpi = new
            {
                salesCount = confirmed.Count,
                draftCount = sales.Count - confirmed.Count,
                totalCommission = confirmed.Sum(s => s.TotalCommission),
                netCommission = confirmed.Sum(s => s.NetCommission),
                dealValue = confirmed.Sum(s => offerPrices.GetValueOrDefault(s.ProductId)),
                avgCommission = confirmed.Count > 0 ? Math.Round(confirmed.Average(s => s.TotalCommission), 0) : 0m,
                sellCount = confirmed.Count(s => s.Purpose == PurposeType.Sell),
                rentCount = confirmed.Count(s => s.Purpose == PurposeType.Rent),
                landCount = confirmed.Count(s => s.Purpose == PurposeType.Land),
                leadsAssigned = sellers.Sum(s => s.leadsAssigned),
                followUpsTotal = sellers.Sum(s => s.followUpsTotal),
                followUpsCompleted = sellers.Sum(s => s.followUpsCompleted),
                followUpsOverdue = sellers.Sum(s => s.followUpsOverdue),
                tokenAmount = sellers.Sum(s => s.tokenAmount),
                registrations = sellers.Sum(s => s.registration)
            };

            return Ok(new
            {
                success = true,
                data = new
                {
                    period = new { from = from.ToString("yyyy-MM-dd"), to = to.ToString("yyyy-MM-dd"), bucket = byMonth ? "month" : "day" },
                    kpi,
                    sellers,
                    targets,
                    trend,
                    branches = branchSummary,
                    deals
                }
            });
        }

        private async Task<(int? BranchId, int? UserId, IActionResult? Error)> ResolveScopeAsync(int? requestedBranch, int? requestedUser)
        {
            var callerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var userRoleId = User.FindFirstValue("user_role_id");
            if (string.IsNullOrEmpty(callerId) || string.IsNullOrEmpty(userRoleId))
                return (null, null, Unauthorized(new { success = false, message = "User identity not found" }));

            var userRole = await _userRoleRepository.GetUserRolesByIdAsync(userRoleId);
            var role = userRole?.Role;
            if (userRole == null || role == null)
                return (null, null, Ok(new { success = false, message = "User role not found" }));

            // Who sees what is the data scope of "sales_report" in the Role Permission screen (no read = not allowed).
            switch (await this.DataScopeAsync(AccessKeys.SalesReport))
            {
                case EDataScope.All:
                    return (requestedBranch, requestedUser, null);
                case EDataScope.Branch:
                    return (userRole.BranchId ?? requestedBranch, requestedUser, null);
                case EDataScope.Own:
                    return (userRole.BranchId, int.Parse(callerId), null);
                default:
                    return (null, null, StatusCode(403, new { success = false, message = "Not allowed" }));
            }
        }

        private class SaleRow
        {
            public int Id { get; set; }
            public long SaleDate { get; set; }
            public ESaleStatus Status { get; set; }
            public int BranchId { get; set; }
            public int SalePersonId { get; set; }
            public int ProductId { get; set; }
            public decimal TotalCommission { get; set; }
            public decimal NetCommission { get; set; }
            public PurposeType Purpose { get; set; }
            public string? Title { get; set; }
            public string? PropertyCode { get; set; }
        }
    }
}
