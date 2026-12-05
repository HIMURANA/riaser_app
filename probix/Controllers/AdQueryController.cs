using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Lead;
using ProBix.Entity.Product;
using ProBix.Service;
using ProBix.Service.Access;
using ProBix.Service.Media;
using System.Security.Claims;
using System.Text.Json;

namespace ProBix.Controllers
{
    /// Lead-form queries for the call center: the inbox, call log, classification (junk / normal / prospect / high
    /// prospect), follow-up person and conversion into a lead for a sales person.
    /// Reads need ad_query Read; each action checks its own key (ad_query, ad_query_assign, ad_query_convert).
    [Route("api/ad-queries")]
    [ApiController]
    [Authorize]
    [PermissionCheckedInCode("each action checks its content key in the controller / workflow service")]
    public class AdQueryController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IAdQueryService _service;
        private readonly IMenuPermissionChecker _permissions;
        private readonly IMediaActorResolver _actors;
        private readonly ILogger<AdQueryController> _logger;

        public AdQueryController(AppDbContext db, IAdQueryService service, IMenuPermissionChecker permissions,
            IMediaActorResolver actors, ILogger<AdQueryController> logger)
        {
            _db = db;
            _service = service;
            _permissions = permissions;
            _actors = actors;
            _logger = logger;
        }

        public class AdQueryListQuery
        {
            /// open | overdue | converted | junk | all
            public string View { get; set; } = "open";
            public bool Mine { get; set; }
            public int? Stage { get; set; }
            /// 1 Meta ad, 2 website enquiry.
            public int? Source { get; set; }
            public int? CampaignId { get; set; }
            /// Follow-up person.
            public int? AssigneeId { get; set; }
            /// Received between these Unix milliseconds (inclusive / exclusive). The overdue view ignores them.
            public long? From { get; set; }
            public long? To { get; set; }
            public string? Search { get; set; }
            public int Page { get; set; } = 1;
            public int PageSize { get; set; } = 25;
        }

