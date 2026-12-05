using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Submission;
using ProBix.Service;
using ProBix.Service.Access;
using ProBix.Service.Submission;
using System.Globalization;
using System.Security.Claims;

namespace ProBix.Controllers
{
    /// <summary>
    /// Owner acquisition report: owners who want to list a property (website seller form and "Owners" Facebook ad campaigns)
    /// followed from first contact to a property added. Per source, per ad (with spend and cost per property), per call-center
    /// person and per product person, plus the people who are overdue or stuck at onboarding.
    /// Needs read access to "owner_report". Without "see all" (Write on owner_report, or on the owner follow-up view-all key)
    /// a person only sees the owners given to them.
    /// </summary>
    [Route("api/owner-report")]
    [ApiController]
    [Authorize]
    public class OwnerReportController : ControllerBase
    {
        public const string Key = "owner_report";
        private const int MaxRangeDays = 366;
        private const double Day = 86_400_000.0;
        private const double Minute = 60_000.0;
        private static readonly ESubmissionStatus[] Open = { ESubmissionStatus.New, ESubmissionStatus.Contacted, ESubmissionStatus.InformationCollection };

        private readonly AppDbContext _db;
        private readonly IMenuPermissionChecker _permissions;

        public OwnerReportController(AppDbContext db, IMenuPermissionChecker permissions)
        {
            _db = db;
            _permissions = permissions;
        }

        private static long ToMs(DateTime local) => new DateTimeOffset(local).ToUnixTimeMilliseconds();

