using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Product;
using ProBix.Entity.Auth;
using ProBix.Repository;
using ProBix.Service;
using ProBix.Service.Access;
using System.Globalization;
using System.Security.Claims;
using System.Text.RegularExpressions;

namespace ProBix.Controllers
{
    /// <summary>
    /// Product report: collection → listing approval → features/pricing/visual/MOU → onboard → sold out,
    /// live inventory by location / size / price / land area, product-person and data-collector activity
    /// (with "not working properly" flags) and product follow-up MIS (missed follow-ups).
    /// </summary>
    [Route("api/product-report")]
    [ApiController]
    [Authorize]
    public class ProductReportController : ControllerBase
    {
        private const int MaxRangeDays = 366;
        private const double SqftPerKatha = 720;
        private const double DayMs = 86_400_000.0;

        private readonly AppDbContext _db;
        private readonly IUserRepository _userRoleRepository;

        public ProductReportController(AppDbContext db, IUserRepository userRoleRepository)
        {
            _db = db;
            _userRoleRepository = userRoleRepository;
        }

        private static long ToMs(DateTime local) => new DateTimeOffset(local).ToUnixTimeMilliseconds();

        private static string StageOf(ProductOnboardStatus s) => s switch
        {
            ProductOnboardStatus.ApproveForListing => "ApprovedForListing",
            ProductOnboardStatus.AddFeatureAndAmenities => "Features",
            ProductOnboardStatus.AddPricingAndCommission => "Pricing",
            ProductOnboardStatus.VisualDone => "Visual",
            ProductOnboardStatus.MouDone => "Mou",
            ProductOnboardStatus.OnboardRequest => "OnboardRequested",
            ProductOnboardStatus.ApproveOnboard => "Onboarded",
            ProductOnboardStatus.SoldOut => "SoldOut",
            ProductOnboardStatus.RejectListing or ProductOnboardStatus.RejectOnboard => "Rejected",
            _ => "DataCollected"
        };

        private static readonly string[] OpenStages = { "DataCollected", "ApprovedForListing", "Features", "Pricing", "Visual", "Mou", "OnboardRequested" };
        private static readonly string[] StageOrder = { "DataCollected", "ApprovedForListing", "Features", "Pricing", "Visual", "Mou", "OnboardRequested", "Onboarded", "SoldOut", "Rejected" };

        private static double ToSqft(double v, int? unitId) => unitId switch
        {
            1 => v * SqftPerKatha,
            2 => v * 14400,
            3 => v * 435.6,
            4 => v * 43560,
            5 => v * 107639,
            6 or 8 => v * 10.7639,
            9 => v * 9,
            _ => v
        };

        private static double? ParseNumber(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            var m = Regex.Match(text.Replace(",", ""), @"\d+(\.\d+)?");
            return m.Success && double.TryParse(m.Value, NumberStyles.Any, CultureInfo.InvariantCulture, out var d) && d > 0 ? d : null;
        }