        [HttpGet]
        public Task<IActionResult> GetList([FromQuery] AdQueryListQuery q) => Run(async () =>
        {
            await RequireReadAsync();
            var userId = CurrentUserId();
            var now = Now();

            var query = _db.AdQueries.AsNoTracking().AsQueryable();
            // Only users with "see all" get everybody's queries; the rest see (and filter within) their own.
            var canSeeAll = await CanSeeAllAsync();
            if (!canSeeAll || q.Mine) query = query.Where(x => x.AssigneeId == userId);
            if (canSeeAll && q.AssigneeId.HasValue) query = query.Where(x => q.AssigneeId == -1 ? x.AssigneeId == null : x.AssigneeId == q.AssigneeId);
            // Filtering by ad is for the people who run the ads (SEO).
            if (q.CampaignId.HasValue && await _permissions.HasAsync(User, "ad_campaign", EPermissionType.Read))
                query = query.Where(x => x.AdCampaignId == q.CampaignId);
            if (q.Stage.HasValue) query = query.Where(x => (int?)x.Stage == q.Stage);
            if (q.Source.HasValue) query = query.Where(x => (int)x.Source == q.Source);
            if (!string.IsNullOrWhiteSpace(q.Search))
            {
                var s = q.Search.Trim();
                // Phone ignores formatting: "01675827778" finds "+880 1675-827778" (see PhoneNumberHelper.ToContainsKey).
                var phoneKey = PhoneNumberHelper.ToContainsKey(s);
                bool looksLikePhone = phoneKey != null;

                query = query.Where(x =>
                    x.ClientName.Contains(s)
                    || (x.Email != null && x.Email.Contains(s))
                    || (looksLikePhone && x.Phone != null && x.Phone.Replace(" ", "").Replace("-", "").Replace("(", "").Replace(")", "").Replace("+", "").Contains(phoneKey!))
                    || (!looksLikePhone && x.Phone != null && x.Phone.Contains(s)));
            }

            // Overdue work must never hide behind the date range: yesterday's missed call is still overdue today.
            var undated = query;
            if (q.From.HasValue) query = query.Where(x => x.ReceivedAt >= q.From.Value);
            if (q.To.HasValue) query = query.Where(x => x.ReceivedAt < q.To.Value);

            // Same-client index (live, so it also finds repeats that arrived before duplicates were marked automatically).
            var sameClient = await LoadSameClientIndexAsync();
            var repeatIds = sameClient.RepeatQueryIds;

            // Tile counts ignore the view but respect the other filters.
            var counts = new
            {
                repeat = await query.CountAsync(x => x.Status != AdQueryStatus.Duplicate && repeatIds.Contains(x.Id)),
                open = await query.CountAsync(x => x.Status == AdQueryStatus.Open),
                overdue = await undated.CountAsync(x => x.Status == AdQueryStatus.Open && x.DueAt != null && x.DueAt < now),
                converted = await query.CountAsync(x => x.Status == AdQueryStatus.Converted),
                junk = await query.CountAsync(x => x.Status == AdQueryStatus.Junk),
                duplicate = await query.CountAsync(x => x.Status == AdQueryStatus.Duplicate),
            };

            query = q.View switch
            {
                "overdue" => undated.Where(x => x.Status == AdQueryStatus.Open && x.DueAt != null && x.DueAt < now),
                "converted" => query.Where(x => x.Status == AdQueryStatus.Converted),
                "junk" => query.Where(x => x.Status == AdQueryStatus.Junk),
                "duplicate" => query.Where(x => x.Status == AdQueryStatus.Duplicate),
                "repeat" => query.Where(x => x.Status != AdQueryStatus.Duplicate && repeatIds.Contains(x.Id)),
                "all" => query,
                _ => query.Where(x => x.Status == AdQueryStatus.Open),
            };

            var total = await query.CountAsync();
            var pageSize = Math.Clamp(q.PageSize, 5, 100);
            var page = Math.Max(1, q.Page);

            // Newest first everywhere: closed ones by when they were closed (latest junk / latest lead on top), the rest by arrival.
            var ordered = q.View is "converted" or "junk" or "duplicate"
                ? query.OrderByDescending(x => x.ClosedAt ?? x.ReceivedAt).ThenByDescending(x => x.Id)
                : query.OrderByDescending(x => x.ReceivedAt).ThenByDescending(x => x.Id);

            var rows = await ordered.Skip((page - 1) * pageSize).Take(pageSize).Select(x => new
            {
                x.Id, x.ClientName, x.Phone, x.Email, x.ReceivedAt, x.Status, x.Stage, x.AssigneeId, x.DueAt, x.Source,
                x.LastContactAt, x.ContactCount, x.LeadId, x.DuplicateOfQueryId, x.SalesPersonId, x.AdCampaignId, x.ProductId,
                Campaign = x.AdCampaign != null ? x.AdCampaign.Name : null,
                PiCode = x.AdCampaign != null && x.AdCampaign.Product != null ? x.AdCampaign.Product.PropertyId
                    : _db.ProductBasicInfo.Where(p => p.Id == x.ProductId).Select(p => p.PropertyId).FirstOrDefault(),
            }).ToListAsync();

            var names = await UserNamesAsync(rows.SelectMany(r => new[] { r.AssigneeId, r.SalesPersonId }).Where(i => i.HasValue).Select(i => i!.Value));
            return new
            {
                counts,
                total,
                page,
                pageSize,
                items = rows.Select(r => new
                {
                    r.Id, r.ClientName, r.Phone, r.Email, r.ReceivedAt, r.Status, r.Stage, r.DueAt, r.LastContactAt, r.ContactCount, r.Source,
                    r.LeadId, r.DuplicateOfQueryId, r.AdCampaignId, r.Campaign, r.PiCode,
                    isOverdue = r.Status == AdQueryStatus.Open && r.DueAt != null && r.DueAt < now,
                    sameClientCount = sameClient.CountFor(r.Phone) > 1 ? sameClient.CountFor(r.Phone) : 0,
                    clientLeadId = sameClient.LeadFor(r.Phone) is int lid && lid != r.LeadId ? lid : (int?)null,
                    assignee = Ref(names, r.AssigneeId),
                    salesPerson = Ref(names, r.SalesPersonId),
                }),
            };
        });

