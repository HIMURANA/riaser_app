using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Lead;
using ProBix.Entity.Media;
using ProBix.Entity.Submission;
using ProBix.Repository;
using ProBix.Service;
using ProBix.Service.Media;
using ProBix.Service.Access;
using System.Globalization;
using System.Security.Claims;

namespace ProBix.Controllers.Media
{
    /// <summary>
    /// What every marketing team member did in a period, and where work slipped: missed follow-ups, shoots that ran late,
    /// edits past their estimate, planned work left undone. It reads what the system already records (shoot and edit
    /// workflow, the team calendar, form queries, lead follow-ups and SLA, data entry) so nobody has to fill in a form.
    /// Managers see the whole team; everybody else sees only their own row.
    /// </summary>
    [Route("api/marketing-report")]
    [ApiController]
    [Authorize]
    public class MarketingReportController : ControllerBase
    {
        public const string ContentKey = "marketing_report";
        private const int ManagerAccessLevel = 2;
        private const int MaxRangeDays = 93;
        private const int ExceptionLimit = 300;
        private const long Hour = 3_600_000L;
        private const long Day = 86_400_000L;
        /// An edit finished within half an hour of its estimate is on time for the report.
        private const long LateGraceMs = 30 * 60_000L;

        private readonly AppDbContext _db;
        private readonly IMenuPermissionChecker _permissions;
        private readonly IUserRepository _users;

        public MarketingReportController(AppDbContext db, IMenuPermissionChecker permissions, IUserRepository users)
        {
            _db = db;
            _permissions = permissions;
            _users = users;
        }

        private static long ToMs(DateTime local) => new DateTimeOffset(local).ToUnixTimeMilliseconds();
        private static DateTime Local(long ms) => DateTimeOffset.FromUnixTimeMilliseconds(ms).ToLocalTime().DateTime;

        private static readonly Dictionary<MediaWorkKind, string> KindNames = new()
        {
            [MediaWorkKind.Shoot] = "Shoot", [MediaWorkKind.PhotoEdit] = "Photo editing", [MediaWorkKind.VideoEdit] = "Video editing",
            [MediaWorkKind.Design] = "Design", [MediaWorkKind.Content] = "Content writing", [MediaWorkKind.Social] = "Posting & replies",
            [MediaWorkKind.Ads] = "Ads, SEO & reports", [MediaWorkKind.Live] = "Live session", [MediaWorkKind.Planning] = "Planning",
            [MediaWorkKind.Coordination] = "Calls, entry & coordination", [MediaWorkKind.Other] = "Other",
        };

        private class Issue
        {
            public string Type { get; set; } = "";
            public int? MemberId { get; set; }
            public string Title { get; set; } = "";
            public string? Detail { get; set; }
            public long DueAt { get; set; }
            public long LateMinutes { get; set; }
            public string RefKind { get; set; } = "";
            public int RefId { get; set; }
        }