        [HttpGet]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Get([FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate, [FromQuery] int? branchId,
            [FromQuery] PurposeType? purpose, [FromQuery] int? productPersonId, [FromQuery] int? dcId, [FromQuery] int? stuckDays)
        {
            // ---- validation --------------------------------------------------------------------
            var today = DateTime.Today;
            var from = (fromDate ?? new DateTime(today.Year, today.Month, 1)).Date;
            var to = (toDate ?? today).Date;
            var stuckAfter = stuckDays ?? 7;
            if (from > to) return BadRequest(new { success = false, message = "Start date cannot be after end date." });
            if (to > today) return BadRequest(new { success = false, message = "End date cannot be in the future." });
            if ((to - from).TotalDays > MaxRangeDays) return BadRequest(new { success = false, message = $"Date range cannot be longer than {MaxRangeDays} days." });
            if (stuckAfter < 1 || stuckAfter > 90) return BadRequest(new { success = false, message = "\"Stuck after\" must be between 1 and 90 days." });

            var fromMs = ToMs(from);
            var toMs = ToMs(to.AddDays(1));
            var nowMs = ToMs(DateTime.Now);

            var scope = await ResolveScopeAsync(branchId, productPersonId, dcId);
            if (scope.Error != null) return scope.Error;
            branchId = scope.BranchId;
            productPersonId = scope.PersonId;
            dcId = scope.DcId;

            // ---- products in scope -------------------------------------------------------------
            var q = _db.ProductBasicInfo.AsNoTracking().AsQueryable();
            // Business lines (purpose_*): activities and follow-ups below are limited to these products too.
            var lines = await this.BusinessLinesAsync(_db);
            var allLines = lines.All;
            var lineList = lines.List;
            q = q.Where(p => allLines || lineList.Contains(p.Purpose));
            if (branchId.HasValue) q = q.Where(p => p.BranchId == branchId.Value);
            if (purpose.HasValue) q = q.Where(p => p.Purpose == purpose.Value);
            if (productPersonId.HasValue) q = q.Where(p => p.ProductPersonId == productPersonId.Value);
            if (dcId.HasValue) q = q.Where(p => p.DcId == dcId.Value);

            var products = await q.Select(p => new ProductRow
            {
                Id = p.Id,
                Code = p.PropertyId,
                Title = p.Title,
                CreatedAt = p.CreatedAt,
                DcId = p.DcId,
                PersonId = p.ProductPersonId,
                BranchId = p.BranchId,
                Purpose = p.Purpose,
                TypeName = p.PropertyType != null ? p.PropertyType.Name : null,
                IsLand = p.PropertyType != null && p.PropertyType.IsLand,
                City = p.City != null ? p.City.Name : null,
                Area = p.Area != null ? p.Area.Name : null,
                Size = p.Size,
                SizeUnit = p.MeasurementUnitId,
                LandSize = p.LandSize,
                LandUnit = p.landMouUnitId,
                Asking = p.AskingPrice
            }).ToListAsync();
            var byId = products.ToDictionary(p => p.Id);

            var offer = (await _db.ProductPrice.AsNoTracking().Select(x => new { x.PropertyId, x.OfferPrice, x.Id }).ToListAsync())
                .Where(x => byId.ContainsKey(x.PropertyId))
                .GroupBy(x => x.PropertyId).ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.Id).First().OfferPrice);

            var acts = (await _db.ProductOnboardActivities.AsNoTracking()
                    .Select(a => new ActRow { Id = a.Id, ProductId = a.ProductId, Status = a.Status, CreatedAt = a.CreatedAt, CreatedBy = a.CreatedBy }).ToListAsync())
                .Where(a => byId.ContainsKey(a.ProductId))
                .GroupBy(a => a.ProductId).ToDictionary(g => g.Key, g => g.OrderBy(a => a.CreatedAt).ThenBy(a => a.Id).ToList());

            foreach (var p in products)
            {
                var list = acts.GetValueOrDefault(p.Id) ?? new List<ActRow>();
                p.Acts = list;
                var last = list.Count > 0 ? list[^1] : null;
                p.Stage = last != null ? StageOf(last.Status) : "DataCollected";
                p.StageSince = last?.CreatedAt ?? p.CreatedAt;
                p.DaysInStage = Math.Max(0, (nowMs - p.StageSince) / DayMs);
                p.Price = offer.TryGetValue(p.Id, out var op) ? (double)op : ParseNumber(p.Asking);
                var size = ParseNumber(p.Size);
                var land = ParseNumber(p.LandSize);
                p.LandSqft = land.HasValue ? ToSqft(land.Value, p.LandUnit) : null;
                p.Sqft = size.HasValue ? ToSqft(size.Value, p.SizeUnit) : p.LandSqft;
                p.OnboardedAt = list.FirstOrDefault(a => a.Status == ProductOnboardStatus.ApproveOnboard)?.CreatedAt;
                p.ApprovedAt = list.FirstOrDefault(a => a.Status == ProductOnboardStatus.ApproveForListing)?.CreatedAt;
                p.SoldAt = list.LastOrDefault(a => a.Status == ProductOnboardStatus.SoldOut)?.CreatedAt;
            }

            bool InPeriod(long ms) => ms >= fromMs && ms < toMs;