        [HttpGet("{id:int}")]
        public Task<IActionResult> GetById(int id) => Run(async () =>
        {
            await RequireReadAsync();
            if (!await CanSeeAllAsync() && !await _db.AdQueries.AnyAsync(x => x.Id == id && x.AssigneeId == CurrentUserId()))
                throw new MediaWorkflowException("This query belongs to someone else.", 403);
            return await DetailAsync(id);
        });

        /// Other queries and the lead of the same client (same phone), whatever their status or campaign.
        [HttpGet("{id:int}/related")]
        public Task<IActionResult> GetRelated(int id) => Run(async () =>
        {
            await RequireReadAsync();
            var canSeeAll = await CanSeeAllAsync();
            var me = CurrentUserId();
            var self = await _db.AdQueries.AsNoTracking().Where(x => x.Id == id)
                .Select(x => new { x.Phone, x.AssigneeId }).FirstOrDefaultAsync()
                ?? throw new MediaWorkflowException("Query not found.", 404);
            if (!canSeeAll && self.AssigneeId != me) throw new MediaWorkflowException("This query belongs to someone else.", 403);

            var index = await LoadSameClientIndexAsync();
            var key = SameClientIndex.Key(self.Phone);
            var ids = key != null && index.Queries.TryGetValue(key, out var all) ? all.Where(i => i != id).ToList() : new List<int>();
            var rows = await _db.AdQueries.AsNoTracking().Where(x => ids.Contains(x.Id)).OrderByDescending(x => x.ReceivedAt)
                .Select(x => new
                {
                    x.Id, x.ClientName, x.Status, x.ReceivedAt, x.LeadId, x.AssigneeId, x.Source,
                    Campaign = x.AdCampaign != null ? x.AdCampaign.Name : null,
                }).ToListAsync();
            var names = canSeeAll ? await UserNamesAsync(rows.Where(r => r.AssigneeId.HasValue).Select(r => r.AssigneeId!.Value)) : new Dictionary<int, string>();

            return new
            {
                leadId = index.LeadFor(self.Phone),
                queries = rows.Select(r => new
                {
                    r.Id, r.ClientName, r.Status, r.ReceivedAt, r.LeadId, r.Campaign, r.Source,
                    assignee = Ref(names, r.AssigneeId),
                    canOpen = canSeeAll || r.AssigneeId == me,
                }),
            };
        });

        /// People who can be chosen as the follow-up person.
        [HttpGet("assignees")]
        public Task<IActionResult> GetAssignees() => Run(async () =>
        {
            await RequireReadAsync();
            var ids = await _actors.GetWritersAsync(AdQueryKeys.Receive);
            var names = await UserNamesAsync(ids);
            return ids.Select(i => Ref(names, i)).Where(r => r != null).OrderBy(r => r!.name).ToList();
        });

        // ─── Call-center dashboard follow-ups panel ────────────────────────────────
        // GET api/ad-queries/follow-ups?queue=new|overdue|today|tomorrow|all&assigneeId=&search=   (older callers: range=…&overdue=bool)
        // Same tabs and rules as the lead and product follow-up panels (see FollowUpPanelQueryAsync).
        [HttpGet("follow-ups")]
        public Task<IActionResult> GetFollowUpsPanel(
            [FromQuery] string range = "today",
            [FromQuery] bool overdue = false,
            [FromQuery] int? assigneeId = null,
            [FromQuery] string? search = null,
            [FromQuery] string? queue = null) => Run(async () =>
        {
            await RequireReadAsync();
            var selected = string.IsNullOrWhiteSpace(queue) ? (overdue ? "overdue" : range) : queue.Trim().ToLowerInvariant();
            var now = Now();
            var query = await FollowUpPanelQueryAsync(selected, assigneeId, search);

            var rows = await query
                .OrderBy(x => x.DueAt ?? long.MaxValue)
                .ThenByDescending(x => x.ReceivedAt)
                .Select(x => new
                {
                    x.Id, x.ClientName, x.Phone, x.Email, x.DueAt, x.ReceivedAt, x.Status, x.Stage,
                    x.AssigneeId, x.ContactCount, x.AdCampaignId,
                    Campaign = x.AdCampaign != null ? x.AdCampaign.Name : null,
                    isOverdue = x.DueAt != null && x.DueAt < now,
                    nextAt = x.DueAt ?? x.ReceivedAt,
                    // Latest activity note
                    LastNote = x.Activities != null ? x.Activities
                        .OrderByDescending(a => a.CreatedAt)
                        .Select(a => a.Note).FirstOrDefault() : null,
                    // Latest activity next follow-up
                    NextFollowUpAt = x.Activities != null ? x.Activities
                        .OrderByDescending(a => a.CreatedAt)
                        .Select(a => (long?)a.NextFollowUpAt).FirstOrDefault() : null,
                })
                .ToListAsync();

            var names = await UserNamesAsync(rows.Select(r => r.AssigneeId).Where(i => i.HasValue).Select(i => i!.Value));

            return rows.Select(r => new
            {
                r.Id, r.ClientName, r.Phone, r.Email, r.DueAt, r.ReceivedAt, r.Stage, r.isOverdue,
                r.Campaign, r.AdCampaignId, r.ContactCount,
                nextAt = r.NextFollowUpAt ?? r.nextAt,
                lastNote = r.LastNote,
                assignee = Ref(names, r.AssigneeId),
            });
        });

