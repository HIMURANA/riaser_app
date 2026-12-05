using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Lead;
using ProBix.Entity.Product;
using ProBix.Entity.Submission;
using ProBix.Entity.Auth;
using ProBix.Repository;
using ProBix.Service;
using ProBix.Service.Access;
using System.Globalization;
using System.Security.Claims;

namespace ProBix.Controllers
{
    /// <summary>
    /// Lead life-cycle report: where leads come from (marketing / sales / source), how they move
    /// through Entry → Assign → KYC → Prospect → High Prospect → Token → Registration (or Hold / Junk),
    /// what sellers do with them (calls, meetings, visits...), follow-up discipline and requirements.
    /// Any period, filterable by branch and seller. Access is scoped by role.
    /// </summary>
    [Route("api/lead-report")]
    [ApiController]
    [Authorize]
    public class LeadReportController : ControllerBase
    {
        private const int MaxRangeDays = 366;

        private readonly AppDbContext _db;
        private readonly IUserRepository _userRoleRepository;

        public LeadReportController(AppDbContext db, IUserRepository userRoleRepository)
        {
            _db = db;
            _userRoleRepository = userRoleRepository;
        }

        private static long ToMs(DateTime local) => new DateTimeOffset(local).ToUnixTimeMilliseconds();
        private static bool IsAssign(LeadActivityStatus s) => s == LeadActivityStatus.Assign || s == LeadActivityStatus.Transfer;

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
            var createdByOnly = scope.CreatedByOnly;

            // ---- business lines (purpose_sell / rent / land of the selected role) -----------------
            var lines = await this.BusinessLinesAsync(_db);
            var allLines = lines.All;
            var lineList = lines.List;

            // ---- reference data ----------------------------------------------------------------
            // Teams come from user pools (Role Permission > Access Rules), not from department ids.
            var marketingRoles = RowAccess.RolesWith(_db, AccessKeys.PoolMarketing);
            var advisorRoles = RowAccess.RolesWith(_db, AccessKeys.PoolSalesAdvisor);
            var salesRoles = RowAccess.RolesWith(_db, AccessKeys.SalesReport);
            var userRows = await (from ur in _db.UserRoles.AsNoTracking()
                                  select new { ur.UserId, ur.BranchId, Marketing = marketingRoles.Contains(ur.RoleId), Advisor = advisorRoles.Contains(ur.RoleId), Sales = advisorRoles.Contains(ur.RoleId) || salesRoles.Contains(ur.RoleId), Active = ur.User!.IsActive != false, Super = ur.User.IsSuper == true }).ToListAsync();
            var userBranch = userRows.GroupBy(u => u.UserId).ToDictionary(g => g.Key, g => g.First().BranchId);
            // Which team a user belongs to decides whether their leads count as "marketing" or "sales".
            string GroupOf(int uid)
            {
                var rows = userRows.Where(u => u.UserId == uid).ToList();
                if (rows.Any(r => r.Marketing)) return "Marketing";
                if (rows.Any(r => r.Sales)) return "Sales";
                return "Other";
            }
            var groupCache = new Dictionary<int, string>();
            string Group(int uid) => groupCache.TryGetValue(uid, out var g) ? g : groupCache[uid] = GroupOf(uid);

            var sourceNames = await _db.LeadSources.AsNoTracking().ToDictionaryAsync(s => s.Id, s => s.Name);
            var adNames = await _db.AdCampaigns.AsNoTracking().ToDictionaryAsync(c => c.Id, c => c.Name);

            // ---- cohort: leads entered in the period -------------------------------------------
            var cohortRaw = await _db.Leads.AsNoTracking()
                .Where(l => allLines || lineList.Contains(l.ClientRequirment!.Purpose))
                .Where(l => l.CreatedAt >= fromMs && l.CreatedAt < toMs)
                .Select(l => new CohortLead
                {
                    Id = l.Id,
                    CreatedAt = l.CreatedAt,
                    CreatedBy = l.CreatedBy,
                    SourceId = l.SourceId,
                    AdCampaignId = l.AdCampaignId,
                    ClientType = l.ClientType,
                    ClientName = l.ClientInformation!.FullName,
                    Purpose = l.ClientRequirment!.Purpose,
                    PropertyType = l.ClientRequirment.PropertyType != null ? l.ClientRequirment.PropertyType.Name : null,
                    Area = l.ClientRequirment.Area != null ? l.ClientRequirment.Area.Name : null
                }).ToListAsync();