        [HttpGet]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Get([FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate, [FromQuery] int? userId)
        {
            if (!await _permissions.HasAsync(User, ContentKey, EPermissionType.Read))
                return StatusCode(403, new { success = false, message = "Not allowed" });

            var today = DateTime.Today;
            var from = (fromDate ?? new DateTime(today.Year, today.Month, 1)).Date;
            var to = (toDate ?? today).Date;
            if (from > to) return BadRequest(new { success = false, message = "Start date cannot be after end date." });
            if (to > today) return BadRequest(new { success = false, message = "End date cannot be in the future." });
            if ((to - from).TotalDays > MaxRangeDays) return BadRequest(new { success = false, message = $"Date range cannot be longer than {MaxRangeDays} days." });

            var fromMs = ToMs(from);
            var toMs = ToMs(to.AddDays(1));
            var nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            // ---- who may see whom --------------------------------------------------------------
            var me = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var meId) ? meId : 0;
            var seesAll = await SeesAllAsync(me);
            if (!seesAll) userId = me;

            // ---- the team ----------------------------------------------------------------------
            var memberRows = await _db.UserRoles.AsNoTracking()
                .Where(r => RowAccess.RolesWith(_db, AccessKeys.PoolMarketing).Contains(r.RoleId) && r.User!.IsActive != false && r.User.IsSuper != true)
                .Select(r => new { r.UserId, r.User!.Name, r.User.EmployeeId, r.User.ImgUrl, Role = r.Role!.Name, r.BranchId })
                .ToListAsync();
            var team = memberRows.GroupBy(r => r.UserId).Select(g => g.First())
                .Where(m => !userId.HasValue || m.UserId == userId.Value)
                .OrderBy(m => m.Name).ToList();
            var ids = team.Select(m => m.UserId).ToList();
            var nameOf = team.ToDictionary(m => m.UserId, m => m.Name);

            var issues = new List<Issue>();
            var actions = new List<(int User, long At, string Cat)>();

            // ---- shoots ------------------------------------------------------------------------
            var shootRows = await _db.MediaRequests.AsNoTracking()
                .Where(r => r.AssigneeId != null && ids.Contains(r.AssigneeId.Value)
                            && ((r.ScheduledDate >= fromMs && r.ScheduledDate < toMs) || (r.ShootDoneAt >= fromMs && r.ShootDoneAt < toMs)))
                .Select(r => new { r.Id, r.AssigneeId, r.ScheduledDate, r.ShootDoneAt, r.Status, PiCode = r.Product != null ? r.Product.PropertyId : null })
                .ToListAsync();
            // A shoot is late when it is still not done after the day it was booked for, or was done after that day.
            bool ShootLate(long? scheduled, long? done) => scheduled.HasValue && (done ?? nowMs) > ToMs(Local(scheduled.Value).Date.AddDays(1));
            foreach (var r in shootRows)
            {
                if (r.ShootDoneAt >= fromMs && r.ShootDoneAt < toMs) actions.Add((r.AssigneeId!.Value, r.ShootDoneAt!.Value, "shoot"));
                if (r.ShootDoneAt == null && ShootLate(r.ScheduledDate, null) && r.Status is MediaRequestStatus.Scheduled or MediaRequestStatus.ReshootRequested)
                    issues.Add(new Issue
                    {
                        Type = "shoot_late", MemberId = r.AssigneeId, Title = $"Shoot {r.PiCode ?? "#" + r.Id} not done", Detail = "Booked shoot day has passed",
                        DueAt = r.ScheduledDate!.Value, LateMinutes = (nowMs - ToMs(Local(r.ScheduledDate.Value).Date.AddDays(1))) / 60000, RefKind = "request", RefId = r.Id,
                    });
            }

            // ---- editing -----------------------------------------------------------------------
            var editRows = await _db.MediaEditTasks.AsNoTracking()
                .Where(t => t.AssigneeId != null && ids.Contains(t.AssigneeId.Value)
                            && ((t.EstStartAt >= fromMs && t.EstStartAt < toMs) || (t.CompletedAt >= fromMs && t.CompletedAt < toMs)
                                || (t.Status != MediaEditTaskStatus.Done && t.EstCompleteAt != null && t.EstCompleteAt < nowMs)))
                .Select(t => new { t.Id, t.RequestId, t.AssigneeId, t.Kind, t.Status, t.EstStartAt, t.EstCompleteAt, t.CompletedAt, PiCode = t.Request!.Product != null ? t.Request.Product.PropertyId : null })
                .ToListAsync();
            foreach (var t in editRows)
            {
                var kind = t.Kind == MediaEditKind.Photo ? "photo" : "video";
                if (t.CompletedAt >= fromMs && t.CompletedAt < toMs) actions.Add((t.AssigneeId!.Value, t.CompletedAt!.Value, "edit"));
                if (t.Status != MediaEditTaskStatus.Done && t.EstCompleteAt < nowMs)
                    issues.Add(new Issue
                    {
                        Type = "edit_overdue", MemberId = t.AssigneeId, Title = $"{t.PiCode ?? "#" + t.RequestId} {kind} editing past its estimate", Detail = "Estimated finish has passed",
                        DueAt = t.EstCompleteAt!.Value, LateMinutes = (nowMs - t.EstCompleteAt.Value) / 60000, RefKind = "request", RefId = t.RequestId,
                    });
                else if (t.Status == MediaEditTaskStatus.Done && t.CompletedAt > t.EstCompleteAt + LateGraceMs && t.CompletedAt >= fromMs && t.CompletedAt < toMs)
                    issues.Add(new Issue
                    {
                        Type = "edit_late", MemberId = t.AssigneeId, Title = $"{t.PiCode ?? "#" + t.RequestId} {kind} editing finished late", Detail = "Done after the estimated finish",
                        DueAt = t.EstCompleteAt!.Value, LateMinutes = (t.CompletedAt!.Value - t.EstCompleteAt.Value) / 60000, RefKind = "request", RefId = t.RequestId,
                    });
            }
            // Edits nobody has estimated yet, and requests nobody has approved: work waiting on a person, whoever that is.
            var noEstimate = await _db.MediaEditTasks.AsNoTracking()
                .Where(t => t.Status == MediaEditTaskStatus.Pending && t.EstStartAt == null && t.CreatedAt < nowMs - Day)
                .Select(t => new { t.Id, t.RequestId, t.AssigneeId, t.Kind, t.CreatedAt, PiCode = t.Request!.Product != null ? t.Request.Product.PropertyId : null })
                .ToListAsync();
            foreach (var t in noEstimate.Where(t => !userId.HasValue || t.AssigneeId == userId))
                issues.Add(new Issue
                {
                    Type = "edit_no_estimate", MemberId = t.AssigneeId, Title = $"{t.PiCode ?? "#" + t.RequestId} {(t.Kind == MediaEditKind.Photo ? "photo" : "video")} editing has no estimate", Detail = "Waiting for an editor to plan it",
                    DueAt = t.CreatedAt + Day, LateMinutes = (nowMs - t.CreatedAt - Day) / 60000, RefKind = "request", RefId = t.RequestId,
                });
            if (!userId.HasValue)
            {
                var waiting = await _db.MediaRequests.AsNoTracking()
                    .Where(r => r.Status == MediaRequestStatus.Requested && r.CreatedAt < nowMs - Day)
                    .Select(r => new { r.Id, r.CreatedAt, PiCode = r.Product != null ? r.Product.PropertyId : null, r.PreferredDate })
                    .ToListAsync();
                foreach (var r in waiting)
                    issues.Add(new Issue
                    {
                        Type = "request_waiting", MemberId = null, Title = $"Shoot request {r.PiCode ?? "#" + r.Id} is waiting for approval", Detail = "Nobody has scheduled it yet",
                        DueAt = r.CreatedAt + Day, LateMinutes = (nowMs - r.CreatedAt - Day) / 60000, RefKind = "request", RefId = r.Id,
                    });
            }

            // ---- calendar work -----------------------------------------------------------------
            var workRows = await _db.MediaWorkItems.AsNoTracking()
                .Where(w => w.AssigneeId != null && ids.Contains(w.AssigneeId.Value) && w.Status != MediaWorkStatus.Cancelled
                            && ((w.StartAt >= fromMs && w.StartAt < toMs) || (w.CompletedAt >= fromMs && w.CompletedAt < toMs)))
                .Select(w => new { w.Id, w.Title, w.Kind, w.AssigneeId, w.StartAt, w.EndAt, w.Status, w.CompletedAt, w.Quantity })
                .ToListAsync();
            foreach (var w in workRows)
            {
                if (w.Status == MediaWorkStatus.Done && w.CompletedAt >= fromMs && w.CompletedAt < toMs) actions.Add((w.AssigneeId!.Value, w.CompletedAt!.Value, "work"));
                var due = w.EndAt ?? w.StartAt + Day;
                if (w.Status != MediaWorkStatus.Done && due < nowMs)
                    issues.Add(new Issue
                    {
                        Type = "work_overdue", MemberId = w.AssigneeId, Title = $"{w.Title} not marked done", Detail = KindNames.GetValueOrDefault(w.Kind, "Work"),
                        DueAt = due, LateMinutes = (nowMs - due) / 60000, RefKind = "work", RefId = w.Id,
                    });
            }

            // ---- form queries and owner submissions ----------------------------------------------
            // Owner submissions (website sellers and "Owners" ad campaigns) are the call center's second queue. They are mapped to the same
            // row shape as a form query, so every count, issue and per-person figure below includes them. Queries moved to Owner Follow-up
            // are left out here; their owner record carries the work on.
            var ownerOpenStatuses = new[] { ESubmissionStatus.New, ESubmissionStatus.Contacted, ESubmissionStatus.InformationCollection };
            var queryRows = (await _db.AdQueries.AsNoTracking()
                .Where(q => q.AssigneeId != null && ids.Contains(q.AssigneeId.Value) && q.Status != AdQueryStatus.Moved
                            && ((q.ReceivedAt >= fromMs && q.ReceivedAt < toMs) || (q.Status == AdQueryStatus.Open && q.DueAt != null && q.DueAt < nowMs)))
                .Select(q => new { q.Id, q.ClientName, q.AssigneeId, q.ReceivedAt, q.Status, q.DueAt, q.FirstContactAt, q.OverdueNotified, IsOwner = false })
                .ToListAsync())
                .Concat(await _db.PropertySubmissions.AsNoTracking()
                    .Where(s => s.AssignedTo != null && ids.Contains(s.AssignedTo.Value)
                                && ((s.CreatedAt >= fromMs && s.CreatedAt < toMs) || (ownerOpenStatuses.Contains(s.Status) && s.NextActionAt != null && s.NextActionAt < nowMs)))
                    .Select(s => new
                    {
                        s.Id, ClientName = s.Name, AssigneeId = s.AssignedTo, ReceivedAt = s.CreatedAt,
                        Status = s.Status == ESubmissionStatus.Converted ? AdQueryStatus.Converted
                            : (s.Status == ESubmissionStatus.Rejected || s.Status == ESubmissionStatus.Duplicate) ? AdQueryStatus.Junk
                            : AdQueryStatus.Open,
                        DueAt = s.NextActionAt, s.FirstContactAt, s.OverdueNotified, IsOwner = true
                    })
                    .ToListAsync())
                .ToList();
            foreach (var q in queryRows)
            {
                if (q.Status == AdQueryStatus.Open && q.DueAt < nowMs)
                    issues.Add(new Issue
                    {
                        Type = q.IsOwner ? "owner_overdue" : "query_overdue", MemberId = q.AssigneeId,
                        Title = q.IsOwner ? $"Owner {q.ClientName} not called back" : $"Form query from {q.ClientName} not followed up",
                        Detail = q.FirstContactAt == null ? "Never called" : "Next follow-up missed",
                        DueAt = q.DueAt!.Value, LateMinutes = (nowMs - q.DueAt.Value) / 60000, RefKind = q.IsOwner ? "owner" : "query", RefId = q.Id,
                    });
            }
            var queryActs = await _db.AdQueryActivities.AsNoTracking()
                .Where(a => a.CreatedAt >= fromMs && a.CreatedAt < toMs && ids.Contains(a.CreatedBy)
                            && (a.Kind == AdQueryActivityKind.Call || a.Kind == AdQueryActivityKind.Classified || a.Kind == AdQueryActivityKind.Converted || a.Kind == AdQueryActivityKind.Junk))
                .Select(a => new { a.CreatedBy, a.CreatedAt }).ToListAsync();
            foreach (var a in queryActs) actions.Add((a.CreatedBy, a.CreatedAt, "query"));
            var ownerActs = await _db.PropertySubmissionHistory.AsNoTracking()
                .Where(h => h.CreatedAt >= fromMs && h.CreatedAt < toMs && ids.Contains(h.CreatedBy)
                            && (h.Type == ESubmissionHistoryType.Contacted || h.Type == ESubmissionHistoryType.Note || h.Type == ESubmissionHistoryType.SentToOnboarding || h.Type == ESubmissionHistoryType.Rejected))
                .Select(h => new { h.CreatedBy, h.CreatedAt }).ToListAsync();
            foreach (var a in ownerActs) actions.Add((a.CreatedBy, a.CreatedAt, "query"));

            // ---- lead follow-ups and SLA -------------------------------------------------------
            var fuRows = await _db.LeadFollowUp.AsNoTracking()
                .Where(f => ids.Contains(f.CreatedBy) && f.CompletedNote != "Lead reassigned" && f.CompletedNote != "Lead transferred"
                            && ((f.FollowUpDate >= fromMs && f.FollowUpDate < toMs) || (f.CompletedDate >= fromMs && f.CompletedDate < toMs)))
                .Select(f => new { f.Id, f.LeadId, f.CreatedBy, f.UpdatedBy, f.FollowUpType, f.FollowUpDate, f.IsCompleted, f.CompletedDate })
                .ToListAsync();
            foreach (var f in fuRows)
            {
                if (f.IsCompleted && f.CompletedDate >= fromMs && f.CompletedDate < toMs) actions.Add((f.UpdatedBy ?? f.CreatedBy, f.CompletedDate!.Value, "followup"));
                if (!f.IsCompleted && f.FollowUpDate < nowMs && f.FollowUpDate >= fromMs)
                    issues.Add(new Issue
                    {
                        Type = "followup_overdue", MemberId = f.CreatedBy, Title = $"Lead #{f.LeadId} {f.FollowUpType.ToString().ToLowerInvariant()} follow-up missed", Detail = "Scheduled follow-up not completed",
                        DueAt = f.FollowUpDate, LateMinutes = (nowMs - f.FollowUpDate) / 60000, RefKind = "lead", RefId = f.LeadId,
                    });
            }
            var slaRows = await _db.LeadFollowUpSla.AsNoTracking()
                .Where(s => ids.Contains(s.AssignedTo) && s.AssignedAt >= fromMs && s.AssignedAt < toMs && s.Status != ELeadFollowUpSlaStatus.Superseded)
                .Select(s => new { s.AssignedTo, s.Status, s.ResponseMinutes }).ToListAsync();

            // ---- data entry --------------------------------------------------------------------
            var productEntries = await _db.ProductBasicInfo.AsNoTracking()
                .Where(p => ids.Contains(p.CreatedBy) && p.CreatedAt >= fromMs && p.CreatedAt < toMs)
                .Select(p => new { p.CreatedBy, p.CreatedAt }).ToListAsync();
            var leadEntries = await _db.Leads.AsNoTracking()
                .Where(l => ids.Contains(l.CreatedBy) && l.CreatedAt >= fromMs && l.CreatedAt < toMs)
                .Select(l => new { l.CreatedBy, l.CreatedAt }).ToListAsync();
            var onboardRows = await _db.ProductOnboardActivities.AsNoTracking()
                .Where(a => ids.Contains(a.CreatedBy) && a.CreatedAt >= fromMs && a.CreatedAt < toMs)
                .Select(a => new { a.CreatedBy, a.CreatedAt }).ToListAsync();
            foreach (var p in productEntries) actions.Add((p.CreatedBy, p.CreatedAt, "entry"));
            foreach (var l in leadEntries) actions.Add((l.CreatedBy, l.CreatedAt, "entry"));
            foreach (var o in onboardRows) actions.Add((o.CreatedBy, o.CreatedAt, "entry"));

            // ---- per member --------------------------------------------------------------------
            var members = team.Select(m =>
            {
                var id = m.UserId;
                var shoots = shootRows.Where(r => r.AssigneeId == id).ToList();
                var edits = editRows.Where(t => t.AssigneeId == id).ToList();
                var work = workRows.Where(w => w.AssigneeId == id).ToList();
                var queries = queryRows.Where(q => q.AssigneeId == id && q.ReceivedAt >= fromMs && q.ReceivedAt < toMs).ToList();
                var follow = fuRows.Where(f => f.CreatedBy == id).ToList();
                var sla = slaRows.Where(s => s.AssignedTo == id).ToList();
                var doneEdits = edits.Where(t => t.CompletedAt >= fromMs && t.CompletedAt < toMs).ToList();
                var mine = actions.Where(a => a.User == id).ToList();
                var responses = queries.Where(q => q.FirstContactAt != null).Select(q => (q.FirstContactAt!.Value - q.ReceivedAt) / 60000.0).ToList();
                var slaTimes = sla.Where(s => s.ResponseMinutes != null).Select(s => (double)s.ResponseMinutes!.Value).ToList();
                var memberIssues = issues.Where(i => i.MemberId == id).ToList();

                return new
                {
                    userId = id,
                    name = m.Name,
                    employeeId = m.EmployeeId,
                    imgUrl = m.ImgUrl,
                    role = m.Role,
                    branchId = m.BranchId,
                    actions = mine.Count,
                    activeDays = mine.Select(a => Local(a.At).Date).Distinct().Count(),
                    shoots = new
                    {
                        scheduled = shoots.Count(r => r.ScheduledDate >= fromMs && r.ScheduledDate < toMs),
                        done = shoots.Count(r => r.ShootDoneAt >= fromMs && r.ShootDoneAt < toMs),
                        late = shoots.Count(r => ShootLate(r.ScheduledDate, r.ShootDoneAt) && r.ScheduledDate >= fromMs && r.ScheduledDate < toMs),
                    },
                    edits = new
                    {
                        planned = edits.Count(t => t.EstStartAt >= fromMs && t.EstStartAt < toMs),
                        done = doneEdits.Count,
                        overdue = edits.Count(t => t.Status != MediaEditTaskStatus.Done && t.EstCompleteAt < nowMs),
                        lateDone = doneEdits.Count(t => t.CompletedAt > t.EstCompleteAt + LateGraceMs),
                        avgHours = doneEdits.Where(t => t.EstStartAt != null).Select(t => (t.CompletedAt!.Value - t.EstStartAt!.Value) / (double)Hour).DefaultIfEmpty(-1).Average() is var a && a >= 0 ? Math.Round(a, 1) : (double?)null,
                    },
                    work = new
                    {
                        planned = work.Count(w => w.StartAt >= fromMs && w.StartAt < toMs),
                        done = work.Count(w => w.Status == MediaWorkStatus.Done),
                        overdue = work.Count(w => w.Status != MediaWorkStatus.Done && (w.EndAt ?? w.StartAt + Day) < nowMs),
                        hours = Math.Round(work.Where(w => w.EndAt != null).Sum(w => (w.EndAt!.Value - w.StartAt) / (double)Hour), 1),
                        quantity = work.Sum(w => w.Quantity ?? 0),
                    },
                    queries = new
                    {
                        assigned = queries.Count,
                        contacted = queries.Count(q => q.FirstContactAt != null),
                        overdue = queryRows.Count(q => q.AssigneeId == id && q.Status == AdQueryStatus.Open && q.DueAt < nowMs),
                        missed = queries.Count(q => q.OverdueNotified),
                        converted = queries.Count(q => q.Status == AdQueryStatus.Converted),
                        junk = queries.Count(q => q.Status == AdQueryStatus.Junk),
                        avgResponseMinutes = responses.Count > 0 ? Math.Round(responses.Average(), 0) : (double?)null,
                    },
                    followUps = new
                    {
                        scheduled = follow.Count(f => f.FollowUpDate >= fromMs && f.FollowUpDate < toMs),
                        done = follow.Count(f => f.IsCompleted && f.CompletedDate >= fromMs && f.CompletedDate < toMs),
                        overdue = follow.Count(f => !f.IsCompleted && f.FollowUpDate < nowMs && f.FollowUpDate >= fromMs),
                        slaOnTime = sla.Count(s => s.Status == ELeadFollowUpSlaStatus.FollowedUp),
                        slaMissed = sla.Count(s => s.Status == ELeadFollowUpSlaStatus.Missed || s.Status == ELeadFollowUpSlaStatus.MissedHistorical),
                        avgResponseMinutes = slaTimes.Count > 0 ? Math.Round(slaTimes.Average(), 0) : (double?)null,
                    },
                    entries = new
                    {
                        products = productEntries.Count(p => p.CreatedBy == id),
                        leads = leadEntries.Count(l => l.CreatedBy == id),
                        onboard = onboardRows.Count(o => o.CreatedBy == id),
                    },
                    issues = memberIssues.Count,
                    lateIssues = memberIssues.Count(i => i.LateMinutes > 60 * 24),
                };
            }).ToList();

            // ---- daily matrix ------------------------------------------------------------------
            var days = new List<string>();
            for (var d = from; d <= to; d = d.AddDays(1)) days.Add(d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            var perDay = actions.GroupBy(a => (a.User, Day: Local(a.At).Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)))
                .ToDictionary(g => g.Key, g => g.GroupBy(x => x.Cat).ToDictionary(c => c.Key, c => c.Count()));
            var daily = new
            {
                days,
                rows = team.Select(m => new
                {
                    userId = m.UserId,
                    cells = days.Select(day => perDay.TryGetValue((m.UserId, day), out var cats)
                        ? new { total = cats.Values.Sum(), shoot = cats.GetValueOrDefault("shoot"), edit = cats.GetValueOrDefault("edit"), work = cats.GetValueOrDefault("work"),
                                query = cats.GetValueOrDefault("query"), followup = cats.GetValueOrDefault("followup"), entry = cats.GetValueOrDefault("entry") }
                        : new { total = 0, shoot = 0, edit = 0, work = 0, query = 0, followup = 0, entry = 0 }).ToList(),
                }).ToList(),
            };

            // ---- work by kind (team calendar) --------------------------------------------------
            var workByKind = workRows.GroupBy(w => w.Kind).Select(g => new
            {
                kind = (int)g.Key,
                name = KindNames.GetValueOrDefault(g.Key, g.Key.ToString()),
                planned = g.Count(),
                done = g.Count(w => w.Status == MediaWorkStatus.Done),
                quantity = g.Sum(w => w.Quantity ?? 0),
                hours = Math.Round(g.Where(w => w.EndAt != null).Sum(w => (w.EndAt!.Value - w.StartAt) / (double)Hour), 1),
            }).OrderByDescending(x => x.planned).ToList();

            // ---- ads (only for people who run the ads) -----------------------------------------
            object? ads = null;
            if (!userId.HasValue && await _permissions.HasAsync(User, MediaContentKeys.AdCampaign, EPermissionType.Read))
                ads = await AdsAsync(from, to, fromMs, toMs);

            // ---- exceptions: worst first -------------------------------------------------------
            var exceptions = issues.OrderByDescending(i => i.LateMinutes).Take(ExceptionLimit).Select(i => new
            {
                type = i.Type,
                memberId = i.MemberId,
                member = i.MemberId.HasValue ? nameOf.GetValueOrDefault(i.MemberId.Value) : null,
                title = i.Title,
                detail = i.Detail,
                dueAt = i.DueAt,
                lateMinutes = i.LateMinutes,
                refKind = i.RefKind,
                refId = i.RefId,
            }).ToList();

            var kpi = new
            {
                members = members.Count,
                activeMembers = members.Count(m => m.actions > 0),
                actions = members.Sum(m => m.actions),
                shootsDone = members.Sum(m => m.shoots.done),
                shootsLate = members.Sum(m => m.shoots.late),
                editsDone = members.Sum(m => m.edits.done),
                editsOverdue = members.Sum(m => m.edits.overdue),
                workDone = members.Sum(m => m.work.done),
                workOverdue = members.Sum(m => m.work.overdue),
                queriesAssigned = members.Sum(m => m.queries.assigned),
                queriesOverdue = members.Sum(m => m.queries.overdue),
                followUpsOverdue = members.Sum(m => m.followUps.overdue),
                slaMissed = members.Sum(m => m.followUps.slaMissed),
                issues = issues.Count,
                idleMembers = members.Where(m => m.actions == 0).Select(m => m.name).ToList(),
            };

            return Ok(new
            {
                success = true,
                data = new
                {
                    period = new { from = from.ToString("yyyy-MM-dd"), to = to.ToString("yyyy-MM-dd") },
                    scope = seesAll ? "team" : "self",
                    kpi,
                    members,
                    daily,
                    workByKind,
                    exceptions,
                    issueCounts = issues.GroupBy(i => i.Type).ToDictionary(g => g.Key, g => g.Count()),
                    ads,
                },
            });
        }