        // GET api/ad-queries/follow-ups/counts?assigneeId=&search=  — the number on every tab; each count is the exact query its tab lists.
        [HttpGet("follow-ups/counts")]
        public Task<IActionResult> GetFollowUpsPanelCounts([FromQuery] int? assigneeId = null, [FromQuery] string? search = null) => Run(async () =>
        {
            await RequireReadAsync();
            var counts = new Dictionary<string, int>();
            foreach (var q in new[] { "new", "overdue", "today", "tomorrow", "all" })
                counts[q] = await (await FollowUpPanelQueryAsync(q, assigneeId, search)).CountAsync();
            return counts;
        });

        /// <summary>
        /// The queries of one dashboard tab. Same meaning as the lead panel:
        /// new = nobody has called yet; overdue ("Previous Due") = a missed first call (any day) or a follow-up due on an earlier day;
        /// today = the whole day, including slots whose time has passed; tomorrow = the whole of tomorrow; all = every open query.
        /// New queries (never called) are listed only under New / Previous Due / All, like the lead panel's auto-created rows.
        /// </summary>
        private async Task<IQueryable<AdQuery>> FollowUpPanelQueryAsync(string queue, int? assigneeId, string? search)
        {
            var userId = CurrentUserId();
            var canSeeAll = await _permissions.HasAsync(User, AdQueryKeys.ViewAll, EPermissionType.Write);
            var now = Now();

            var todayStart = new DateTimeOffset(DateTime.Today).ToUnixTimeMilliseconds();
            var todayEnd = todayStart + 86_400_000L - 1;
            var tomorrowStart = todayEnd + 1;
            var tomorrowEnd = tomorrowStart + 86_400_000L - 1;

            var query = _db.AdQueries.AsNoTracking().Where(x => x.Status == AdQueryStatus.Open);

            // Scope: only users with "see all" get everybody's follow-ups (and the agent filter); the rest see their own.
            if (!canSeeAll) query = query.Where(x => x.AssigneeId == userId);
            else if (assigneeId.HasValue) query = query.Where(x => assigneeId == -1 ? x.AssigneeId == null : x.AssigneeId == assigneeId);

            switch (queue)
            {
                case "new":
                    query = query.Where(x => x.FirstContactAt == null);
                    break;
                case "overdue":
                    query = query.Where(x => x.DueAt != null && (x.FirstContactAt == null ? x.DueAt < now : x.DueAt < todayStart));
                    break;
                case "tomorrow":
                    query = query.Where(x => x.FirstContactAt != null && (x.DueAt ?? x.ReceivedAt) >= tomorrowStart && (x.DueAt ?? x.ReceivedAt) <= tomorrowEnd);
                    break;
                case "all":
                    break;
                default: // today
                    query = query.Where(x => x.FirstContactAt != null && (x.DueAt ?? x.ReceivedAt) >= todayStart && (x.DueAt ?? x.ReceivedAt) <= todayEnd);
                    break;
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                // Phone ignores formatting: "01675827778" finds "+880 1675-827778" (see PhoneNumberHelper.ToContainsKey).
                var phoneKey = PhoneNumberHelper.ToContainsKey(term);
                bool looksLikePhone = phoneKey != null;

                query = query.Where(x =>
                    x.ClientName.Contains(term)
                    || (x.Email != null && x.Email.Contains(term))
                    || (looksLikePhone && x.Phone != null && x.Phone.Replace(" ", "").Replace("-", "").Replace("(", "").Replace(")", "").Replace("+", "").Contains(phoneKey!))
                    || (!looksLikePhone && x.Phone != null && x.Phone.Contains(term)));
            }

            return query;
        }