            // ---- follow-ups --------------------------------------------------------------------
            var fu = (await _db.ProductFollowUp.AsNoTracking()
                    .Where(f => (f.FollowUpDate >= fromMs && f.FollowUpDate < toMs) || !f.isCompleted)
                    .Select(f => new FuRow { ProductId = f.PropertyId, Type = f.FollowUpType, Date = f.FollowUpDate, Done = f.isCompleted, DoneAt = f.UpdatedAt }).ToListAsync())
                .Where(f => byId.ContainsKey(f.ProductId)).ToList();
            foreach (var f in fu) f.Owner = byId[f.ProductId].PersonId;
            var fuDue = fu.Where(f => InPeriod(f.Date)).ToList();
            var fuBacklog = fu.Where(f => !f.Done && f.Date < nowMs).ToList();

            // ---- users -------------------------------------------------------------------------
            // Teams come from user pools (Role Permission > Access Rules), not from department ids.
            var personRoles = RowAccess.RolesWith(_db, AccessKeys.PoolProductAdvisor);
            var collectorRoles = RowAccess.RolesWith(_db, AccessKeys.PoolDataCollector);
            var userRows = await (from ur in _db.UserRoles.AsNoTracking()
                                  select new { ur.UserId, ur.BranchId, Person = personRoles.Contains(ur.RoleId), Collector = collectorRoles.Contains(ur.RoleId), Active = ur.User!.IsActive != false, Super = ur.User.IsSuper == true }).ToListAsync();
            var personIds = userRows.Where(u => u.Person && u.Active && !u.Super && (!branchId.HasValue || u.BranchId == branchId)).Select(u => u.UserId)
                .Union(products.Where(p => p.PersonId.HasValue).Select(p => p.PersonId!.Value)).Distinct()
                .Where(id => !productPersonId.HasValue || id == productPersonId).ToList();
            var collectorIds = userRows.Where(u => u.Collector && u.Active && !u.Super && (!branchId.HasValue || u.BranchId == branchId)).Select(u => u.UserId)
                .Union(products.Select(p => p.DcId)).Distinct()
                .Where(id => !dcId.HasValue || id == dcId).ToList();

            // ---- period events -----------------------------------------------------------------
            var allActs = products.SelectMany(p => p.Acts.Select(a => (P: p, A: a))).ToList();
            var evOnboarded = allActs.Where(x => x.A.Status == ProductOnboardStatus.ApproveOnboard && InPeriod(x.A.CreatedAt)).ToList();
            var evRejected = allActs.Where(x => (x.A.Status == ProductOnboardStatus.RejectListing || x.A.Status == ProductOnboardStatus.RejectOnboard) && InPeriod(x.A.CreatedAt)).ToList();
            var evSold = allActs.Where(x => x.A.Status == ProductOnboardStatus.SoldOut && InPeriod(x.A.CreatedAt)).ToList();
            var evApproved = allActs.Where(x => x.A.Status == ProductOnboardStatus.ApproveForListing && InPeriod(x.A.CreatedAt)).ToList();
            var collected = products.Where(p => InPeriod(p.CreatedAt)).ToList();

            double? Avg(IEnumerable<double> v) { var l = v.ToList(); return l.Count > 0 ? Math.Round(l.Average(), 1) : null; }

            // ---- KPI ---------------------------------------------------------------------------
            var stageCounts = StageOrder.Select(s => new { stage = s, count = products.Count(p => p.Stage == s) }).ToList();
            var open = products.Where(p => OpenStages.Contains(p.Stage)).ToList();
            var stuck = open.Where(p => p.DaysInStage > stuckAfter).ToList();

            var kpi = new
            {
                collected = collected.Count,
                approvedForListing = evApproved.Select(x => x.P.Id).Distinct().Count(),
                onboarded = evOnboarded.Select(x => x.P.Id).Distinct().Count(),
                rejected = evRejected.Select(x => x.P.Id).Distinct().Count(),
                soldOut = evSold.Select(x => x.P.Id).Distinct().Count(),
                totalProducts = products.Count,
                liveInventory = products.Count(p => p.Stage == "Onboarded"),
                inPipeline = open.Count,
                stuck = stuck.Count,
                unassigned = products.Count(p => !p.PersonId.HasValue),
                avgDaysToApproval = Avg(collected.Where(p => p.ApprovedAt.HasValue).Select(p => (p.ApprovedAt!.Value - p.CreatedAt) / DayMs)),
                avgDaysToOnboard = Avg(collected.Where(p => p.OnboardedAt.HasValue).Select(p => (p.OnboardedAt!.Value - p.CreatedAt) / DayMs)),
                avgDaysToSell = Avg(evSold.Where(x => x.P.OnboardedAt.HasValue).Select(x => (x.A.CreatedAt - x.P.OnboardedAt!.Value) / DayMs)),
                followUpsDue = fuDue.Count,
                followUpsDone = fuDue.Count(f => f.Done),
                followUpsMissed = fuDue.Count(f => !f.Done && f.Date < nowMs),
                followUpsBacklog = fuBacklog.Count
            };