            var cohortActs = (await _db.LeadActivities.AsNoTracking()
                .Where(a => allLines || lineList.Contains(a.Lead!.ClientRequirment!.Purpose))
                    .Where(a => a.Lead!.CreatedAt >= fromMs && a.Lead.CreatedAt < toMs)
                    .Select(a => new ActRow { LeadId = a.LeadId, Status = a.Status, AssignTo = a.AssignTo, CreatedAt = a.CreatedAt, Id = a.Id, TokenAmount = a.TokenAmount }).ToListAsync())
                .GroupBy(a => a.LeadId).ToDictionary(g => g.Key, g => g.OrderBy(a => a.CreatedAt).ThenBy(a => a.Id).ToList());

            foreach (var l in cohortRaw)
            {
                var acts = cohortActs.GetValueOrDefault(l.Id) ?? new List<ActRow>();
                l.Acts = acts;
                l.LatestStatus = acts.Count > 0 ? acts[^1].Status : LeadActivityStatus.LeadEntry;
                l.Assignee = acts.LastOrDefault(a => IsAssign(a.Status) && a.AssignTo != null)?.AssignTo;
                l.Branch = (l.Assignee.HasValue && userBranch.TryGetValue(l.Assignee.Value, out var ab) ? ab : null)
                           ?? (userBranch.TryGetValue(l.CreatedBy, out var cb) ? cb : null);
                l.Group = Group(l.CreatedBy);
            }

            var cohort = cohortRaw
                .Where(l => !branchId.HasValue || l.Branch == branchId)
                .Where(l => !userId.HasValue || l.Assignee == userId || l.CreatedBy == userId)
                .Where(l => !createdByOnly.HasValue || l.CreatedBy == createdByOnly)
                .ToList();

            bool Reached(CohortLead l, LeadActivityStatus s) => l.Acts.Any(a => a.Status == s);
            bool ReachedAssign(CohortLead l) => l.Acts.Any(a => IsAssign(a.Status));

            // ---- follow-ups (scheduled or completed in the period) -----------------------------
            var fuRaw = await _db.LeadFollowUp.AsNoTracking()
                .Where(f => allLines || lineList.Contains(f.Lead!.ClientRequirment!.Purpose))
                .Where(f => (f.FollowUpDate >= fromMs && f.FollowUpDate < toMs) || (f.CompletedDate != null && f.CompletedDate >= fromMs && f.CompletedDate < toMs))
                .Where(f => f.CompletedNote != "Lead reassigned" && f.CompletedNote != "Lead transferred")
                .Select(f => new FuRow { LeadId = f.LeadId, Type = f.FollowUpType, IsCompleted = f.IsCompleted, CompletedDate = f.CompletedDate, FollowUpDate = f.FollowUpDate, UpdatedBy = f.UpdatedBy, PropertyIds = f.PropertyIds }).ToListAsync();

            var assigneeByLead = (await _db.LeadActivities.AsNoTracking()
                .Where(a => allLines || lineList.Contains(a.Lead!.ClientRequirment!.Purpose))
                    .Where(a => a.AssignTo != null && (a.Status == LeadActivityStatus.Assign || a.Status == LeadActivityStatus.Transfer)
                                && _db.LeadFollowUp.Any(f => f.LeadId == a.LeadId
                                    && ((f.FollowUpDate >= fromMs && f.FollowUpDate < toMs) || (f.CompletedDate != null && f.CompletedDate >= fromMs && f.CompletedDate < toMs))))
                    .Select(a => new { a.LeadId, AssignTo = a.AssignTo!.Value, a.CreatedAt, a.Id }).ToListAsync())
                .GroupBy(a => a.LeadId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id).First().AssignTo);