        public record CallBody(string? Note, long? NextFollowUpAt);
        public record NoteBody(string Note);
        public record ScheduleBody(long NextFollowUpAt, string? Note);
        public record ClassifyBody(AdQueryStage Stage, string? Note);
        public record JunkBody(string Reason);
        public record AssignBody(int AssigneeId);
        public record AssigneesBody(List<int>? AssigneeIds);
        public record AssignManyBody(List<int>? Ids, int AssigneeId);
        public record ConvertBody(int SalesPersonId, string? Note);

        [HttpPost("{id:int}/call")]
        public Task<IActionResult> Call(int id, [FromBody] CallBody b) => Write(id, () => _service.LogCallAsync(User, id, new AdQueryCallInput(b.Note, b.NextFollowUpAt)));

        [HttpPost("{id:int}/note")]
        public Task<IActionResult> Note(int id, [FromBody] NoteBody b) => Write(id, () => _service.NoteAsync(User, id, b.Note));

        [HttpPost("{id:int}/schedule")]
        public Task<IActionResult> Schedule(int id, [FromBody] ScheduleBody b) => Write(id, () => _service.ScheduleAsync(User, id, b.NextFollowUpAt, b.Note));

        [HttpPost("{id:int}/classify")]
        public Task<IActionResult> Classify(int id, [FromBody] ClassifyBody b) => Write(id, () => _service.ClassifyAsync(User, id, b.Stage, b.Note));

        [HttpPost("{id:int}/junk")]
        public Task<IActionResult> Junk(int id, [FromBody] JunkBody b) => Write(id, () => _service.MarkJunkAsync(User, id, b.Reason));

        /// Closes an open query as a duplicate of the earlier query / existing lead with the same phone.
        [HttpPost("{id:int}/mark-duplicate")]
        public Task<IActionResult> MarkDuplicate(int id) => Write(id, () => _service.MarkDuplicateAsync(User, id));

        [HttpPost("{id:int}/reopen")]
        public Task<IActionResult> Reopen(int id) => Write(id, () => _service.ReopenAsync(User, id));

        [HttpPost("{id:int}/assign")]
        public Task<IActionResult> Assign(int id, [FromBody] AssignBody b) => Write(id, () => _service.AssignAsync(User, id, b.AssigneeId));

        /// Moves several queries to one follow-up person at once.
        [HttpPost("assign-many")]
        public Task<IActionResult> AssignMany([FromBody] AssignManyBody b) => Run(async () =>
        {
            var moved = await _service.AssignManyAsync(User, (b.Ids ?? new List<int>()).Distinct().ToList(), b.AssigneeId);
            return new { moved };
        });

        [HttpPost("{id:int}/convert")]
        public Task<IActionResult> Convert(int id, [FromBody] ConvertBody b) => Write(id, () => _service.ConvertAsync(User, id, b.SalesPersonId, b.Note));