            // ---- funnel for the products collected in the period -------------------------------
            bool Reached(ProductRow p, params ProductOnboardStatus[] s) => p.Acts.Any(a => s.Contains(a.Status));
            var funnel = new[]
            {
                new { stage = "Data collected", reached = collected.Count },
                new { stage = "Approved for listing", reached = collected.Count(p => Reached(p, ProductOnboardStatus.ApproveForListing)) },
                new { stage = "Features added", reached = collected.Count(p => Reached(p, ProductOnboardStatus.AddFeatureAndAmenities)) },
                new { stage = "Pricing added", reached = collected.Count(p => Reached(p, ProductOnboardStatus.AddPricingAndCommission)) },
                new { stage = "Visual done", reached = collected.Count(p => Reached(p, ProductOnboardStatus.VisualDone)) },
                new { stage = "MOU done", reached = collected.Count(p => Reached(p, ProductOnboardStatus.MouDone)) },
                new { stage = "Onboard requested", reached = collected.Count(p => Reached(p, ProductOnboardStatus.OnboardRequest)) },
                new { stage = "Onboarded", reached = collected.Count(p => Reached(p, ProductOnboardStatus.ApproveOnboard)) },
                new { stage = "Sold out", reached = collected.Count(p => Reached(p, ProductOnboardStatus.SoldOut)) }
            };

            // ---- live inventory (onboarded, not sold/rejected) ---------------------------------
            var live = products.Where(p => p.Stage == "Onboarded").ToList();
            var isSale = (ProductRow p) => p.Purpose != PurposeType.Rent;

            object Bucket(string label, int count) => new { label, count };
            List<object> Buckets(IEnumerable<double> values, (string Label, double Min, double Max)[] defs) =>
                defs.Select(d => Bucket(d.Label, values.Count(v => v >= d.Min && v < d.Max))).ToList();

            var sqftDefs = new (string, double, double)[] { ("< 600", 0, 600), ("600–1,000", 600, 1000), ("1,000–1,500", 1000, 1500), ("1,500–2,000", 1500, 2000), ("2,000–3,000", 2000, 3000), ("3,000+", 3000, double.MaxValue) };
            var kathaDefs = new (string, double, double)[] { ("< 3 katha", 0, 3), ("3–5", 3, 5), ("5–10", 5, 10), ("10–20", 10, 20), ("20+", 20, double.MaxValue) };
            var salePriceDefs = new (string, double, double)[] { ("< 50 Lac", 0, 5e6), ("50 Lac–1 Cr", 5e6, 1e7), ("1–2 Cr", 1e7, 2e7), ("2–3 Cr", 2e7, 3e7), ("3–5 Cr", 3e7, 5e7), ("5–10 Cr", 5e7, 1e8), ("10 Cr+", 1e8, double.MaxValue) };
            var rentPriceDefs = new (string, double, double)[] { ("< 15k", 0, 15000), ("15–25k", 15000, 25000), ("25–40k", 25000, 40000), ("40–60k", 40000, 60000), ("60k+", 60000, double.MaxValue) };

            var areaTable = live.GroupBy(p => (p.City ?? "—", p.Area ?? "Unknown")).Select(g =>
            {
                var sale = g.Where(p => isSale(p) && p.Price.HasValue).ToList();
                var withPsf = sale.Where(p => p.Sqft.HasValue && p.Sqft > 0).ToList();
                return new
                {
                    city = g.Key.Item1,
                    area = g.Key.Item2,
                    count = g.Count(),
                    sell = g.Count(p => p.Purpose == PurposeType.Sell),
                    rent = g.Count(p => p.Purpose == PurposeType.Rent),
                    land = g.Count(p => p.Purpose == PurposeType.Land),
                    avgPrice = sale.Count > 0 ? Math.Round(sale.Average(p => p.Price!.Value), 0) : (double?)null,
                    avgSqft = g.Where(p => p.Sqft.HasValue).Select(p => p.Sqft!.Value).DefaultIfEmpty(-1).Average() is var a && a > 0 ? Math.Round(a, 0) : (double?)null,
                    avgPricePerSqft = withPsf.Count > 0 ? Math.Round(withPsf.Average(p => p.Price!.Value / p.Sqft!.Value), 0) : (double?)null
                };
            }).OrderByDescending(x => x.count).Take(25).ToList();