            foreach (var f in fuRaw)
            {
                assigneeByLead.TryGetValue(f.LeadId, out var asg);
                f.Owner = f.IsCompleted && f.UpdatedBy.HasValue ? f.UpdatedBy.Value : asg;
            }
            var fuScoped = fuRaw.Where(f => f.Owner != 0)
                .Where(f => !branchId.HasValue || (userBranch.TryGetValue(f.Owner, out var b) && b == branchId))
                .Where(f => !userId.HasValue || f.Owner == userId)
                .ToList();
            var fuScheduled = fuScoped.Where(f => f.FollowUpDate >= fromMs && f.FollowUpDate < toMs).ToList();
            var fuDone = fuScoped.Where(f => f.IsCompleted && f.CompletedDate >= fromMs && f.CompletedDate < toMs).ToList();

            // ---- seller activity (all lead activities in the period) ---------------------------
            var periodActs = await _db.LeadActivities.AsNoTracking()
                .Where(a => allLines || lineList.Contains(a.Lead!.ClientRequirment!.Purpose))
                .Where(a => a.CreatedAt >= fromMs && a.CreatedAt < toMs)
                .Select(a => new { a.LeadId, a.Status, a.AssignTo, a.CreatedBy, a.TokenAmount }).ToListAsync();

            var advisorIds = userRows.Where(u => u.Advisor && u.Active && !u.Super).Select(u => u.UserId).Distinct();
            var sellerIds = advisorIds
                .Union(periodActs.Where(a => a.AssignTo != null).Select(a => a.AssignTo!.Value))
                .Union(fuScoped.Select(f => f.Owner))
                .Where(id => !branchId.HasValue || (userBranch.TryGetValue(id, out var b) && b == branchId))
                .Where(id => !userId.HasValue || id == userId)
                .Distinct().ToList();

            var sla = (await _db.LeadFollowUpSla.AsNoTracking()
                .Where(s => allLines || lineList.Contains(s.Lead!.ClientRequirment!.Purpose))
                    .Where(s => s.AssignedAt >= fromMs && s.AssignedAt < toMs && s.Status != ELeadFollowUpSlaStatus.Superseded)
                    .Select(s => new { s.AssignedTo, s.Status, s.ResponseMinutes }).ToListAsync())
                .Where(s => sellerIds.Contains(s.AssignedTo))
                .GroupBy(s => s.AssignedTo)
                .ToDictionary(g => g.Key, g => new
                {
                    OnTime = g.Count(s => s.Status == ELeadFollowUpSlaStatus.FollowedUp),
                    Missed = g.Count(s => s.Status == ELeadFollowUpSlaStatus.Missed || s.Status == ELeadFollowUpSlaStatus.MissedHistorical),
                    Avg = g.Where(s => s.ResponseMinutes != null).Select(s => (double)s.ResponseMinutes!.Value).DefaultIfEmpty(-1).Average()
                });