        /// Optional voice note for the sales person, sent right after "Make lead": stored on the lead this query became.
        /// Sending again replaces the earlier one.
        [HttpPost("{id:int}/voice-note")]
        [RequestSizeLimit(LeadVoiceNoteStorage.MaxBytes + 1024 * 1024)]
        public Task<IActionResult> UploadVoiceNote(int id, IFormFile? file, [FromServices] ILeadVoiceNoteStorage storage) => Run(async () =>
        {
            if (!await _permissions.HasAsync(User, AdQueryKeys.Convert, EPermissionType.Write))
                throw new MediaWorkflowException("You don't have permission to make leads from queries.", 403);
            if (file == null || file.Length == 0) throw new MediaWorkflowException("Record or choose a voice note first.");
            if (file.Length > LeadVoiceNoteStorage.MaxBytes) throw new MediaWorkflowException("The voice recording is too large (maximum 15 MB).");

            var query = await _db.AdQueries.FirstOrDefaultAsync(q => q.Id == id) ?? throw new MediaWorkflowException("Query not found.", 404);
            if (query.LeadId == null) throw new MediaWorkflowException("Make the lead first, then add the voice note.", 409);
            var lead = await _db.Leads.FirstOrDefaultAsync(l => l.Id == query.LeadId) ?? throw new MediaWorkflowException("Lead not found.", 404);

            using var ms = new MemoryStream();
            await file.CopyToAsync(ms);
            var (stored, error) = await storage.SaveAsync(ms.ToArray(), file.FileName, file.ContentType);
            if (stored == null) throw new MediaWorkflowException(error ?? "Couldn't save the voice note.");

            var old = lead.VoiceNoteFile;
            lead.VoiceNoteFile = stored;
            _db.AdQueryActivities.Add(new AdQueryActivity { QueryId = query.Id, Kind = AdQueryActivityKind.Note, Note = "Voice note added for the sales person." });
            try { await _db.SaveChangesAsync(); }
            catch { storage.Delete(stored); throw; }
            if (old != null) storage.Delete(old);
            return new { leadId = lead.Id };
        });

        /// Plays the voice note of a lead (for the sales person). Private file: only signed-in users get it.
        [HttpGet("~/api/lead/{leadId:int}/voice-note")]
        [RequirePermission(AccessKeys.LeadAccess, EPermissionType.Read)]
        public async Task<IActionResult> GetVoiceNote(int leadId, [FromServices] ILeadVoiceNoteStorage storage)
        {
            var file = await _db.Leads.AsNoTracking().Where(l => l.Id == leadId).Select(l => l.VoiceNoteFile).FirstOrDefaultAsync();
            var path = storage.PathOf(file);
            if (path == null) return NotFound(new { success = false, message = "No voice note for this lead." });
            return PhysicalFile(path, ILeadVoiceNoteStorage.ContentTypeFor(path), enableRangeProcessing: true);
        }

        /// Sets who follows up the form queries of an ad. Several people: each new query goes to the least busy of them.
        /// Empty = everyone who works queries, least busy first.
        [HttpPost("campaign/{campaignId:int}/follow-up-person")]
        public Task<IActionResult> SetCampaignAssignee(int campaignId, [FromBody] AssigneesBody b) => Run(async () =>
        {
            if (!await _permissions.HasAsync(User, AdQueryKeys.Assign, EPermissionType.Write))
                throw new MediaWorkflowException("You don't have permission to choose the follow-up person.", 403);
            var campaign = await _db.AdCampaigns.FirstOrDefaultAsync(c => c.Id == campaignId) ?? throw new MediaWorkflowException("Campaign not found.", 404);
            var ids = (b.AssigneeIds ?? new List<int>()).Where(i => i > 0).Distinct().ToList();
            foreach (var id in ids)
                if (!await _actors.IsWriterAsync(id, AdQueryKeys.Receive))
                    throw new MediaWorkflowException("One of the people has no access to lead-form queries.");
            campaign.QueryAssigneeIds = ids;
            campaign.QueryAssigneeId = ids.Count > 0 ? ids[0] : null; // kept in step for older readers
            await _db.SaveChangesAsync();
            return new { campaign.Id, campaign.QueryAssigneeIds };
        });

        public record LeadTypeBody(int Purpose, int PropertyTypeId, int AreaId);