        /// Spend, form queries and leads of the period, per ad (USD as Meta reports it).
        private async Task<object> AdsAsync(DateTime from, DateTime to, long fromMs, long toMs)
        {
            var fromYmd = from.Year * 10000 + from.Month * 100 + from.Day;
            var toYmd = to.Year * 10000 + to.Month * 100 + to.Day;
            var perf = await _db.AdPerformanceDaily.AsNoTracking()
                .Where(p => p.Date >= fromYmd && p.Date <= toYmd)
                .GroupBy(p => p.CampaignId)
                .Select(g => new { CampaignId = g.Key, Spend = g.Sum(p => p.Spend), Impressions = g.Sum(p => p.Impressions), Clicks = g.Sum(p => p.Clicks), Submissions = g.Sum(p => p.Leads) })
                .ToListAsync();
            var queries = await _db.AdQueries.AsNoTracking()
                .Where(q => q.AdCampaignId != null && q.Status != AdQueryStatus.Moved && q.ReceivedAt >= fromMs && q.ReceivedAt < toMs)
                .GroupBy(q => q.AdCampaignId!.Value)
                .Select(g => new { CampaignId = g.Key, Queries = g.Count(), Junk = g.Count(q => q.Status == AdQueryStatus.Junk), Leads = g.Count(q => q.Status == AdQueryStatus.Converted), Waiting = g.Count(q => q.Status == AdQueryStatus.Open) })
                .ToListAsync();
            // "Owners" campaigns collect people who want to list a property: their submissions count like form queries
            // (waiting = still being called, junk = rejected / duplicate, leads = became a property).
            var ownerRows = await _db.PropertySubmissions.AsNoTracking()
                .Where(s => s.AdCampaignId != null && s.CreatedAt >= fromMs && s.CreatedAt < toMs)
                .GroupBy(s => s.AdCampaignId!.Value)
                .Select(g => new
                {
                    CampaignId = g.Key,
                    Queries = g.Count(),
                    Junk = g.Count(s => s.Status == ESubmissionStatus.Rejected || s.Status == ESubmissionStatus.Duplicate),
                    Leads = g.Count(s => s.Status == ESubmissionStatus.Converted),
                    Waiting = g.Count(s => s.Status == ESubmissionStatus.New || s.Status == ESubmissionStatus.Contacted || s.Status == ESubmissionStatus.InformationCollection || s.Status == ESubmissionStatus.Qualified)
                })
                .ToListAsync();
            queries = queries.Concat(ownerRows).GroupBy(x => x.CampaignId)
                .Select(g => new { CampaignId = g.Key, Queries = g.Sum(x => x.Queries), Junk = g.Sum(x => x.Junk), Leads = g.Sum(x => x.Leads), Waiting = g.Sum(x => x.Waiting) })
                .ToList();
            var names = await _db.AdCampaigns.AsNoTracking().Select(c => new { c.Id, c.Name }).ToDictionaryAsync(c => c.Id, c => c.Name);

            // The rest of the chain for buyer ads: leads that began as this ad's queries, and how many of them got registered.
            var adLeads = await _db.Leads.AsNoTracking()
                .Where(l => l.AdCampaignId != null && l.CreatedAt >= fromMs && l.CreatedAt < toMs)
                .GroupBy(l => l.AdCampaignId!.Value).Select(g => new { CampaignId = g.Key, Count = g.Count() }).ToListAsync();
            var adRegistrations = (await _db.LeadActivities.AsNoTracking()
                    .Where(a => a.Status == LeadActivityStatus.Registration && a.CreatedAt >= fromMs && a.CreatedAt < toMs && a.Lead!.AdCampaignId != null)
                    .Select(a => new { a.LeadId, CampaignId = a.Lead!.AdCampaignId!.Value }).ToListAsync())
                .GroupBy(a => a.CampaignId).ToDictionary(g => g.Key, g => g.Select(x => x.LeadId).Distinct().Count());
            var goals = await _db.AdCampaigns.AsNoTracking().Select(c => new { c.Id, c.LeadGoal }).ToDictionaryAsync(c => c.Id, c => (int)c.LeadGoal);

            var rows = perf.Select(p => p.CampaignId).Union(queries.Select(q => q.CampaignId)).Distinct().Select(id =>
            {
                var p = perf.FirstOrDefault(x => x.CampaignId == id);
                var q = queries.FirstOrDefault(x => x.CampaignId == id);
                return new
                {
                    campaignId = id,
                    name = names.GetValueOrDefault(id, $"Ad {id}"),
                    spend = p?.Spend ?? 0m,
                    impressions = p?.Impressions ?? 0,
                    clicks = p?.Clicks ?? 0,
                    submissions = p?.Submissions ?? 0,
                    queries = q?.Queries ?? 0,
                    waiting = q?.Waiting ?? 0,
                    junk = q?.Junk ?? 0,
                    leads = q?.Leads ?? 0,
                    costPerQuery = q != null && q.Queries > 0 && p != null && p.Submissions <= q.Queries * 11 / 10 ? Math.Round(p.Spend / q.Queries, 2) : (decimal?)null,
                    // goal 1 = buyers (a "lead" is a CRM lead made from a query), goal 2 = owners (a "lead" is an owner who became a property)
                    goal = goals.GetValueOrDefault(id, 1),
                    crmLeads = adLeads.FirstOrDefault(x => x.CampaignId == id)?.Count ?? 0,
                    registrations = adRegistrations.GetValueOrDefault(id),
                    costPerLead = (q?.Leads ?? 0) > 0 && (p?.Spend ?? 0) > 0 ? Math.Round(p!.Spend / q!.Leads, 2) : (decimal?)null,
                    costPerRegistration = adRegistrations.GetValueOrDefault(id) > 0 && (p?.Spend ?? 0) > 0 ? Math.Round(p!.Spend / adRegistrations[id], 2) : (decimal?)null,
                };
            }).OrderByDescending(r => r.spend).ThenByDescending(r => r.queries).ToList();

            return new
            {
                spend = rows.Sum(r => r.spend),
                clicks = rows.Sum(r => r.clicks),
                submissions = rows.Sum(r => r.submissions),
                queries = rows.Sum(r => r.queries),
                junk = rows.Sum(r => r.junk),
                leads = rows.Sum(r => r.leads),
                registrations = rows.Sum(r => r.registrations),
                campaigns = rows.Take(12).ToList(),
            };
        }

        /// Super users, managers (access level 2+), and anyone with Write on the report see the whole team.
        private async Task<bool> SeesAllAsync(int userId)
        {
            if (await _db.Users.AsNoTracking().AnyAsync(u => u.Id == userId && u.IsSuper == true)) return true;
            if (await _permissions.HasAsync(User, ContentKey, EPermissionType.Write)) return true;
            var userRoleId = User.FindFirstValue("user_role_id");
            if (string.IsNullOrEmpty(userRoleId)) return false;
            var userRole = await _users.GetUserRolesByIdAsync(userRoleId);
            return (userRole?.Role?.AccessLevel ?? 0) >= ManagerAccessLevel;
        }
    }
}