            var sellers = sellerIds.Select(id =>
            {
                var assignedLeads = periodActs.Where(a => a.AssignTo == id && IsAssign(a.Status)).Select(a => a.LeadId).Distinct().Count();
                var mine = periodActs.Where(a => a.CreatedBy == id).ToList();
                int Stage(LeadActivityStatus st) => mine.Where(a => a.Status == st).Select(a => a.LeadId).Distinct().Count();
                var done = fuDone.Where(f => f.Owner == id).ToList();
                int Type(FollowUpType t) => done.Count(f => f.Type == t);
                sla.TryGetValue(id, out var s);

                return new
                {
                    userId = id,
                    branchId = userBranch.TryGetValue(id, out var bb) ? bb : null,
                    leadsAssigned = assignedLeads,
                    kyc = Stage(LeadActivityStatus.KYC),
                    prospect = Stage(LeadActivityStatus.Prospect),
                    highProspect = Stage(LeadActivityStatus.HighProspect),
                    token = Stage(LeadActivityStatus.Token),
                    registration = Stage(LeadActivityStatus.Registration),
                    hold = Stage(LeadActivityStatus.Hold),
                    junk = Stage(LeadActivityStatus.Junk),
                    tokenAmount = mine.Where(a => a.Status == LeadActivityStatus.Token).Sum(a => a.TokenAmount ?? 0),
                    calls = Type(FollowUpType.Call),
                    meetings = Type(FollowUpType.Meeting),
                    visits = Type(FollowUpType.Visit),
                    media = Type(FollowUpType.PictureAndVideo),
                    otherActions = done.Count(f => f.Type == FollowUpType.Token || f.Type == FollowUpType.Registration || f.Type == FollowUpType.Other),
                    propertiesShown = done.Sum(f => f.PropertyIds?.Length ?? 0),
                    followUpsScheduled = fuScheduled.Count(f => f.Owner == id),
                    followUpsOverdue = fuScheduled.Count(f => f.Owner == id && !f.IsCompleted && f.FollowUpDate < nowMs),
                    slaOnTime = s?.OnTime ?? 0,
                    slaMissed = s?.Missed ?? 0,
                    avgResponseMinutes = s != null && s.Avg >= 0 ? Math.Round(s.Avg, 0) : (double?)null
                };
            })
            .Where(s => s.leadsAssigned > 0 || s.calls + s.meetings + s.visits + s.media + s.otherActions > 0 || s.kyc + s.prospect + s.highProspect + s.token + s.registration + s.hold + s.junk > 0 || s.followUpsScheduled > 0)
            .OrderByDescending(s => s.registration).ThenByDescending(s => s.leadsAssigned)
            .ToList();

            // ---- KPI ---------------------------------------------------------------------------
            var assignedCount = cohort.Count(ReachedAssign);
            var timeToAssign = cohort.Select(l =>
            {
                var first = l.Acts.FirstOrDefault(a => IsAssign(a.Status));
                return first == null ? (double?)null : Math.Max(0, (first.CreatedAt - l.CreatedAt) / 3_600_000.0);
            }).Where(h => h.HasValue).Select(h => h!.Value).ToList();
            var timeToReg = cohort.Select(l =>
            {
                var reg = l.Acts.FirstOrDefault(a => a.Status == LeadActivityStatus.Registration);
                return reg == null ? (double?)null : Math.Max(0, (reg.CreatedAt - l.CreatedAt) / 86_400_000.0);
            }).Where(h => h.HasValue).Select(h => h!.Value).ToList();
            var regCount = cohort.Count(l => Reached(l, LeadActivityStatus.Registration));

            var followTypes = Enum.GetValues<FollowUpType>().Select(t => new
            {
                type = t.ToString(),
                scheduled = fuScheduled.Count(f => f.Type == t),
                completed = fuDone.Count(f => f.Type == t)
            }).ToList();

            var kpi = new
            {
                newLeads = cohort.Count,
                marketingLeads = cohort.Count(l => l.Group == "Marketing"),
                salesLeads = cohort.Count(l => l.Group == "Sales"),
                otherLeads = cohort.Count(l => l.Group == "Other"),
                assigned = assignedCount,
                unassigned = cohort.Count - assignedCount,
                junk = cohort.Count(l => l.LatestStatus == LeadActivityStatus.Junk),
                hold = cohort.Count(l => l.LatestStatus == LeadActivityStatus.Hold),
                registrations = regCount,
                tokenAmount = cohort.Sum(l => l.Acts.Where(a => a.Status == LeadActivityStatus.Token).Sum(a => a.TokenAmount ?? 0)),
                conversionRate = cohort.Count > 0 ? Math.Round((double)regCount / cohort.Count * 100, 1) : (double?)null,
                junkRate = cohort.Count > 0 ? Math.Round((double)cohort.Count(l => l.LatestStatus == LeadActivityStatus.Junk) / cohort.Count * 100, 1) : (double?)null,
                avgHoursToAssign = timeToAssign.Count > 0 ? Math.Round(timeToAssign.Average(), 1) : (double?)null,
                avgDaysToRegistration = timeToReg.Count > 0 ? Math.Round(timeToReg.Average(), 1) : (double?)null,
                followUpsScheduled = fuScheduled.Count,
                followUpsCompleted = fuDone.Count,
                followUpsOverdue = fuScheduled.Count(f => !f.IsCompleted && f.FollowUpDate < nowMs),
                followUpsUpcoming = fuScheduled.Count(f => !f.IsCompleted && f.FollowUpDate >= nowMs),
                propertiesShown = fuDone.Sum(f => f.PropertyIds?.Length ?? 0),
                slaOnTime = sellers.Sum(s => s.slaOnTime),
                slaMissed = sellers.Sum(s => s.slaMissed)
            };