        /// Sets what a lead made from this ad's form queries is (purpose, property type, area). Purpose 0 clears it.
        [HttpPost("campaign/{campaignId:int}/lead-type")]
        public Task<IActionResult> SetCampaignLeadType(int campaignId, [FromBody] LeadTypeBody b) => Run(async () =>
        {
            if (!await _permissions.HasAsync(User, AdQueryKeys.Assign, EPermissionType.Write))
                throw new MediaWorkflowException("You don't have permission to set the lead type.", 403);
            var campaign = await _db.AdCampaigns.FirstOrDefaultAsync(c => c.Id == campaignId) ?? throw new MediaWorkflowException("Campaign not found.", 404);

            if (b.Purpose == 0)
            {
                campaign.QueryPurpose = null;
                campaign.QueryPropertyTypeId = null;
                campaign.QueryAreaId = null;
            }
            else
            {
                if (!Enum.IsDefined(typeof(PurposeType), b.Purpose)) throw new MediaWorkflowException("Pick sell, rent or land.");
                var type = await _db.PropertyType.FirstOrDefaultAsync(t => t.Id == b.PropertyTypeId) ?? throw new MediaWorkflowException("Pick a property type.");
                if ((PurposeType)b.Purpose == PurposeType.Land != type.IsLand)
                    throw new MediaWorkflowException(type.IsLand ? "A land type only fits a land lead." : "Land leads need a land property type.");
                if (!await _db.Areas.AnyAsync(a => a.Id == b.AreaId)) throw new MediaWorkflowException("Pick an area.");
                campaign.QueryPurpose = (PurposeType)b.Purpose;
                campaign.QueryPropertyTypeId = b.PropertyTypeId;
                campaign.QueryAreaId = b.AreaId;
            }
            await _db.SaveChangesAsync();
            return new { campaign.Id, purpose = (int?)campaign.QueryPurpose, campaign.QueryPropertyTypeId, campaign.QueryAreaId };
        });

        public record LeadGoalBody(int Goal);

        /// Sets what this ad's lead form collects: 1 buyers (form queries -> lead), 2 owners who want to list a property (Owner Follow-up -> onboarding).
        /// Applies to forms filled from now on; existing queries and submissions stay where they are.
        [HttpPost("campaign/{campaignId:int}/lead-goal")]
        public Task<IActionResult> SetCampaignLeadGoal(int campaignId, [FromBody] LeadGoalBody b) => Run(async () =>
        {
            if (!await _permissions.HasAsync(User, AdQueryKeys.Assign, EPermissionType.Write))
                throw new MediaWorkflowException("You don't have permission to change what this ad collects.", 403);
            if (!Enum.IsDefined(typeof(ProBix.Entity.Media.AdLeadGoal), b.Goal)) throw new MediaWorkflowException("Pick buyers or owners.");
            var campaign = await _db.AdCampaigns.FirstOrDefaultAsync(c => c.Id == campaignId) ?? throw new MediaWorkflowException("Campaign not found.", 404);
            campaign.LeadGoal = (ProBix.Entity.Media.AdLeadGoal)b.Goal;
            await _db.SaveChangesAsync();
            return new { campaign.Id, leadGoal = (int)campaign.LeadGoal };
        });

        // ── Helpers ──────────────────────────────────────────────────────────────

        private Task<IActionResult> Write(int id, Func<Task<AdQuery>> action) => Run(async () =>
        {
            await action();
            return await DetailAsync(id);
        });

        /// Queries and leads grouped by phone (last 10 digits, so 01…, 8801… and +8801… are the same client).
        private sealed record SameClientIndex(Dictionary<string, List<int>> Queries, Dictionary<string, int> Leads, int[] RepeatQueryIds)
        {
            public static string? Key(string? phone)
            {
                var digits = new string((phone ?? "").Where(char.IsDigit).ToArray());
                return digits.Length >= 10 ? digits[^10..] : null;
            }

            public int CountFor(string? phone) => Key(phone) is { } k && Queries.TryGetValue(k, out var l) ? l.Count : 0;
            public int? LeadFor(string? phone) => Key(phone) is { } k && Leads.TryGetValue(k, out var id) ? id : null;
        }

        private async Task<SameClientIndex> LoadSameClientIndexAsync()
        {
            var rows = await _db.AdQueries.AsNoTracking().Where(x => x.Phone != null)
                .Select(x => new { x.Id, x.Phone, x.LeadId }).ToListAsync();
            var queries = new Dictionary<string, List<int>>();
            foreach (var r in rows)
            {
                var k = SameClientIndex.Key(r.Phone);
                if (k == null) continue;
                if (!queries.TryGetValue(k, out var list)) queries[k] = list = new List<int>();
                list.Add(r.Id);
            }

            var leadRows = await _db.Leads.AsNoTracking().Where(l => l.ClientInformation != null && l.ClientInformation.Phone != null)
                .Select(l => new { l.Id, l.ClientInformation!.Phone }).ToListAsync();
            var leads = new Dictionary<string, int>();
            foreach (var l in leadRows)
            {
                var k = SameClientIndex.Key(l.Phone);
                if (k != null && (!leads.TryGetValue(k, out var cur) || l.Id > cur)) leads[k] = l.Id;
            }

            // A query is a repeat when its client has other queries, or a lead that is not the one this query made.
            var repeat = rows.Where(r =>
            {
                var k = SameClientIndex.Key(r.Phone);
                if (k == null) return false;
                return queries[k].Count > 1 || (leads.TryGetValue(k, out var lead) && lead != r.LeadId);
            }).Select(r => r.Id).ToArray();
            return new SameClientIndex(queries, leads, repeat);
        }