            var inventory = new
            {
                total = live.Count,
                byPurpose = new[] { PurposeType.Sell, PurposeType.Rent, PurposeType.Land }.Select(x => new { name = x.ToString(), count = live.Count(p => p.Purpose == x) }).ToList(),
                byCity = live.GroupBy(p => p.City ?? "Unknown").Select(g => new { name = g.Key, count = g.Count() }).OrderByDescending(x => x.count).Take(10).ToList(),
                byType = live.GroupBy(p => p.TypeName ?? "Unknown").Select(g => new { name = g.Key, count = g.Count() }).OrderByDescending(x => x.count).Take(10).ToList(),
                areas = areaTable,
                sqftBuckets = Buckets(live.Where(p => !p.IsLand && p.Sqft.HasValue).Select(p => p.Sqft!.Value), sqftDefs),
                landBuckets = Buckets(live.Where(p => p.LandSqft.HasValue).Select(p => p.LandSqft!.Value / SqftPerKatha), kathaDefs),
                salePriceBuckets = Buckets(live.Where(p => isSale(p) && p.Price.HasValue).Select(p => p.Price!.Value), salePriceDefs),
                rentPriceBuckets = Buckets(live.Where(p => p.Purpose == PurposeType.Rent && p.Price.HasValue).Select(p => p.Price!.Value), rentPriceDefs),
                missingPrice = live.Count(p => !p.Price.HasValue),
                missingSize = live.Count(p => !p.Sqft.HasValue)
            };