            // ---- funnel (leads of the cohort that ever reached each stage) ---------------------
            var funnel = new[]
            {
                new { stage = "Lead entry", reached = cohort.Count },
                new { stage = "Assigned", reached = assignedCount },
                new { stage = "KYC", reached = cohort.Count(l => Reached(l, LeadActivityStatus.KYC)) },
                new { stage = "Prospect", reached = cohort.Count(l => Reached(l, LeadActivityStatus.Prospect)) },
                new { stage = "High prospect", reached = cohort.Count(l => Reached(l, LeadActivityStatus.HighProspect)) },
                new { stage = "Token", reached = cohort.Count(l => Reached(l, LeadActivityStatus.Token)) },
                new { stage = "Registration", reached = regCount }
            };

            // ---- origin: who brought the leads in ----------------------------------------------
            var origins = cohort.GroupBy(l => l.CreatedBy).Select(g => new
            {
                userId = g.Key,
                group = Group(g.Key),
                branchId = userBranch.TryGetValue(g.Key, out var b) ? b : null,
                leads = g.Count(),
                assigned = g.Count(ReachedAssign),
                junk = g.Count(l => l.LatestStatus == LeadActivityStatus.Junk),
                registration = g.Count(l => Reached(l, LeadActivityStatus.Registration))
            }).OrderByDescending(o => o.leads).ToList();

            // ---- by source ---------------------------------------------------------------------
            var sources = cohort.GroupBy(l => l.SourceId).Select(g => new
            {
                sourceId = g.Key,
                name = sourceNames.GetValueOrDefault(g.Key, $"Source {g.Key}"),
                leads = g.Count(),
                marketing = g.Count(l => l.Group == "Marketing"),
                sales = g.Count(l => l.Group == "Sales"),
                other = g.Count(l => l.Group == "Other"),
                assigned = g.Count(ReachedAssign),
                kyc = g.Count(l => Reached(l, LeadActivityStatus.KYC)),
                prospect = g.Count(l => Reached(l, LeadActivityStatus.Prospect) || Reached(l, LeadActivityStatus.HighProspect)),
                token = g.Count(l => Reached(l, LeadActivityStatus.Token)),
                registration = g.Count(l => Reached(l, LeadActivityStatus.Registration)),
                junk = g.Count(l => l.LatestStatus == LeadActivityStatus.Junk)
            }).OrderByDescending(s => s.leads).ToList();

            // ---- requirements ------------------------------------------------------------------
            var requirements = new
            {
                byPurpose = cohort.GroupBy(l => l.Purpose.ToString()).Select(g => new { name = g.Key, count = g.Count() }).OrderByDescending(x => x.count).ToList(),
                byPropertyType = cohort.GroupBy(l => l.PropertyType ?? "Unknown").Select(g => new { name = g.Key, count = g.Count() }).OrderByDescending(x => x.count).Take(8).ToList(),
                topAreas = cohort.GroupBy(l => l.Area ?? "Unknown").Select(g => new { name = g.Key, count = g.Count() }).OrderByDescending(x => x.count).Take(10).ToList(),
                byClientType = cohort.GroupBy(l => l.ClientType?.ToString() ?? "Not set").Select(g => new { name = g.Key, count = g.Count() }).OrderByDescending(x => x.count).ToList()
            };