        private Task<bool> CanSeeAllAsync() => _permissions.HasAsync(User, AdQueryKeys.ViewAll, EPermissionType.Write);

        private async Task<object> DetailAsync(int id)
        {
            var now = Now();
            var q = await _db.AdQueries.AsNoTracking().Include(x => x.AdCampaign).ThenInclude(c => c!.Product)
                        .Include(x => x.Activities).FirstOrDefaultAsync(x => x.Id == id)
                    ?? throw new MediaWorkflowException("Query not found.", 404);

            var userIds = (q.Activities ?? new List<AdQueryActivity>()).SelectMany(a => new[] { a.CreatedBy, a.AssigneeId ?? 0 })
                .Concat(new[] { q.AssigneeId ?? 0, q.SalesPersonId ?? 0 }).Where(i => i > 0);
            var names = await UserNamesAsync(userIds);

            Dictionary<string, string>? answers = null;
            if (!string.IsNullOrWhiteSpace(q.FormAnswers))
            {
                try { answers = JsonSerializer.Deserialize<Dictionary<string, string>>(q.FormAnswers); }
                catch (JsonException) { }
            }

            return new
            {
                q.Id, q.ClientName, q.Phone, q.Email, q.ReceivedAt, q.Status, q.Stage, q.DueAt, q.FirstContactAt, q.LastContactAt,
                q.ContactCount, q.LeadId, q.DuplicateOfQueryId, q.ClosedAt, q.Remarks, q.AdCampaignId, q.ProductId, q.MetaFormId, q.Source,
                campaign = q.AdCampaign?.Name,
                piCode = q.AdCampaign?.Product?.PropertyId
                    ?? (q.ProductId.HasValue ? await _db.ProductBasicInfo.AsNoTracking().Where(p => p.Id == q.ProductId).Select(p => p.PropertyId).FirstOrDefaultAsync() : null),
                isOverdue = q.Status == AdQueryStatus.Open && q.DueAt != null && q.DueAt < now,
                assignee = Ref(names, q.AssigneeId),
                salesPerson = Ref(names, q.SalesPersonId),
                answers = (answers ?? new()).Select(a => new { question = a.Key.Replace('_', ' '), answer = a.Value }),
                activities = (q.Activities ?? new List<AdQueryActivity>()).OrderByDescending(a => a.CreatedAt).Select(a => new
                {
                    a.Id, a.Kind, a.Note, a.NextFollowUpAt, a.CreatedAt,
                    by = Ref(names, a.CreatedBy),
                    assignee = Ref(names, a.AssigneeId),
                }),
            };
        }

        private record UserRefDto(int id, string name);

        private static UserRefDto? Ref(Dictionary<int, string> names, int? id) =>
            id.HasValue && names.TryGetValue(id.Value, out var n) ? new UserRefDto(id.Value, n) : null;

        private async Task<Dictionary<int, string>> UserNamesAsync(IEnumerable<int> ids)
        {
            var list = ids.Distinct().ToList();
            return await _db.Users.AsNoTracking().Where(u => list.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.Name);
        }

        private static long Now() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        private int CurrentUserId() =>
            int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : throw new MediaWorkflowException("Unauthorized User", 401);

        private async Task RequireReadAsync()
        {
            if (!await _permissions.HasAsync(User, AdQueryKeys.Work, EPermissionType.Read))
                throw new MediaWorkflowException("You don't have access to lead-form queries.", 403);
        }

        private async Task<IActionResult> Run<T>(Func<Task<T>> action)
        {
            try
            {
                return Ok(new { success = true, data = await action() });
            }
            catch (MediaWorkflowException ex)
            {
                return StatusCode(ex.StatusCode, new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ad query API failed");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
    }
}