            // ---- product persons ---------------------------------------------------------------
            var persons = personIds.Select(id =>
            {
                var mine = products.Where(p => p.PersonId == id).ToList();
                var mineOpen = mine.Where(p => OpenStages.Contains(p.Stage)).ToList();
                var mineStuck = mineOpen.Where(p => p.DaysInStage > stuckAfter).ToList();
                var myActs = allActs.Where(x => x.A.CreatedBy == id && InPeriod(x.A.CreatedAt)).ToList();
                var progress = myActs.Where(x => x.A.Status != ProductOnboardStatus.DataCollect).ToList();
                var due = fuDue.Where(f => f.Owner == id).ToList();
                var done = due.Where(f => f.Done).ToList();
                var missed = due.Where(f => !f.Done && f.Date < nowMs).ToList();
                var backlog = fuBacklog.Count(f => f.Owner == id);
                var doneAtPeriod = fu.Where(f => f.Owner == id && f.Done && f.DoneAt.HasValue && InPeriod(f.DoneAt.Value)).ToList();
                var lastAct = new[]
                {
                    myActs.Count > 0 ? myActs.Max(x => x.A.CreatedAt) : (long?)null,
                    allActs.Where(x => x.A.CreatedBy == id).Select(x => (long?)x.A.CreatedAt).DefaultIfEmpty(null).Max(),
                    fu.Where(f => f.Owner == id && f.Done && f.DoneAt.HasValue).Select(f => f.DoneAt).DefaultIfEmpty(null).Max()
                }.Max();
                var daysSince = lastAct.HasValue ? Math.Round((nowMs - lastAct.Value) / DayMs, 0) : (double?)null;

                // "Not working properly" rules — thresholds are documented on the page.
                var flags = new List<string>();
                if (mineOpen.Count >= 3 && (daysSince == null || daysSince > 7)) flags.Add(daysSince == null ? "No activity recorded" : $"No activity for {daysSince} days");
                if (due.Count >= 3 && missed.Count * 100.0 / due.Count >= 30) flags.Add($"{missed.Count} of {due.Count} follow-ups missed");
                if (backlog >= 5) flags.Add($"{backlog} overdue follow-ups backlog");
                if (due.Count >= 3 && done.Count == 0) flags.Add("No follow-up completed");
                if (mineOpen.Count >= 3 && mineStuck.Count * 100.0 / mineOpen.Count >= 30) flags.Add($"{mineStuck.Count} of {mineOpen.Count} products stuck > {stuckAfter} days");
                if (mineOpen.Count >= 3 && progress.Count == 0) flags.Add("No product progress in the period");

                return new
                {
                    userId = id,
                    branchId = userRows.Where(u => u.UserId == id).Select(u => u.BranchId).FirstOrDefault(),
                    assignedTotal = mine.Count,
                    newAssigned = mine.Count(p => InPeriod(p.CreatedAt)),
                    openProducts = mineOpen.Count,
                    stuck = mineStuck.Count,
                    live = mine.Count(p => p.Stage == "Onboarded"),
                    actions = progress.Count,
                    productsTouched = progress.Select(x => x.P.Id).Distinct().Count(),
                    onboarded = evOnboarded.Where(x => x.P.PersonId == id).Select(x => x.P.Id).Distinct().Count(),
                    rejected = evRejected.Where(x => x.P.PersonId == id).Select(x => x.P.Id).Distinct().Count(),
                    soldOut = evSold.Where(x => x.P.PersonId == id).Select(x => x.P.Id).Distinct().Count(),
                    followUpsDue = due.Count,
                    followUpsDone = done.Count,
                    followUpsMissed = missed.Count,
                    followUpsOnTime = done.Count(f => f.DoneAt.HasValue && f.DoneAt <= f.Date),
                    followUpsBacklog = backlog,
                    calls = doneAtPeriod.Count(f => f.Type == FollowUpType.Call),
                    visits = doneAtPeriod.Count(f => f.Type == FollowUpType.Visit),
                    meetings = doneAtPeriod.Count(f => f.Type == FollowUpType.Meeting),
                    media = doneAtPeriod.Count(f => f.Type == FollowUpType.PictureAndVideo),
                    lastActivityAt = lastAct,
                    daysSinceActivity = daysSince,
                    flags,
                    health = flags.Count == 0 ? "Good" : flags.Count == 1 ? "Watch" : "Attention"
                };
            })
            .Where(p => p.assignedTotal > 0 || p.actions > 0 || p.followUpsDue > 0)
            .OrderByDescending(p => p.flags.Count).ThenByDescending(p => p.followUpsMissed)
            .ToList();

            // ---- data collectors ---------------------------------------------------------------
            var collectors = collectorIds.Select(id =>
            {
                var mine = products.Where(p => p.DcId == id).ToList();
                var mineCollected = mine.Where(p => InPeriod(p.CreatedAt)).ToList();
                var approved = mineCollected.Count(p => Reached(p, ProductOnboardStatus.ApproveForListing));
                var rejected = mineCollected.Count(p => Reached(p, ProductOnboardStatus.RejectListing));
                var decided = approved + rejected;
                var lastCollected = mine.Count > 0 ? mine.Max(p => (long?)p.CreatedAt) : null;
                var daysSince = lastCollected.HasValue ? Math.Round((nowMs - lastCollected.Value) / DayMs, 0) : (double?)null;
                var days = Math.Max(1, (to - from).TotalDays + 1);

                var flags = new List<string>();
                if (mineCollected.Count == 0) flags.Add(daysSince == null ? "Has never collected a product" : $"Nothing collected in this period (last {daysSince} days ago)");
                if (decided >= 5 && rejected * 100.0 / decided >= 40) flags.Add($"High rejection: {rejected} of {decided} decided");
                if (mineCollected.Count > 0 && mineCollected.Count(p => p.Stage == "DataCollected" && p.DaysInStage > stuckAfter) * 100.0 / mineCollected.Count >= 50 && mineCollected.Count >= 3)
                    flags.Add("Most products still waiting for approval");

                return new
                {
                    userId = id,
                    branchId = userRows.Where(u => u.UserId == id).Select(u => u.BranchId).FirstOrDefault(),
                    collected = mineCollected.Count,
                    perDay = Math.Round(mineCollected.Count / days, 2),
                    approved,
                    rejected,
                    pendingApproval = mineCollected.Count(p => p.Stage == "DataCollected"),
                    approvalRate = decided > 0 ? Math.Round(approved * 100.0 / decided, 1) : (double?)null,
                    onboarded = mineCollected.Count(p => Reached(p, ProductOnboardStatus.ApproveOnboard)),
                    soldOut = mineCollected.Count(p => Reached(p, ProductOnboardStatus.SoldOut)),
                    totalCollected = mine.Count,
                    liveNow = mine.Count(p => p.Stage == "Onboarded"),
                    avgDaysToApproval = Avg(mineCollected.Where(p => p.ApprovedAt.HasValue).Select(p => (p.ApprovedAt!.Value - p.CreatedAt) / DayMs)),
                    lastCollectedAt = lastCollected,
                    daysSinceCollected = daysSince,
                    flags,
                    health = flags.Count == 0 ? "Good" : flags.Count == 1 ? "Watch" : "Attention"
                };
            })
            .Where(c => c.totalCollected > 0)
            .OrderByDescending(c => c.flags.Count).ThenByDescending(c => c.collected)
            .ToList();