            // ---- trend -------------------------------------------------------------------------
            var byMonth = (to - from).TotalDays > 92;
            string Key(long ms) => DateTimeOffset.FromUnixTimeMilliseconds(ms).ToLocalTime().DateTime.ToString(byMonth ? "yyyy-MM" : "yyyy-MM-dd", CultureInfo.InvariantCulture);
            var trendMap = cohort.GroupBy(l => Key(l.CreatedAt)).ToDictionary(g => g.Key, g => g.ToList());
            var trend = new List<object>();
            for (var d = byMonth ? new DateTime(from.Year, from.Month, 1) : from; d <= to; d = byMonth ? d.AddMonths(1) : d.AddDays(1))
            {
                var key = d.ToString(byMonth ? "yyyy-MM" : "yyyy-MM-dd", CultureInfo.InvariantCulture);
                trendMap.TryGetValue(key, out var ls);
                ls ??= new();
                trend.Add(new { date = key, marketing = ls.Count(l => l.Group == "Marketing"), sales = ls.Count(l => l.Group == "Sales"), other = ls.Count(l => l.Group == "Other") });
            }

            // ---- Facebook lead-form queries: the step before a lead -----------------------------
            // A query is someone who filled an ad form. The call center follows it up; the promising ones become leads
            // (counted above like any lead, with the ad they came from). Scoped like the rest of the report.
            // A query belongs to a branch when the call-center person who has it, or the sales person it was handed to, works there
            // (in any of their roles - the call center often sits in another branch than the sales team the leads go to).
            bool InBranch(int? uid) => uid.HasValue && userRows.Any(u => u.UserId == uid.Value && u.BranchId == branchId);
            var queryRows = await _db.AdQueries.AsNoTracking()
                .Where(q => q.ReceivedAt >= fromMs && q.ReceivedAt < toMs && q.Status != AdQueryStatus.Moved)
                .Select(q => new { q.Id, q.AssigneeId, q.Status, q.Stage, q.DueAt, q.FirstContactAt, q.ReceivedAt, q.AdCampaignId, q.OverdueNotified, q.SalesPersonId })
                .ToListAsync();
            queryRows = queryRows
                .Where(q => !userId.HasValue || q.AssigneeId == userId)
                .Where(q => !createdByOnly.HasValue || q.AssigneeId == createdByOnly)
                .Where(q => !branchId.HasValue || InBranch(q.AssigneeId) || InBranch(q.SalesPersonId))
                .ToList();
            var firstCalls = queryRows.Where(q => q.FirstContactAt != null).Select(q => (q.FirstContactAt!.Value - q.ReceivedAt) / 60000.0).ToList();
            var queryUserIds = queryRows.Where(q => q.AssigneeId.HasValue).Select(q => q.AssigneeId!.Value).Distinct().ToList();
            var queryNames = await _db.Users.AsNoTracking()
                .Where(u => queryUserIds.Contains(u.Id)).Select(u => new { u.Id, u.Name }).ToDictionaryAsync(u => u.Id, u => u.Name);
            var leadsFromAds = cohort.Where(l => l.AdCampaignId.HasValue).ToList();
            var queries = new
            {
                received = queryRows.Count,
                called = queryRows.Count(q => q.FirstContactAt != null),
                waiting = queryRows.Count(q => q.Status == AdQueryStatus.Open),
                overdue = queryRows.Count(q => q.Status == AdQueryStatus.Open && q.DueAt != null && q.DueAt < nowMs),
                missed = queryRows.Count(q => q.OverdueNotified),
                junk = queryRows.Count(q => q.Status == AdQueryStatus.Junk),
                madeLeads = queryRows.Count(q => q.Status == AdQueryStatus.Converted),
                prospect = queryRows.Count(q => q.Stage == AdQueryStage.Prospect || q.Stage == AdQueryStage.HighProspect),
                avgFirstCallMinutes = firstCalls.Count > 0 ? Math.Round(firstCalls.Average(), 0) : (double?)null,
                leadsFromAds = leadsFromAds.Count,
                registrationsFromAds = leadsFromAds.Count(l => Reached(l, LeadActivityStatus.Registration)),
                byCampaign = queryRows.Where(q => q.AdCampaignId.HasValue).GroupBy(q => q.AdCampaignId!.Value).Select(g => new
                {
                    campaignId = g.Key,
                    name = adNames.GetValueOrDefault(g.Key, $"Ad {g.Key}"),
                    queries = g.Count(),
                    called = g.Count(q => q.FirstContactAt != null),
                    junk = g.Count(q => q.Status == AdQueryStatus.Junk),
                    leads = g.Count(q => q.Status == AdQueryStatus.Converted),
                    registrations = leadsFromAds.Count(l => l.AdCampaignId == g.Key && Reached(l, LeadActivityStatus.Registration)),
                }).OrderByDescending(c => c.queries).Take(15).ToList(),
                byPerson = queryRows.Where(q => q.AssigneeId.HasValue).GroupBy(q => q.AssigneeId!.Value).Select(g =>
                {
                    var calls = g.Where(q => q.FirstContactAt != null).Select(q => (q.FirstContactAt!.Value - q.ReceivedAt) / 60000.0).ToList();
                    return new
                    {
                        userId = g.Key,
                        name = queryNames.GetValueOrDefault(g.Key, $"User {g.Key}"),
                        assigned = g.Count(),
                        called = g.Count(q => q.FirstContactAt != null),
                        overdue = g.Count(q => q.Status == AdQueryStatus.Open && q.DueAt != null && q.DueAt < nowMs),
                        junk = g.Count(q => q.Status == AdQueryStatus.Junk),
                        leads = g.Count(q => q.Status == AdQueryStatus.Converted),
                        avgFirstCallMinutes = calls.Count > 0 ? Math.Round(calls.Average(), 0) : (double?)null,
                    };
                }).OrderByDescending(p => p.assigned).ToList(),
            };