        [HttpGet]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Get([FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate, [FromQuery] int? assignedTo,
            [FromQuery] int? productPersonId, [FromQuery] string? source, [FromQuery] int? campaignId)
        {
            if (!await _permissions.HasAsync(User, Key, EPermissionType.Read))
                return StatusCode(403, new { success = false, message = "You don't have permission to view the owner report." });

            var today = DateTime.Today;
            var from = (fromDate ?? new DateTime(today.Year, today.Month, 1)).Date;
            var to = (toDate ?? today).Date;
            if (from > to) return BadRequest(new { success = false, message = "Start date cannot be after end date." });
            if (to > today) return BadRequest(new { success = false, message = "End date cannot be in the future." });
            if ((to - from).TotalDays > MaxRangeDays) return BadRequest(new { success = false, message = $"Date range cannot be longer than {MaxRangeDays} days." });

            var fromMs = ToMs(from);
            var toMs = ToMs(to.AddDays(1));
            var nowMs = ToMs(DateTime.Now);

            var me = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
            var seesAll = await _permissions.HasAsync(User, Key, EPermissionType.Write)
                          || await _permissions.HasAsync(User, SubmissionKeys.ViewAll, EPermissionType.Write)
                          || await _db.Users.AsNoTracking().AnyAsync(u => u.Id == me && u.IsSuper == true);

            var q = _db.PropertySubmissions.AsNoTracking().Where(s => s.CreatedAt >= fromMs && s.CreatedAt < toMs);
            if (!seesAll) q = q.Where(s => s.AssignedTo == me || s.OnboardingAssigneeId == me);
            if (assignedTo.HasValue) q = q.Where(s => s.AssignedTo == assignedTo.Value);
            if (productPersonId.HasValue) q = q.Where(s => s.OnboardingAssigneeId == productPersonId.Value);
            if (campaignId.HasValue) q = q.Where(s => s.AdCampaignId == campaignId.Value);
            if (Enum.TryParse<ESubmissionSource>(source, true, out var src)) q = q.Where(s => s.Source == src);

            var rows = await q.Select(s => new Row
            {
                Id = s.Id, Code = s.Code, Name = s.Name, Phone = s.Phone, Source = s.Source, CampaignId = s.AdCampaignId,
                Status = s.Status, CreatedAt = s.CreatedAt, AssignedTo = s.AssignedTo, FirstContactAt = s.FirstContactAt,
                NextActionAt = s.NextActionAt, OverdueNotified = s.OverdueNotified, IsDuplicate = s.IsPossibleDuplicate,
                OnboardingTo = s.OnboardingAssigneeId, OnboardingAt = s.OnboardingAssignedAt, ProductId = s.ConvertedProductId
            }).ToListAsync();

            // When each converted owner became a property (the history keeps the moment).
            var convertedIds = rows.Where(r => r.ProductId != null).Select(r => r.Id).ToList();
            var convertedAt = (await _db.PropertySubmissionHistory.AsNoTracking()
                    .Where(h => convertedIds.Contains(h.SubmissionId) && h.Type == ESubmissionHistoryType.Converted)
                    .Select(h => new { h.SubmissionId, h.CreatedAt }).ToListAsync())
                .GroupBy(h => h.SubmissionId).ToDictionary(g => g.Key, g => g.Min(h => h.CreatedAt));
            foreach (var r in rows) if (convertedAt.TryGetValue(r.Id, out var at)) r.ConvertedAt = at;

            var userIds = rows.SelectMany(r => new[] { r.AssignedTo, r.OnboardingTo }).Where(u => u.HasValue).Select(u => u!.Value).Distinct().ToList();
            var names = await _db.Users.AsNoTracking().Where(u => userIds.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.Name);
            string Name(int? uid) => uid.HasValue ? names.GetValueOrDefault(uid.Value, $"User {uid}") : "Unassigned";

            bool IsOpen(Row r) => Open.Contains(r.Status);
            bool IsOverdue(Row r) => IsOpen(r) && r.NextActionAt != null && r.NextActionAt < nowMs;
            bool Sent(Row r) => r.OnboardingTo != null;
            bool Added(Row r) => r.ProductId != null;
            bool Rejected(Row r) => r.Status == ESubmissionStatus.Rejected || r.Status == ESubmissionStatus.Duplicate;
            double? Avg(IEnumerable<double> v) { var l = v.ToList(); return l.Count > 0 ? Math.Round(l.Average(), 1) : null; }
            double? FirstCallMin(IEnumerable<Row> rs) => Avg(rs.Where(r => r.FirstContactAt != null).Select(r => Math.Max(0, (r.FirstContactAt!.Value - r.CreatedAt) / Minute)));

            var total = rows.Count;
            var kpi = new
            {
                received = total,
                fromWebsite = rows.Count(r => r.Source != ESubmissionSource.MetaAd),
                fromAds = rows.Count(r => r.Source == ESubmissionSource.MetaAd),
                called = rows.Count(r => r.FirstContactAt != null),
                avgFirstCallMinutes = FirstCallMin(rows),
                waiting = rows.Count(IsOpen),
                overdue = rows.Count(IsOverdue),
                missed = rows.Count(r => r.OverdueNotified),
                sentToOnboarding = rows.Count(Sent),
                propertiesAdded = rows.Count(Added),
                rejected = rows.Count(Rejected),
                possibleDuplicates = rows.Count(r => r.IsDuplicate),
                conversionRate = total > 0 ? Math.Round(rows.Count(Added) * 100.0 / total, 1) : (double?)null,
                avgHoursToOnboarding = Avg(rows.Where(r => r.OnboardingAt != null).Select(r => Math.Max(0, (r.OnboardingAt!.Value - r.CreatedAt) / 3_600_000.0))),
                avgDaysToProperty = Avg(rows.Where(r => r.ConvertedAt != null).Select(r => Math.Max(0, (r.ConvertedAt!.Value - r.CreatedAt) / Day)))
            };

            var funnel = new[]
            {
                new { stage = "Received", reached = total },
                new { stage = "Called", reached = rows.Count(r => r.FirstContactAt != null) },
                new { stage = "Sent to onboarding", reached = rows.Count(Sent) },
                new { stage = "Property added", reached = rows.Count(Added) }
            };

            SliceDto Slice(IEnumerable<Row> rs)
            {
                var l = rs.ToList();
                return new SliceDto(l.Count, l.Count(r => r.FirstContactAt != null), l.Count(IsOpen), l.Count(IsOverdue), l.Count(Sent), l.Count(Added), l.Count(Rejected), FirstCallMin(l));
            }

            var bySource = new[]
            {
                new { name = "Website", data = Slice(rows.Where(r => r.Source != ESubmissionSource.MetaAd)) },
                new { name = "Facebook ads", data = Slice(rows.Where(r => r.Source == ESubmissionSource.MetaAd)) }
            };

            // ---- per ad, with spend and cost per property (Meta reports spend in the ad account's currency) ----------
            var fromYmd = from.Year * 10000 + from.Month * 100 + from.Day;
            var toYmd = to.Year * 10000 + to.Month * 100 + to.Day;
            var campaignIds = rows.Where(r => r.CampaignId != null).Select(r => r.CampaignId!.Value).Distinct().ToList();
            var campaigns = await _db.AdCampaigns.AsNoTracking().Where(c => campaignIds.Contains(c.Id)).Select(c => new { c.Id, c.Name, c.Currency }).ToDictionaryAsync(c => c.Id);
            var spend = (await _db.AdPerformanceDaily.AsNoTracking()
                    .Where(p => campaignIds.Contains(p.CampaignId) && p.Date >= fromYmd && p.Date <= toYmd)
                    .GroupBy(p => p.CampaignId).Select(g => new { g.Key, Spend = g.Sum(p => p.Spend) }).ToListAsync())
                .ToDictionary(x => x.Key, x => x.Spend);
            var byCampaign = rows.Where(r => r.CampaignId != null).GroupBy(r => r.CampaignId!.Value).Select(g =>
            {
                var l = g.ToList();
                var added = l.Count(Added);
                var sp = spend.GetValueOrDefault(g.Key);
                return new
                {
                    campaignId = g.Key,
                    name = campaigns.TryGetValue(g.Key, out var c) ? c.Name : $"Ad {g.Key}",
                    currency = campaigns.TryGetValue(g.Key, out var c2) ? c2.Currency : null,
                    received = l.Count,
                    called = l.Count(r => r.FirstContactAt != null),
                    sent = l.Count(Sent),
                    added,
                    rejected = l.Count(Rejected),
                    spend = Math.Round(sp, 2),
                    costPerOwner = l.Count > 0 && sp > 0 ? Math.Round(sp / l.Count, 2) : (decimal?)null,
                    costPerProperty = added > 0 && sp > 0 ? Math.Round(sp / added, 2) : (decimal?)null
                };
            }).OrderByDescending(c => c.received).ToList();

            var byCallCenter = rows.Where(r => r.AssignedTo != null).GroupBy(r => r.AssignedTo!.Value)
                .Select(g => new { userId = g.Key, name = Name(g.Key), data = Slice(g) })
                .OrderByDescending(x => x.data.received).ToList();

            var byProductPerson = rows.Where(Sent).GroupBy(r => r.OnboardingTo!.Value).Select(g =>
            {
                var l = g.ToList();
                return new
                {
                    userId = g.Key,
                    name = Name(g.Key),
                    sent = l.Count,
                    added = l.Count(Added),
                    waiting = l.Count(r => !Added(r) && r.Status != ESubmissionStatus.Rejected),
                    avgDaysToProperty = Avg(l.Where(r => r.ConvertedAt != null && r.OnboardingAt != null).Select(r => Math.Max(0, (r.ConvertedAt!.Value - r.OnboardingAt!.Value) / Day)))
                };
            }).OrderByDescending(x => x.sent).ToList();

            // ---- trend ---------------------------------------------------------------------------
            var byMonth = (to - from).TotalDays > 92;
            string K(DateTime d) => d.ToString(byMonth ? "yyyy-MM" : "yyyy-MM-dd", CultureInfo.InvariantCulture);
            string KMs(long ms) => K(DateTimeOffset.FromUnixTimeMilliseconds(ms).ToLocalTime().DateTime);
            var recvMap = rows.GroupBy(r => KMs(r.CreatedAt)).ToDictionary(g => g.Key, g => g.Count());
            var addMap = rows.Where(r => r.ConvertedAt != null).GroupBy(r => KMs(r.ConvertedAt!.Value)).ToDictionary(g => g.Key, g => g.Count());
            var trend = new List<object>();
            for (var d = byMonth ? new DateTime(from.Year, from.Month, 1) : from; d <= to; d = byMonth ? d.AddMonths(1) : d.AddDays(1))
            {
                var key = K(d);
                trend.Add(new { date = key, received = recvMap.GetValueOrDefault(key), added = addMap.GetValueOrDefault(key) });
            }

            // ---- people who need attention ------------------------------------------------------
            var overdueList = rows.Where(IsOverdue).OrderBy(r => r.NextActionAt).Take(50).Select(r => new
            {
                id = r.Id, code = r.Code, name = r.Name, phone = r.Phone, source = r.Source == ESubmissionSource.MetaAd ? "Facebook ad" : "Website",
                assignee = Name(r.AssignedTo), dueAt = r.NextActionAt, lateMinutes = (long)((nowMs - r.NextActionAt!.Value) / Minute), neverCalled = r.FirstContactAt == null
            }).ToList();
            var stuckList = rows.Where(r => Sent(r) && !Added(r) && r.Status != ESubmissionStatus.Rejected && r.OnboardingAt != null && nowMs - r.OnboardingAt > 7 * Day)
                .OrderBy(r => r.OnboardingAt).Take(30).Select(r => new
                {
                    id = r.Id, code = r.Code, name = r.Name, phone = r.Phone, productPerson = Name(r.OnboardingTo), sentAt = r.OnboardingAt, waitingDays = (int)((nowMs - r.OnboardingAt!.Value) / Day)
                }).ToList();

            return Ok(new
            {
                success = true,
                data = new
                {
                    period = new { from = from.ToString("yyyy-MM-dd"), to = to.ToString("yyyy-MM-dd"), bucket = byMonth ? "month" : "day" },
                    seesAll,
                    kpi, funnel, bySource, byCampaign, byCallCenter, byProductPerson, trend, overdue = overdueList, stuck = stuckList
                }
            });
        }

        private record SliceDto(int received, int called, int waiting, int overdue, int sent, int added, int rejected, double? avgFirstCallMinutes);

        private class Row
        {
            public int Id { get; set; }
            public string Code { get; set; } = "";
            public string Name { get; set; } = "";
            public string Phone { get; set; } = "";
            public ESubmissionSource Source { get; set; }
            public int? CampaignId { get; set; }
            public ESubmissionStatus Status { get; set; }
            public long CreatedAt { get; set; }
            public int? AssignedTo { get; set; }
            public long? FirstContactAt { get; set; }
            public long? NextActionAt { get; set; }
            public bool OverdueNotified { get; set; }
            public bool IsDuplicate { get; set; }
            public int? OnboardingTo { get; set; }
            public long? OnboardingAt { get; set; }
            public int? ProductId { get; set; }
            public long? ConvertedAt { get; set; }
        }
    }
}