            // ---- follow-up MIS -----------------------------------------------------------------
            var followTypes = Enum.GetValues<FollowUpType>().Select(t => new
            {
                type = t.ToString(),
                due = fuDue.Count(f => f.Type == t),
                done = fuDue.Count(f => f.Type == t && f.Done),
                missed = fuDue.Count(f => f.Type == t && !f.Done && f.Date < nowMs)
            }).ToList();
            var missedList = fu.Where(f => !f.Done && f.Date < nowMs).OrderBy(f => f.Date).Take(300).Select(f =>
            {
                var p = byId[f.ProductId];
                return new { productId = p.Id, code = p.Code, title = p.Title, area = p.Area, purpose = p.Purpose.ToString(), personId = p.PersonId, dcId = p.DcId, type = f.Type.ToString(), dueAt = f.Date, daysOverdue = (int)Math.Floor((nowMs - f.Date) / DayMs) };
            }).ToList();

            // ---- sold out ----------------------------------------------------------------------
            var soldList = evSold.GroupBy(x => x.P.Id).Select(g => g.OrderBy(x => x.A.CreatedAt).Last()).OrderByDescending(x => x.A.CreatedAt).Take(300).Select(x => new
            {
                productId = x.P.Id,
                code = x.P.Code,
                title = x.P.Title,
                area = x.P.Area,
                purpose = x.P.Purpose.ToString(),
                price = x.P.Price,
                sqft = x.P.Sqft,
                personId = x.P.PersonId,
                dcId = x.P.DcId,
                soldAt = x.A.CreatedAt,
                daysOnMarket = x.P.OnboardedAt.HasValue ? (int?)Math.Max(0, (int)Math.Floor((x.A.CreatedAt - x.P.OnboardedAt.Value) / DayMs)) : null
            }).ToList();

            // ---- stuck / pipeline list ---------------------------------------------------------
            var pipeline = open.OrderByDescending(p => p.DaysInStage).Take(300).Select(p => new
            {
                productId = p.Id,
                code = p.Code,
                title = p.Title,
                area = p.Area,
                purpose = p.Purpose.ToString(),
                stage = p.Stage,
                daysInStage = (int)Math.Floor(p.DaysInStage),
                personId = p.PersonId,
                dcId = p.DcId,
                createdAt = p.CreatedAt,
                isStuck = p.DaysInStage > stuckAfter
            }).ToList();

            // ---- trend -------------------------------------------------------------------------
            var byMonth = (to - from).TotalDays > 92;
            string Key(long ms) => DateTimeOffset.FromUnixTimeMilliseconds(ms).ToLocalTime().DateTime.ToString(byMonth ? "yyyy-MM" : "yyyy-MM-dd", CultureInfo.InvariantCulture);
            var cMap = collected.GroupBy(p => Key(p.CreatedAt)).ToDictionary(g => g.Key, g => g.Count());
            var oMap = evOnboarded.GroupBy(x => x.A.CreatedAt).Select(g => (Key(g.Key), g.Select(x => x.P.Id).Distinct().Count())).GroupBy(x => x.Item1).ToDictionary(g => g.Key, g => g.Sum(x => x.Item2));
            var sMap = evSold.GroupBy(x => Key(x.A.CreatedAt)).ToDictionary(g => g.Key, g => g.Select(x => x.P.Id).Distinct().Count());
            var trend = new List<object>();
            for (var d = byMonth ? new DateTime(from.Year, from.Month, 1) : from; d <= to; d = byMonth ? d.AddMonths(1) : d.AddDays(1))
            {
                var key = d.ToString(byMonth ? "yyyy-MM" : "yyyy-MM-dd", CultureInfo.InvariantCulture);
                trend.Add(new { date = key, collected = cMap.GetValueOrDefault(key), onboarded = oMap.GetValueOrDefault(key), soldOut = sMap.GetValueOrDefault(key) });
            }