            // ---- owner submissions (website sellers + "Owners" ad campaigns): the call center's other queue ---------------------
            // Queries moved to Owner Follow-up are left out of "queries" above and counted here instead, so nothing is counted twice.
            var ownerRows = await _db.PropertySubmissions.AsNoTracking()
                .Where(s => s.CreatedAt >= fromMs && s.CreatedAt < toMs)
                .Select(s => new { s.Id, s.AssignedTo, s.Status, s.FirstContactAt, s.CreatedAt, s.NextActionAt, s.OverdueNotified, s.OnboardingAssigneeId, s.ConvertedProductId, s.Source, s.AdCampaignId })
                .ToListAsync();
            ownerRows = ownerRows
                .Where(s => !userId.HasValue || s.AssignedTo == userId)
                .Where(s => !createdByOnly.HasValue || s.AssignedTo == createdByOnly)
                .Where(s => !branchId.HasValue || InBranch(s.AssignedTo))
                .ToList();
            var ownerOpen = new[] { ESubmissionStatus.New, ESubmissionStatus.Contacted, ESubmissionStatus.InformationCollection };
            var ownerFirstCalls = ownerRows.Where(s => s.FirstContactAt != null).Select(s => (s.FirstContactAt!.Value - s.CreatedAt) / 60000.0).ToList();
            var owners = new
            {
                received = ownerRows.Count,
                fromWebsite = ownerRows.Count(s => s.Source != ESubmissionSource.MetaAd),
                fromAds = ownerRows.Count(s => s.Source == ESubmissionSource.MetaAd),
                called = ownerRows.Count(s => s.FirstContactAt != null),
                waiting = ownerRows.Count(s => ownerOpen.Contains(s.Status)),
                overdue = ownerRows.Count(s => ownerOpen.Contains(s.Status) && s.NextActionAt != null && s.NextActionAt < nowMs),
                missed = ownerRows.Count(s => s.OverdueNotified),
                sentToOnboarding = ownerRows.Count(s => s.OnboardingAssigneeId != null),
                propertiesAdded = ownerRows.Count(s => s.ConvertedProductId != null),
                rejected = ownerRows.Count(s => s.Status == ESubmissionStatus.Rejected || s.Status == ESubmissionStatus.Duplicate),
                avgFirstCallMinutes = ownerFirstCalls.Count > 0 ? Math.Round(ownerFirstCalls.Average(), 0) : (double?)null,
            };

            // ---- lead list (client phone deliberately not included) ----------------------------
            var leads = cohort.OrderByDescending(l => l.CreatedAt).Take(300).Select(l => new
            {
                id = l.Id,
                createdAt = l.CreatedAt,
                clientName = l.ClientName,
                sourceName = sourceNames.GetValueOrDefault(l.SourceId, "—"),
                campaign = l.AdCampaignId.HasValue ? adNames.GetValueOrDefault(l.AdCampaignId.Value) : null,
                purpose = l.Purpose.ToString(),
                area = l.Area,
                createdBy = l.CreatedBy,
                group = l.Group,
                assignee = l.Assignee,
                stage = l.LatestStatus.ToString(),
                lastActivityAt = l.Acts.Count > 0 ? l.Acts[^1].CreatedAt : l.CreatedAt
            }).ToList();

            return Ok(new
            {
                success = true,
                data = new
                {
                    period = new { from = from.ToString("yyyy-MM-dd"), to = to.ToString("yyyy-MM-dd"), bucket = byMonth ? "month" : "day" },
                    kpi,
                    followTypes,
                    funnel,
                    origins,
                    sources,
                    sellers,
                    requirements,
                    queries,
                    owners,
                    trend,
                    leads
                }
            });
        }

        private async Task<(int? BranchId, int? UserId, int? CreatedByOnly, IActionResult? Error)> ResolveScopeAsync(int? requestedBranch, int? requestedUser)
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

            // Who sees what is the data scope of "lead_report" in the Role Permission screen (no read = not allowed).
            switch (await this.DataScopeAsync(AccessKeys.LeadReport))
            {
                case EDataScope.All:
                    return (requestedBranch, requestedUser, null, null);
                case EDataScope.Branch:
                    return (userRole.BranchId ?? requestedBranch, requestedUser, null, null);
                case EDataScope.Own:
                    // Sales advisors own the leads assigned to them; everyone else owns the leads they entered.
                    return await this.InPoolAsync(AccessKeys.PoolSalesAdvisor)
                        ? (userRole.BranchId, me, null, null)
                        : (userRole.BranchId, null, me, null);
                default:
                    return (null, null, null, StatusCode(403, new { success = false, message = "Not allowed" }));
            }
        }

        private class ActRow
        {
            public int Id { get; set; }
            public int LeadId { get; set; }
            public LeadActivityStatus Status { get; set; }
            public int? AssignTo { get; set; }
            public long CreatedAt { get; set; }
            public long? TokenAmount { get; set; }
        }

        private class CohortLead
        {
            public int Id { get; set; }
            public long CreatedAt { get; set; }
            public int CreatedBy { get; set; }
            public int SourceId { get; set; }
            public int? AdCampaignId { get; set; }
            public ClientType? ClientType { get; set; }
            public string ClientName { get; set; } = string.Empty;
            public PurposeType Purpose { get; set; }
            public string? PropertyType { get; set; }
            public string? Area { get; set; }
            public List<ActRow> Acts { get; set; } = new();
            public LeadActivityStatus LatestStatus { get; set; }
            public int? Assignee { get; set; }
            public int? Branch { get; set; }
            public string Group { get; set; } = "Other";
        }

        private class FuRow
        {
            public int LeadId { get; set; }
            public FollowUpType Type { get; set; }
            public bool IsCompleted { get; set; }
            public long? CompletedDate { get; set; }
            public long FollowUpDate { get; set; }
            public int? UpdatedBy { get; set; }
            public int[]? PropertyIds { get; set; }
            public int Owner { get; set; }
        }
    }
}