            return Ok(new
            {
                success = true,
                data = new
                {
                    period = new { from = from.ToString("yyyy-MM-dd"), to = to.ToString("yyyy-MM-dd"), bucket = byMonth ? "month" : "day", stuckDays = stuckAfter },
                    kpi,
                    stages = stageCounts,
                    funnel,
                    inventory,
                    persons,
                    collectors,
                    followTypes,
                    missedFollowUps = missedList,
                    sold = soldList,
                    pipeline,
                    trend
                }
            });
        }

        private async Task<(int? BranchId, int? PersonId, int? DcId, IActionResult? Error)> ResolveScopeAsync(int? requestedBranch, int? requestedPerson, int? requestedDc)
        {
            var callerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var userRoleId = User.FindFirstValue("user_role_id");
            if (string.IsNullOrEmpty(callerId) || string.IsNullOrEmpty(userRoleId))
                return (null, null, null, Unauthorized(new { success = false, message = "User identity not found" }));

            var userRole = await _userRoleRepository.GetUserRolesByIdAsync(userRoleId);
            var role = userRole?.Role;
            if (userRole == null || role == null)
                return (null, null, null, Ok(new { success = false, message = "User role not found" }));
            var me = int.Parse(callerId);

            // Who sees what is the data scope of "product_report" in the Role Permission screen (no read = not allowed).
            switch (await this.DataScopeAsync(AccessKeys.ProductReport))
            {
                case EDataScope.All:
                    return (requestedBranch, requestedPerson, requestedDc, null);
                case EDataScope.Branch:
                    return (userRole.BranchId ?? requestedBranch, requestedPerson, requestedDc, null);
                case EDataScope.Own:
                    // Data collectors own the products they collected; everyone else the products they are the product person of.
                    return await this.InPoolAsync(AccessKeys.PoolDataCollector)
                        ? (userRole.BranchId, requestedPerson, me, null)
                        : (userRole.BranchId, me, requestedDc, null);
                default:
                    return (null, null, null, StatusCode(403, new { success = false, message = "Not allowed" }));
            }
        }

        private class ActRow
        {
            public int Id { get; set; }
            public int ProductId { get; set; }
            public ProductOnboardStatus Status { get; set; }
            public long CreatedAt { get; set; }
            public int CreatedBy { get; set; }
        }

        private class FuRow
        {
            public int ProductId { get; set; }
            public FollowUpType Type { get; set; }
            public long Date { get; set; }
            public bool Done { get; set; }
            public long? DoneAt { get; set; }
            public int? Owner { get; set; }
        }

        private class ProductRow
        {
            public int Id { get; set; }
            public string? Code { get; set; }
            public string? Title { get; set; }
            public long CreatedAt { get; set; }
            public int DcId { get; set; }
            public int? PersonId { get; set; }
            public int BranchId { get; set; }
            public PurposeType Purpose { get; set; }
            public string? TypeName { get; set; }
            public bool IsLand { get; set; }
            public string? City { get; set; }
            public string? Area { get; set; }
            public string? Size { get; set; }
            public int? SizeUnit { get; set; }
            public string? LandSize { get; set; }
            public int LandUnit { get; set; }
            public string? Asking { get; set; }
            public List<ActRow> Acts { get; set; } = new();
            public string Stage { get; set; } = "DataCollected";
            public long StageSince { get; set; }
            public double DaysInStage { get; set; }
            public double? Price { get; set; }
            public double? Sqft { get; set; }
            public double? LandSqft { get; set; }
            public long? OnboardedAt { get; set; }
            public long? ApprovedAt { get; set; }
            public long? SoldAt { get; set; }
        }
    }
}
