using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Lead;
using ProBix.Entity.Master;
using ProBix.Entity.Media;
using ProBix.Entity.Notification;
using ProBix.Entity.Product;
using ProBix.Entity.Submission;
using ProBix.Service.Media;
using ProBix.Service.Media.Meta;
using System.Security.Claims;
using System.Text.Json;
using LeadEntity = ProBix.Entity.Lead.Lead;

namespace ProBix.Service
{
    public static class AdQueryKeys
    {
        /// Work a query: call, note, classify, schedule, reopen.
        public const string Work = "ad_query";
        /// Choose / change who follows a query up.
        public const string Assign = "ad_query_assign";
        /// Turn a query into a lead and hand it to a sales person.
        public const string Convert = "ad_query_convert";
        /// Marks the people queries can be given to (Customer Care, QC): the auto-assign pool and the "assign to" list.
        public const string Receive = "ad_query_receive";
        /// Dashboard Query Follow-up: see everybody's follow-ups. Without it a user sees only their own.
        public const string ViewAll = "ad_query_view_all";
    }

    public record AdQueryCallInput(string? Note, long? NextFollowUpAt);

    /// What the AI assistant learned about a visitor. Phone must already be a normalized Bangladeshi mobile number.
    public record AiChatLeadInput(string ConversationKey, string Name, string Phone, string? Purpose, string? PropertyType, string? Area, string? Budget, string? Bedrooms, string? PropertyIds, string? Notes, string? Summary);

    /// A customer who wrote to the company WhatsApp number. WaId = digits with country code, as Meta sends it.
    public record WhatsAppChatLeadInput(string WaId, string? ProfileName, string? FirstMessage, long ReceivedAt);

    /// Lead-form queries: created when someone submits a Meta lead form, followed up by the call center within an
    /// office-time limit (Settings), then classified (junk / normal / prospect / high prospect) and, unless junk,
    /// converted into a CRM lead for a sales person. Errors are MediaWorkflowException (-> 4xx).
    public interface IAdQueryService
    {
        /// System path: a new form submission. Picks the follow-up person and starts the office-time clock.
        Task<AdQuery> CreateFromMetaAsync(MetaLead lead, AdCampaign? campaign, CancellationToken ct = default);
        /// System path: a buyer inquiry from the public website becomes a query for the call center.
        Task<AdQuery> CreateFromInquiryAsync(PropertyInquiry inquiry, int? productId, CancellationToken ct = default);
        /// System path: a visitor of the public AI assistant left a name + phone. Same follow-up rules as a website enquiry.
        Task<AdQuery> CreateFromAiChatAsync(AiChatLeadInput input, CancellationToken ct = default);
        /// System path: a customer messaged the WhatsApp number. One query per WhatsApp number: returns null when it already has one.
        /// notify = false skips the "new query" alert (used for importing old chats).
        Task<AdQuery?> CreateFromWhatsAppAsync(WhatsAppChatLeadInput input, bool notify = true, CancellationToken ct = default);
        /// Gives every stored WhatsApp chat that has a customer message and no query yet its query (silently). Returns how many were made.
        Task<int> ImportWhatsAppChatsAsync(CancellationToken ct = default);

        Task<AdQuery> LogCallAsync(ClaimsPrincipal actor, int id, AdQueryCallInput input);
        Task<AdQuery> NoteAsync(ClaimsPrincipal actor, int id, string note);
        Task<AdQuery> ScheduleAsync(ClaimsPrincipal actor, int id, long nextFollowUpAt, string? note);
        Task<AdQuery> ClassifyAsync(ClaimsPrincipal actor, int id, AdQueryStage stage, string? note);
        Task<AdQuery> MarkJunkAsync(ClaimsPrincipal actor, int id, string reason);
        Task<AdQuery> ReopenAsync(ClaimsPrincipal actor, int id);
        /// Closes an open query as a duplicate of the earlier query / existing lead with the same phone (for queries that arrived before duplicates were detected automatically).
        Task<AdQuery> MarkDuplicateAsync(ClaimsPrincipal actor, int id);
        Task<AdQuery> AssignAsync(ClaimsPrincipal actor, int id, int assigneeId);
        /// Hands several queries to one person. Queries that person already follows up are skipped. Returns how many moved.
        Task<int> AssignManyAsync(ClaimsPrincipal actor, IReadOnlyCollection<int> ids, int assigneeId);
        Task<AdQuery> ConvertAsync(ClaimsPrincipal actor, int id, int salesPersonId, string? note);

        /// Alerts the follow-up person (once per deadline) about queries whose deadline has passed.
        Task<int> NotifyOverdueAsync(CancellationToken ct = default);
    }

    public class AdQueryService : IAdQueryService
    {
        public const string FacebookAdSourceName = "Facebook Ad";
        public const string WebsiteSourceName = "Website";
        private const string QueryLink = "/lead/queries";

        private static readonly string[] NameFields = { "full_name", "name" };

        private readonly AppDbContext _db;
        private readonly IMenuPermissionChecker _permissions;
        private readonly IMediaActorResolver _actors;
        private readonly INotificationService _notifications;
        private readonly ILeadFollowUpSlaService _sla;
        private readonly IWhatsAppNotificationService _whatsApp;
        private readonly ILogger<AdQueryService> _logger;

        public AdQueryService(AppDbContext db, IMenuPermissionChecker permissions, IMediaActorResolver actors,
            INotificationService notifications, ILeadFollowUpSlaService sla, IWhatsAppNotificationService whatsApp,
            ILogger<AdQueryService> logger)
        {
            _db = db;
            _permissions = permissions;
            _actors = actors;
            _notifications = notifications;
            _sla = sla;
            _whatsApp = whatsApp;
            _logger = logger;
        }

        // ── Intake ───────────────────────────────────────────────────────────────

        public async Task<AdQuery> CreateFromMetaAsync(MetaLead lead, AdCampaign? campaign, CancellationToken ct = default)
        {
            var phone = PhoneNumberHelper.ToBangladeshiLocal(First(lead.Fields, new[] { "phone_number", "phone" }));
            // Same phone as an earlier lead or live query (any campaign): keep the record, but closed and linked.
            // If every earlier query was junked, the new one stays open and is only tagged: the earlier verdict may have been wrong.
            var match = await FindDuplicateAsync(phone, null, ct);
            var duplicate = match is { OnlyJunk: false } ? match : null;
            var junkRepeat = match is { OnlyJunk: true } ? match : null;
            var assignee = duplicate == null ? await PickAssigneeAsync(campaign, ct) : null;
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            var query = new AdQuery
            {
                MetaLeadgenId = lead.Id,
                MetaAdId = Truncate(lead.AdId, 50),
                MetaFormId = Truncate(lead.FormId, 50),
                AdCampaignId = campaign?.Id,
                ProductId = campaign?.ProductId,
                ClientName = Truncate(FullName(lead.Fields) ?? phone ?? "Unknown", 200)!,
                Phone = phone,
                Email = Truncate(First(lead.Fields, new[] { "email" }), 100),
                FormAnswers = JsonSerializer.Serialize(lead.Fields),
                ReceivedAt = lead.CreatedAt ?? now,
                AssigneeId = assignee,
                AssignedAt = assignee.HasValue ? now : null,
                DueAt = duplicate == null ? await OfficeDueAsync() : null,
            };
            if (duplicate != null)
            {
                query.Status = AdQueryStatus.Duplicate;
                query.LeadId = duplicate.LeadId;
                query.DuplicateOfQueryId = duplicate.QueryId;
                query.ClosedAt = now;
            }
            query.Activities = new List<AdQueryActivity>
            {
                new() { Kind = AdQueryActivityKind.Received, Note = campaign != null ? $"From “{campaign.Name}”" : "From a Facebook lead ad" },
            };
            if (duplicate != null)
                query.Activities.Add(new() { Kind = AdQueryActivityKind.Duplicate, Note = Truncate(DuplicateNote(duplicate), 1000) });
            if (junkRepeat != null)
                query.Activities.Add(new() { Kind = AdQueryActivityKind.Note, Note = $"Repeat client: query #{junkRepeat.QueryId} from this phone was marked junk. Call again." });
            if (assignee.HasValue) query.Activities.Add(new() { Kind = AdQueryActivityKind.Assigned, AssigneeId = assignee, Note = "Assigned automatically" });

            _db.AdQueries.Add(query);
            await _db.SaveChangesAsync(ct);

            // Auto-schedule: record the first follow-up deadline as a "Scheduled" activity so
            // the query immediately appears in the follow-up panel with a due time.
            if (query.DueAt.HasValue)
            {
                try
                {
                    var scheduleActivity = new AdQueryActivity
                    {
                        QueryId = query.Id,
                        Kind = AdQueryActivityKind.Scheduled,
                        NextFollowUpAt = query.DueAt,
                        Note = "Auto-scheduled on arrival",
                        CreatedBy = query.AssigneeId ?? 0,
                        CreatedAt = query.ReceivedAt
                    };
                    _db.AdQueryActivities.Add(scheduleActivity);
                    await _db.SaveChangesAsync(ct);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Auto-scheduling follow-up for ad query {Id} failed.", query.Id);
                }
            }

            if (duplicate != null)
            {
                // Nobody has to call a duplicate: only tell whoever already owns this client.
                try
                {
                    if (duplicate.NotifyUserIds.Length > 0)
                        await _notifications.NotifyUsersAsync(duplicate.NotifyUserIds, ENotificationType.AdQueryReceived,
                            "Client submitted again", $"{query.ClientName}{(phone != null ? $" ({phone})" : "")} — {DuplicateNote(duplicate)}",
                            $"{QueryLink}?id={query.Id}", query.Id);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Notifying about duplicate ad query {Id} failed.", query.Id);
                }
                return query;
            }

            try
            {
                var who = assignee.HasValue ? new[] { assignee.Value } : (await _actors.GetWritersAsync(AdQueryKeys.Receive)).ToArray();
                await _notifications.NotifyUsersAsync(who, ENotificationType.AdQueryReceived,
                    junkRepeat != null ? "New lead-form query (repeat client)" : "New lead-form query",
                    $"{query.ClientName}{(phone != null ? $" ({phone})" : "")} — {(junkRepeat != null ? "earlier query was junk; " : "")}call within the follow-up limit.",
                    $"{QueryLink}?id={query.Id}", query.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Notifying about ad query {Id} failed.", query.Id);
            }
            return query;
        }


        /// System path: a buyer inquiry from a public property page. Same follow-up rules as a Meta form query (duplicate check,
        /// auto-assign to the call center, office-time deadline), but the source is the website and the property comes from the inquiry.
        public async Task<AdQuery> CreateFromInquiryAsync(PropertyInquiry inquiry, int? productId, CancellationToken ct = default)
        {
            var existing = await _db.AdQueries.FirstOrDefaultAsync(q => q.PropertyInquiryId == inquiry.Id, ct);
            if (existing != null) return existing;

            var phone = PhoneNumberHelper.ToBangladeshiLocal(inquiry.Phone);
            var match = await FindDuplicateAsync(phone, null, ct);
            var duplicate = match is { OnlyJunk: false } ? match : null;
            var junkRepeat = match is { OnlyJunk: true } ? match : null;
            var assignee = duplicate == null ? await PickAssigneeAsync(null, ct) : null;
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            var answers = new Dictionary<string, string>
            {
                ["request_type"] = InquiryKindLabel(inquiry.Kind),
                ["property_id"] = inquiry.PropertyId,
            };
            if (!string.IsNullOrWhiteSpace(inquiry.PropertyTitle)) answers["property"] = inquiry.PropertyTitle!;
            if (!string.IsNullOrWhiteSpace(inquiry.PreferredTime)) answers["preferred_time"] = inquiry.PreferredTime!;
            if (!string.IsNullOrWhiteSpace(inquiry.Message)) answers["message"] = inquiry.Message!;

            var query = new AdQuery
            {
                Source = AdQuerySource.Website,
                PropertyInquiryId = inquiry.Id,
                MetaLeadgenId = Truncate("WEB-" + inquiry.Code, 50)!,
                ProductId = productId,
                ClientName = Truncate(inquiry.Name, 200)!,
                Phone = phone ?? inquiry.Phone,
                FormAnswers = JsonSerializer.Serialize(answers),
                ReceivedAt = now,
                AssigneeId = assignee,
                AssignedAt = assignee.HasValue ? now : null,
                DueAt = duplicate == null ? await OfficeDueAsync() : null,
            };
            if (duplicate != null)
            {
                query.Status = AdQueryStatus.Duplicate;
                query.LeadId = duplicate.LeadId;
                query.DuplicateOfQueryId = duplicate.QueryId;
                query.ClosedAt = now;
            }
            query.Activities = new List<AdQueryActivity>
            {
                new() { Kind = AdQueryActivityKind.Received, Note = Truncate($"Website: {InquiryKindLabel(inquiry.Kind)} for {inquiry.PropertyId}", 1000) },
            };
            if (duplicate != null)
                query.Activities.Add(new() { Kind = AdQueryActivityKind.Duplicate, Note = Truncate(DuplicateNote(duplicate), 1000) });
            if (junkRepeat != null)
                query.Activities.Add(new() { Kind = AdQueryActivityKind.Note, Note = $"Repeat client: query #{junkRepeat.QueryId} from this phone was marked junk. Call again." });
            if (assignee.HasValue) query.Activities.Add(new() { Kind = AdQueryActivityKind.Assigned, AssigneeId = assignee, Note = "Assigned automatically" });

            _db.AdQueries.Add(query);
            await _db.SaveChangesAsync(ct);

            if (query.DueAt.HasValue)
            {
                try
                {
                    _db.AdQueryActivities.Add(new AdQueryActivity
                    {
                        QueryId = query.Id, Kind = AdQueryActivityKind.Scheduled, NextFollowUpAt = query.DueAt,
                        Note = "Auto-scheduled on arrival", CreatedBy = query.AssigneeId ?? 0, CreatedAt = query.ReceivedAt,
                    });
                    await _db.SaveChangesAsync(ct);
                }
                catch (Exception ex) { _logger.LogError(ex, "Auto-scheduling follow-up for website query {Id} failed.", query.Id); }
            }

            try
            {
                if (duplicate != null)
                {
                    if (duplicate.NotifyUserIds.Length > 0)
                        await _notifications.NotifyUsersAsync(duplicate.NotifyUserIds, ENotificationType.AdQueryReceived,
                            "Client enquired again", $"{query.ClientName} ({query.Phone}) asked about {inquiry.PropertyId} — {DuplicateNote(duplicate)}",
                            $"{QueryLink}?id={query.Id}", query.Id);
                }
                else
                {
                    var who = assignee.HasValue ? new[] { assignee.Value } : (await _actors.GetWritersAsync(AdQueryKeys.Receive)).ToArray();
                    await _notifications.NotifyUsersAsync(who, ENotificationType.AdQueryReceived,
                        "New website enquiry",
                        $"{query.ClientName} ({query.Phone}) — {InquiryKindLabel(inquiry.Kind)} for {inquiry.PropertyId}. Call within the follow-up limit.",
                        $"{QueryLink}?id={query.Id}", query.Id);
                }
            }
            catch (Exception ex) { _logger.LogError(ex, "Notifying about website query {Id} failed.", query.Id); }
            return query;
        }

        /// System path: the public AI assistant collected a name + phone. Same follow-up rules as a website enquiry (duplicate check,
        /// auto-assign to the call center, office-time deadline). One query per chat: calling again returns the existing one.
        public async Task<AdQuery> CreateFromAiChatAsync(AiChatLeadInput input, CancellationToken ct = default)
        {
            var key = Truncate("AI-" + input.ConversationKey, 50)!;
            var existing = await _db.AdQueries.FirstOrDefaultAsync(q => q.MetaLeadgenId == key, ct);
            if (existing != null) return existing;

            var phone = PhoneNumberHelper.ToBangladeshiLocal(input.Phone) ?? input.Phone;
            var match = await FindDuplicateAsync(phone, null, ct);
            var duplicate = match is { OnlyJunk: false } ? match : null;
            var junkRepeat = match is { OnlyJunk: true } ? match : null;
            var assignee = duplicate == null ? await PickAssigneeAsync(null, ct) : null;
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            var answers = new Dictionary<string, string> { ["request_type"] = "AI assistant chat" };
            void Add(string k, string? v) { if (!string.IsNullOrWhiteSpace(v)) answers[k] = Truncate(v, 500)!; }
            Add("looking_to", input.Purpose);
            Add("property_type", input.PropertyType);
            Add("area", input.Area);
            Add("budget", input.Budget);
            Add("bedrooms", input.Bedrooms);
            Add("interested_in", input.PropertyIds);
            Add("notes", input.Notes);
            Add("chat_summary", input.Summary);

            var query = new AdQuery
            {
                Source = AdQuerySource.Website,
                MetaLeadgenId = key,
                ClientName = Truncate(input.Name, 200)!,
                Phone = phone,
                FormAnswers = JsonSerializer.Serialize(answers),
                ReceivedAt = now,
                AssigneeId = assignee,
                AssignedAt = assignee.HasValue ? now : null,
                DueAt = duplicate == null ? await OfficeDueAsync() : null,
            };
            if (duplicate != null)
            {
                query.Status = AdQueryStatus.Duplicate;
                query.LeadId = duplicate.LeadId;
                query.DuplicateOfQueryId = duplicate.QueryId;
                query.ClosedAt = now;
            }
            query.Activities = new List<AdQueryActivity>
            {
                new() { Kind = AdQueryActivityKind.Received, Note = Truncate("Website AI assistant: the visitor shared their number in a chat.", 1000) },
            };
            if (duplicate != null)
                query.Activities.Add(new() { Kind = AdQueryActivityKind.Duplicate, Note = Truncate(DuplicateNote(duplicate), 1000) });
            if (junkRepeat != null)
                query.Activities.Add(new() { Kind = AdQueryActivityKind.Note, Note = $"Repeat client: query #{junkRepeat.QueryId} from this phone was marked junk. Call again." });
            if (assignee.HasValue) query.Activities.Add(new() { Kind = AdQueryActivityKind.Assigned, AssigneeId = assignee, Note = "Assigned automatically" });

            _db.AdQueries.Add(query);
            await _db.SaveChangesAsync(ct);

            if (query.DueAt.HasValue)
            {
                try
                {
                    _db.AdQueryActivities.Add(new AdQueryActivity
                    {
                        QueryId = query.Id, Kind = AdQueryActivityKind.Scheduled, NextFollowUpAt = query.DueAt,
                        Note = "Auto-scheduled on arrival", CreatedBy = query.AssigneeId ?? 0, CreatedAt = query.ReceivedAt,
                    });
                    await _db.SaveChangesAsync(ct);
                }
                catch (Exception ex) { _logger.LogError(ex, "Auto-scheduling follow-up for AI chat query {Id} failed.", query.Id); }
            }

            try
            {
                if (duplicate != null)
                {
                    if (duplicate.NotifyUserIds.Length > 0)
                        await _notifications.NotifyUsersAsync(duplicate.NotifyUserIds, ENotificationType.AdQueryReceived,
                            "Client chatted again", $"{query.ClientName} ({query.Phone}) used the AI assistant — {DuplicateNote(duplicate)}",
                            $"{QueryLink}?id={query.Id}", query.Id);
                }
                else
                {
                    var who = assignee.HasValue ? new[] { assignee.Value } : (await _actors.GetWritersAsync(AdQueryKeys.Receive)).ToArray();
                    await _notifications.NotifyUsersAsync(who, ENotificationType.AdQueryReceived,
                        "New AI assistant lead",
                        $"{query.ClientName} ({query.Phone}) shared their number in the website AI chat. Call within the follow-up limit.",
                        $"{QueryLink}?id={query.Id}", query.Id);
                }
            }
            catch (Exception ex) { _logger.LogError(ex, "Notifying about AI chat query {Id} failed.", query.Id); }
            return query;
        }

        private static string WhatsAppKey(string waId) => Truncate("WA-" + waId, 50)!;

        /// System path: a customer wrote to the company WhatsApp number. Same follow-up rules as a website enquiry (duplicate check,
        /// auto-assign to the call center, office-time deadline); source Website. One query per WhatsApp number (key "WA-" + wa_id).
        public async Task<AdQuery?> CreateFromWhatsAppAsync(WhatsAppChatLeadInput input, bool notify = true, CancellationToken ct = default)
        {
            var waId = new string((input.WaId ?? "").Where(char.IsDigit).ToArray());
            if (waId.Length == 0) return null;
            var key = WhatsAppKey(waId);
            if (await _db.AdQueries.AnyAsync(q => q.MetaLeadgenId == key, ct)) return null;

            // Bangladeshi numbers are stored the local way (01XXXXXXXXX) like every other query; foreign ones keep the + form.
            // wa_id always carries the country code, so only "880..." is Bangladeshi (the helper would also take e.g. a Singapore number).
            var phone = (waId.StartsWith("880") ? PhoneNumberHelper.ToBangladeshiLocal(waId) : null) ?? "+" + waId;
            var match = await FindDuplicateAsync(phone, null, ct);
            var duplicate = match is { OnlyJunk: false } ? match : null;
            var junkRepeat = match is { OnlyJunk: true } ? match : null;
            var assignee = duplicate == null ? await PickAssigneeAsync(null, ct) : null;
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            var answers = new Dictionary<string, string> { ["request_type"] = "WhatsApp chat", ["whatsapp"] = "+" + waId };
            if (!string.IsNullOrWhiteSpace(input.FirstMessage)) answers["message"] = Truncate(input.FirstMessage.Trim(), 500)!;

            var query = new AdQuery
            {
                Source = AdQuerySource.Website,
                MetaLeadgenId = key,
                ClientName = Truncate(string.IsNullOrWhiteSpace(input.ProfileName) ? phone : input.ProfileName.Trim(), 200)!,
                Phone = phone,
                FormAnswers = JsonSerializer.Serialize(answers),
                ReceivedAt = input.ReceivedAt > 0 ? input.ReceivedAt : now,
                AssigneeId = assignee,
                AssignedAt = assignee.HasValue ? now : null,
                DueAt = duplicate == null ? await OfficeDueAsync() : null,
            };
            if (duplicate != null)
            {
                query.Status = AdQueryStatus.Duplicate;
                query.LeadId = duplicate.LeadId;
                query.DuplicateOfQueryId = duplicate.QueryId;
                query.ClosedAt = now;
            }
            query.Activities = new List<AdQueryActivity>
            {
                new() { Kind = AdQueryActivityKind.Received, Note = "WhatsApp: the client messaged the company WhatsApp number. See the chat in WhatsApp Inbox." },
            };
            if (duplicate != null)
                query.Activities.Add(new() { Kind = AdQueryActivityKind.Duplicate, Note = Truncate(DuplicateNote(duplicate), 1000) });
            if (junkRepeat != null)
                query.Activities.Add(new() { Kind = AdQueryActivityKind.Note, Note = $"Repeat client: query #{junkRepeat.QueryId} from this phone was marked junk. Call again." });
            if (assignee.HasValue) query.Activities.Add(new() { Kind = AdQueryActivityKind.Assigned, AssigneeId = assignee, Note = "Assigned automatically" });

            _db.AdQueries.Add(query);
            await _db.SaveChangesAsync(ct);

            if (query.DueAt.HasValue)
            {
                try
                {
                    _db.AdQueryActivities.Add(new AdQueryActivity
                    {
                        QueryId = query.Id, Kind = AdQueryActivityKind.Scheduled, NextFollowUpAt = query.DueAt,
                        Note = "Auto-scheduled on arrival", CreatedBy = query.AssigneeId ?? 0, CreatedAt = now,
                    });
                    await _db.SaveChangesAsync(ct);
                }
                catch (Exception ex) { _logger.LogError(ex, "Auto-scheduling follow-up for WhatsApp query {Id} failed.", query.Id); }
            }

            if (!notify) return query;
            try
            {
                if (duplicate != null)
                {
                    if (duplicate.NotifyUserIds.Length > 0)
                        await _notifications.NotifyUsersAsync(duplicate.NotifyUserIds, ENotificationType.AdQueryReceived,
                            "Client messaged on WhatsApp", $"{query.ClientName} ({query.Phone}) wrote on WhatsApp — {DuplicateNote(duplicate)}",
                            $"{QueryLink}?id={query.Id}", query.Id);
                }
                else
                {
                    var who = assignee.HasValue ? new[] { assignee.Value } : (await _actors.GetWritersAsync(AdQueryKeys.Receive)).ToArray();
                    await _notifications.NotifyUsersAsync(who, ENotificationType.AdQueryReceived,
                        "New WhatsApp query",
                        $"{query.ClientName} ({query.Phone}) messaged on WhatsApp. Call within the follow-up limit.",
                        $"{QueryLink}?id={query.Id}", query.Id);
                }
            }
            catch (Exception ex) { _logger.LogError(ex, "Notifying about WhatsApp query {Id} failed.", query.Id); }
            return query;
        }

        public async Task<int> ImportWhatsAppChatsAsync(CancellationToken ct = default)
        {
            var have = (await _db.AdQueries.AsNoTracking().Where(q => q.MetaLeadgenId.StartsWith("WA-"))
                .Select(q => q.MetaLeadgenId).ToListAsync(ct)).ToHashSet();
            var chats = await _db.WhatsAppConversations.AsNoTracking()
                .Where(c => c.Channel == ProBix.Entity.Messaging.WhatsAppChannel.WhatsApp && c.LastInboundAt != null)
                .OrderBy(c => c.Id)
                .Select(c => new { c.Id, c.WaId, c.ProfileName })
                .ToListAsync(ct);

            var made = 0;
            foreach (var c in chats)
            {
                if (have.Contains(WhatsAppKey(new string(c.WaId.Where(char.IsDigit).ToArray())))) continue;
                var first = await _db.WhatsAppMessages.AsNoTracking()
                    .Where(m => m.ConversationId == c.Id && m.Direction == ProBix.Entity.Messaging.WhatsAppDirection.Inbound)
                    .OrderBy(m => m.SentAt).Select(m => new { m.Body, m.SentAt }).FirstOrDefaultAsync(ct);
                if (first == null) continue;
                try
                {
                    if (await CreateFromWhatsAppAsync(new WhatsAppChatLeadInput(c.WaId, c.ProfileName, first.Body, first.SentAt), notify: false, ct) != null)
                        made++;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Importing WhatsApp chat {Id} into Form Queries failed.", c.Id);
                    _db.ChangeTracker.Clear();
                }
            }
            return made;
        }

        private static string InquiryKindLabel(EInquiryKind kind) => kind switch
        {
            EInquiryKind.Callback => "Call me back",
            EInquiryKind.SiteVisit => "Site visit",
            EInquiryKind.PriceDetails => "Price details",
            _ => "Message",
        };

        /// Keeps the website inbox in step with what the call center decided (best effort, never blocks the query).
        private async Task SyncInquiryAsync(AdQuery query, EInquiryStatus status)
        {
            if (query.PropertyInquiryId == null) return;
            var inquiry = await _db.PropertyInquiries.FirstOrDefaultAsync(i => i.Id == query.PropertyInquiryId);
            if (inquiry == null) return;
            inquiry.Status = status;
            inquiry.ContactedAt ??= DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        }
        /// Among the campaign's configured follow-up people (else every call-center writer), the one with the fewest open queries.
        private async Task<int?> PickAssigneeAsync(AdCampaign? campaign, CancellationToken ct)
        {
            var writers = await _actors.GetWritersAsync(AdQueryKeys.Receive);
            if (writers.Count == 0) return null;

            var configured = new List<int>(campaign?.QueryAssigneeIds ?? new List<int>());
            if (configured.Count == 0 && campaign?.QueryAssigneeId is int legacy) configured.Add(legacy);
            var chosen = writers.Where(configured.Contains).ToList();
            if (chosen.Count > 0) writers = chosen;

            var load = await _db.AdQueries.Where(q => q.Status == AdQueryStatus.Open && q.AssigneeId != null && writers.Contains(q.AssigneeId.Value))
                .GroupBy(q => q.AssigneeId!.Value).Select(g => new { Id = g.Key, Count = g.Count() }).ToListAsync(ct);
            return writers.OrderBy(w => load.FirstOrDefault(l => l.Id == w)?.Count ?? 0).ThenBy(w => w).First();
        }

        // ── Call-center actions ──────────────────────────────────────────────────

        public async Task<AdQuery> LogCallAsync(ClaimsPrincipal actor, int id, AdQueryCallInput input)
        {
            await RequireAsync(actor, AdQueryKeys.Work);
            var query = await LoadOpenAsync(actor, id);
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            query.ContactCount++;
            query.FirstContactAt ??= now;
            query.LastContactAt = now;
            // A call is the follow-up. With a next time it becomes the new deadline; without one the call stands on its own:
            // contacted, nothing pending, so the query is no longer "due" and can't turn overdue until someone schedules again.
            if (input.NextFollowUpAt.HasValue)
                await SetNextDeadlineAsync(query, input.NextFollowUpAt);
            else
            {
                query.DueAt = null;
                query.OverdueNotified = false;
            }
            Log(query, AdQueryActivityKind.Call, input.Note, input.NextFollowUpAt);
            await _db.SaveChangesAsync();
            return query;
        }

        public async Task<AdQuery> NoteAsync(ClaimsPrincipal actor, int id, string note)
        {
            await RequireAsync(actor, AdQueryKeys.Work);
            if (string.IsNullOrWhiteSpace(note)) throw new MediaWorkflowException("Write a note.");
            var query = await LoadAsync(actor, id);
            Log(query, AdQueryActivityKind.Note, note, null);
            await _db.SaveChangesAsync();
            return query;
        }

        public async Task<AdQuery> ScheduleAsync(ClaimsPrincipal actor, int id, long nextFollowUpAt, string? note)
        {
            await RequireAsync(actor, AdQueryKeys.Work);
            var query = await LoadOpenAsync(actor, id);
            if (nextFollowUpAt <= DateTimeOffset.UtcNow.ToUnixTimeMilliseconds())
                throw new MediaWorkflowException("Pick a time in the future.");
            await SetNextDeadlineAsync(query, nextFollowUpAt);
            Log(query, AdQueryActivityKind.Scheduled, note, nextFollowUpAt);
            await _db.SaveChangesAsync();
            return query;
        }

        public async Task<AdQuery> ClassifyAsync(ClaimsPrincipal actor, int id, AdQueryStage stage, string? note)
        {
            await RequireAsync(actor, AdQueryKeys.Work);
            var query = await LoadOpenAsync(actor, id);
            query.Stage = stage;
            Log(query, AdQueryActivityKind.Classified, string.IsNullOrWhiteSpace(note) ? stage.ToString() : $"{stage}: {note}", null);
            await _db.SaveChangesAsync();
            return query;
        }

        public async Task<AdQuery> MarkJunkAsync(ClaimsPrincipal actor, int id, string reason)
        {
            await RequireAsync(actor, AdQueryKeys.Work);
            if (string.IsNullOrWhiteSpace(reason)) throw new MediaWorkflowException("Say why it is junk.");
            var query = await LoadOpenAsync(actor, id);
            query.Status = AdQueryStatus.Junk;
            query.ClosedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            query.DueAt = null;
            LogAutoCall(query, "Marked as junk");
            await SyncInquiryAsync(query, EInquiryStatus.Spam);
            Log(query, AdQueryActivityKind.Junk, reason, null);
            await _db.SaveChangesAsync();
            return query;
        }

        public async Task<AdQuery> ReopenAsync(ClaimsPrincipal actor, int id)
        {
            await RequireAsync(actor, AdQueryKeys.Work);
            var query = await LoadAsync(actor, id);
            if (query.Status != AdQueryStatus.Junk)
                throw new MediaWorkflowException("Only a junk query can be reopened.", 409);
            query.Status = AdQueryStatus.Open;
            query.ClosedAt = null;
            query.OverdueNotified = false;
            query.DueAt = await OfficeDueAsync();
            Log(query, AdQueryActivityKind.Reopened, null, null);
            await _db.SaveChangesAsync();
            return query;
        }

        public async Task<AdQuery> AssignAsync(ClaimsPrincipal actor, int id, int assigneeId)
        {
            await RequireAsync(actor, AdQueryKeys.Assign);
            var query = await LoadAsync(actor, id);
            if (!await _actors.IsWriterAsync(assigneeId, AdQueryKeys.Receive))
                throw new MediaWorkflowException("That person has no access to lead-form queries.");

            query.AssigneeId = assigneeId;
            query.AssignedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            if (query.Status == AdQueryStatus.Open)
            {
                query.DueAt = await OfficeDueAsync();
                query.OverdueNotified = false;
            }
            Log(query, AdQueryActivityKind.Assigned, null, null, assigneeId);
            await _db.SaveChangesAsync();

            await _notifications.NotifyUserAsync(assigneeId, ENotificationType.AdQueryReceived, "Query assigned to you",
                $"{query.ClientName}{(query.Phone != null ? $" ({query.Phone})" : "")}", $"{QueryLink}?id={query.Id}", query.Id);
            return query;
        }

        public async Task<int> AssignManyAsync(ClaimsPrincipal actor, IReadOnlyCollection<int> ids, int assigneeId)
        {
            await RequireAsync(actor, AdQueryKeys.Assign);
            if (ids.Count == 0) throw new MediaWorkflowException("Pick at least one query.");
            if (!await _actors.IsWriterAsync(assigneeId, AdQueryKeys.Receive))
                throw new MediaWorkflowException("That person has no access to lead-form queries.");

            var moveIds = await _db.AdQueries.AsNoTracking()
                .Where(q => ids.Contains(q.Id) && q.AssigneeId != assigneeId).Select(q => q.Id).ToListAsync();
            foreach (var id in moveIds) await AssignAsync(actor, id, assigneeId);
            return moveIds.Count;
        }

        // ── Conversion ───────────────────────────────────────────────────────────

        /// Query -> CRM lead (same records as adding a lead by hand), the caller's stage becomes the lead's stage, then the
        /// sales person gets it with the usual auto follow-up and office-time deadline.
        public async Task<AdQuery> ConvertAsync(ClaimsPrincipal actor, int id, int salesPersonId, string? note)
        {
            await RequireAsync(actor, AdQueryKeys.Convert);
            var query = await LoadOpenAsync(actor, id);
            if (string.IsNullOrWhiteSpace(query.Phone))
                throw new MediaWorkflowException("This query has no phone number, so it can't become a lead.");

            // One client, one lead: if this phone already has a lead, link the query to it instead of making a second one.
            var existing = await FindDuplicateAsync(query.Phone, query.Id);
            if (existing?.LeadId != null)
            {
                ApplyDuplicate(query, existing);
                await _db.SaveChangesAsync();
                throw new MediaWorkflowException($"Lead #{existing.LeadId} already exists for this client, so no new lead was made. This query is now marked as a duplicate of it.", 409);
            }
            if (!await _db.Users.AnyAsync(u => u.Id == salesPersonId && u.IsActive != false))
                throw new MediaWorkflowException("Pick a sales person.");

            var campaign = query.AdCampaignId.HasValue ? await _db.AdCampaigns.Include(c => c.Product).FirstOrDefaultAsync(c => c.Id == query.AdCampaignId) : null;
            var product = campaign?.Product;
            if (product == null && query.ProductId.HasValue)
                product = await _db.ProductBasicInfo.FirstOrDefaultAsync(p => p.Id == query.ProductId);
            var isWebsite = query.Source == AdQuerySource.Website;
            var requirement = await BuildRequirementAsync(product, campaign, query);
            var sourceId = isWebsite ? await LeadSourceIdAsync(WebsiteSourceName) : await LeadSourceIdAsync(FacebookAdSourceName);
            var client = await FindClientAsync(query.Phone) ?? new ClientInformation { FullName = query.ClientName, Phone = query.Phone, Email = query.Email };
            if (client.Id == 0) _db.ClientInformation.Add(client);

            var lead = new LeadEntity
            {
                ClientInformation = client,
                ClientRequirment = requirement,
                ClientType = ClientType.Individual,
                SourceId = sourceId,
                Comment = string.IsNullOrWhiteSpace(note) ? (isWebsite ? $"Website enquiry — {product?.PropertyId ?? "property page"}" : BuildComment(campaign)) : note.Trim(),
                AdCampaignId = query.AdCampaignId,
                MetaAdId = query.MetaAdId,
            };
            _db.ClientRequirments.Add(requirement);
            _db.Leads.Add(lead);
            _db.LeadActivities.Add(new LeadActivity { Lead = lead, Status = LeadActivityStatus.LeadEntry, ActivityAt = query.ReceivedAt, Remarks = isWebsite ? "Website enquiry" : "Facebook lead ad" });
            if (query.Stage == AdQueryStage.Prospect)
                _db.LeadActivities.Add(new LeadActivity { Lead = lead, Status = LeadActivityStatus.Prospect, Remarks = note ?? "Qualified by the call center" });
            else if (query.Stage == AdQueryStage.HighProspect)
                _db.LeadActivities.Add(new LeadActivity { Lead = lead, Status = LeadActivityStatus.HighProspect, Remarks = note ?? "Qualified by the call center" });
            _db.LeadActivities.Add(new LeadActivity { Lead = lead, Status = LeadActivityStatus.Assign, AssignTo = salesPersonId, Remarks = note });

            query.Status = AdQueryStatus.Converted;
            query.SalesPersonId = salesPersonId;
            query.ClosedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            query.DueAt = null;
            LogAutoCall(query, "Made a lead");
            await SyncInquiryAsync(query, EInquiryStatus.Qualified);
            await _db.SaveChangesAsync();

            query.LeadId = lead.Id;
            Log(query, AdQueryActivityKind.Converted, note, null, salesPersonId);
            await _db.SaveChangesAsync();

            // The seller's follow-up clock starts now, like a manual assignment.
            try
            {
                var dueAt = await _sla.GetDueAtAsync();
                await _sla.StartAsync(new[] { lead.Id }, salesPersonId, dueAt);
                _db.LeadFollowUp.Add(new LeadFollowUp
                {
                    LeadId = lead.Id,
                    FollowUpType = FollowUpType.Call,
                    FollowUpDate = dueAt,
                    IsAutoCreated = true,
                    CreatedBy = salesPersonId,
                });
                await _db.SaveChangesAsync();
                await _notifications.NotifyUserAsync(salesPersonId, ENotificationType.LeadAssigned, "New lead assigned to you",
                    $"{query.ClientName} came from {(isWebsite ? "a website enquiry" : "a Facebook lead form")} ({query.Stage?.ToString() ?? "new"}).",
                    $"/lead/follow-up?search={lead.Id}&status=0&purpose={(int)requirement.Purpose}", lead.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Starting the follow-up clock for lead {LeadId} (from query {QueryId}) failed.", lead.Id, query.Id);
            }

            // Same WhatsApp the seller gets when a lead is assigned by hand (LeadController.AssignLead).
            // The service swallows its own errors, so a WhatsApp outage never fails the conversion.
            var assignerName = int.TryParse(actor.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var actorId)
                ? await _db.Users.AsNoTracking().Where(u => u.Id == actorId).Select(u => u.Name).FirstOrDefaultAsync()
                : null;
            await _whatsApp.NotifyLeadAssignedAsync(salesPersonId, new[] { lead.Id }, assignerName);
            return query;
        }

        public async Task<AdQuery> MarkDuplicateAsync(ClaimsPrincipal actor, int id)
        {
            await RequireAsync(actor, AdQueryKeys.Work);
            var query = await LoadOpenAsync(actor, id);
            var match = await FindDuplicateAsync(query.Phone, query.Id)
                ?? throw new MediaWorkflowException("No other query or lead has this phone number.", 409);
            // Without a lead, only an EARLIER query makes this one the repeat; the first query from a client is the original.
            if (match.LeadId == null && (match.QueryId ?? int.MaxValue) > query.Id)
                throw new MediaWorkflowException("This is the first query from this client, so it is not a duplicate.", 409);
            ApplyDuplicate(query, match);
            await _db.SaveChangesAsync();
            return query;
        }

        /// Closes the query as a duplicate, linked to the lead and the earlier query it repeats.
        private void ApplyDuplicate(AdQuery query, DuplicateMatch match)
        {
            query.Status = AdQueryStatus.Duplicate;
            query.LeadId = match.LeadId;
            query.DuplicateOfQueryId = match.QueryId < query.Id ? match.QueryId : null;
            query.ClosedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            query.DueAt = null;
            LogAutoCall(query, "Duplicate");
            Log(query, AdQueryActivityKind.Duplicate, DuplicateNote(match), null);
        }

        // ── Overdue alerts ───────────────────────────────────────────────────────

        public async Task<int> NotifyOverdueAsync(CancellationToken ct = default)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var overdue = await _db.AdQueries
                .Where(q => q.Status == AdQueryStatus.Open && q.DueAt != null && q.DueAt < now && !q.OverdueNotified)
                .ToListAsync(ct);

            foreach (var q in overdue)
            {
                q.OverdueNotified = true;
                var who = q.AssigneeId.HasValue ? new[] { q.AssigneeId.Value } : (await _actors.GetWritersAsync(AdQueryKeys.Assign)).ToArray();
                await _notifications.NotifyUsersAsync(who, ENotificationType.AdQueryOverdue, "Query follow-up overdue",
                    $"{q.ClientName}{(q.Phone != null ? $" ({q.Phone})" : "")} was due {DateTimeOffset.FromUnixTimeMilliseconds(q.DueAt!.Value).ToOffset(TimeSpan.FromHours(6)):dd MMM, h:mm tt}.",
                    $"{QueryLink}?id={q.Id}", q.Id);
            }
            if (overdue.Count > 0) await _db.SaveChangesAsync(ct);
            return overdue.Count;
        }

        // ── Internals ────────────────────────────────────────────────────────────

        /// A promised time wins; otherwise the office-time limit counted from now.
        private async Task SetNextDeadlineAsync(AdQuery query, long? promisedAt)
        {
            query.DueAt = promisedAt ?? await OfficeDueAsync();
            query.OverdueNotified = false;
        }

        private async Task<long> OfficeDueAsync()
        {
            var schedule = await OfficeSchedule.LoadAsync(_db);
            return new DateTimeOffset(schedule.AddOfficeMinutes(DateTime.Now, Math.Round(schedule.QueryFollowUpHours * 60))).ToUnixTimeMilliseconds();
        }

        /// Closing a query (junk or lead) means the person was reached. If no call was logged yet, add one so the query counts as
        /// called, with its first-call time, instead of closing without any call on record.
        private void LogAutoCall(AdQuery query, string reason)
        {
            if (query.ContactCount > 0) return;
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            query.ContactCount = 1;
            query.FirstContactAt ??= now;
            query.LastContactAt = now;
            Log(query, AdQueryActivityKind.Call, $"Auto-logged call: {reason}", null);
        }

        private void Log(AdQuery query, AdQueryActivityKind kind, string? note, long? next, int? assignee = null)
        {
            _db.AdQueryActivities.Add(new AdQueryActivity
            {
                QueryId = query.Id,
                Query = query.Id == 0 ? query : null,
                Kind = kind,
                Note = Truncate(note?.Trim(), 1000),
                NextFollowUpAt = next,
                AssigneeId = assignee,
            });
        }

        /// Loads a query the caller may act on: everybody's with the see-all permission, otherwise only their own.
        private async Task<AdQuery> LoadAsync(ClaimsPrincipal actor, int id)
        {
            var q = await _db.AdQueries.FirstOrDefaultAsync(x => x.Id == id) ?? throw new MediaWorkflowException("Query not found.", 404);
            if (q.AssigneeId?.ToString() != actor.FindFirst(ClaimTypes.NameIdentifier)?.Value
                && !await _permissions.HasAsync(actor, AdQueryKeys.ViewAll, EPermissionType.Write))
                throw new MediaWorkflowException("This query belongs to someone else.", 403);
            return q;
        }

        private async Task<AdQuery> LoadOpenAsync(ClaimsPrincipal actor, int id)
        {
            var q = await LoadAsync(actor, id);
            if (q.Status != AdQueryStatus.Open) throw new MediaWorkflowException("This query is already closed.", 409);
            return q;
        }

        private async Task<int> RequireAsync(ClaimsPrincipal actor, string key)
        {
            if (!int.TryParse(actor.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var userId))
                throw new MediaWorkflowException("Unauthorized User", 401);
            if (!await _permissions.HasAsync(actor, key, EPermissionType.Write))
                throw new MediaWorkflowException("You don't have permission for this action.", 403);
            return userId;
        }

        /// OnlyJunk: no lead exists and every earlier query from this phone was marked junk.
        private sealed record DuplicateMatch(int? QueryId, int? LeadId, int[] NotifyUserIds, bool OnlyJunk);

        private static string DuplicateNote(DuplicateMatch d) =>
            "Duplicate" + (d.QueryId.HasValue ? $" of query #{d.QueryId}" : "") + (d.LeadId.HasValue ? $", lead #{d.LeadId} already exists" : "");

        /// Earlier query (any status) or lead with the same phone, in any of its stored formats. Null when the phone is new.
        private async Task<DuplicateMatch?> FindDuplicateAsync(string? phone, int? excludeQueryId, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(phone)) return null;
            var msisdn = PhoneNumberHelper.ToBangladeshiMsisdn(phone);
            var candidates = msisdn == null ? new[] { phone } : new[] { phone, msisdn, "+" + msisdn };

            // The earliest query is the original: a duplicate can only exist after something before it.
            var priors = await _db.AdQueries.AsNoTracking()
                .Where(q => q.Phone != null && candidates.Contains(q.Phone) && (excludeQueryId == null || q.Id != excludeQueryId))
                .OrderBy(q => q.Id)
                .Select(q => new { q.Id, q.Status, q.LeadId, q.AssigneeId, q.SalesPersonId })
                .ToListAsync(ct);
            var prior = priors.FirstOrDefault();
            // Client phones are stored in mixed formats, so match the client by its last 10 digits, not the exact string.
            var clientIds = _db.ClientInformation.AsNoTracking().WhereSamePhone(phone).Select(c => c.Id);
            var leadId = await _db.Leads.AsNoTracking()
                .Where(l => clientIds.Contains(l.ClientId))
                .OrderByDescending(l => l.Id)
                .Select(l => (int?)l.Id)
                .FirstOrDefaultAsync(ct) ?? prior?.LeadId;

            if (prior == null && leadId == null) return null;
            var notify = new[] { prior?.AssigneeId, prior?.SalesPersonId }.Where(i => i.HasValue).Select(i => i!.Value).Distinct().ToArray();
            var onlyJunk = leadId == null && priors.Count > 0 && priors.All(p => p.Status == AdQueryStatus.Junk);
            return new DuplicateMatch(prior?.Id, leadId, notify, onlyJunk);
        }

        // Matches "+880 1618-128108" as well as "01618128108" — an exact match made a second client for the same person.
        private Task<ClientInformation?> FindClientAsync(string localPhone) =>
            _db.ClientInformation.WhereSamePhone(localPhone).OrderBy(c => c.Id).FirstOrDefaultAsync();

        /// What the lead is. An ad with a property takes the property's purpose, type and location; any other ad takes what
        /// SEO set on the campaign (purpose, property type, area). Nothing is guessed: with neither, the conversion stops
        /// and says what to set. The sales person refines the rest.
        private async Task<ClientRequirment> BuildRequirementAsync(ProductBasicInfo? product, AdCampaign? campaign, AdQuery query)
        {
            if (product != null)
            {
                return new ClientRequirment
                {
                    Purpose = product.Purpose,
                    ProductType = product.ProductType,
                    PropertyTypeId = product.PropertyTypeId,
                    CityId = product.CityId,
                    AreaId = product.AreaId,
                    Zone = product.ZoneId.ToString(),
                    MeasurementUnitId = product.MeasurementUnitId,
                    IsBachelor = product.Purpose == PurposeType.Rent ? AdQueryFormReader.ReadBachelor(query.FormAnswers) : null,
                };
            }

            if (campaign?.QueryPurpose == null || campaign.QueryPropertyTypeId == null || campaign.QueryAreaId == null)
                throw new MediaWorkflowException("This ad has no lead type yet. Ask SEO to set Purpose, Property type and Area for “" + (campaign?.Name ?? "this ad") + "” in the campaign list, then try again.", 409);

            var area = await _db.Areas.Where(a => a.Id == campaign.QueryAreaId).Select(a => new { a.Id, a.CityId }).FirstOrDefaultAsync()
                ?? throw new MediaWorkflowException("The area set for this ad no longer exists. Ask SEO to choose it again.", 409);
            var zoneId = await _db.Zones.Where(z => z.AreaId == area.Id).OrderBy(z => z.Id).Select(z => (int?)z.Id).FirstOrDefaultAsync();

            return new ClientRequirment
            {
                Purpose = campaign.QueryPurpose.Value,
                ProductType = ProductType.Secondary,
                PropertyTypeId = campaign.QueryPropertyTypeId.Value,
                CityId = area.CityId,
                AreaId = area.Id,
                Zone = zoneId?.ToString() ?? "",
                IsBachelor = campaign.QueryPurpose == PurposeType.Rent ? AdQueryFormReader.ReadBachelor(query.FormAnswers) : null,
            };
        }

        private async Task<int> LeadSourceIdAsync(string name)
        {
            var id = await _db.LeadSources.Where(s => s.Name == name).Select(s => (int?)s.Id).FirstOrDefaultAsync();
            if (id != null) return id.Value;

            var serial = (await _db.LeadSources.MaxAsync(s => (int?)s.SerialNo) ?? 0) + 1;
            var source = new LeadSource { Name = name, SerialNo = serial };
            _db.LeadSources.Add(source);
            await _db.SaveChangesAsync();
            return source.Id;
        }

        /// The lead's remark is the note typed when handing it over; with no note, just where it came from (form answers stay on the query).
        private static string BuildComment(AdCampaign? campaign) =>
            campaign != null ? $"Facebook lead ad — {campaign.Name}" : "Facebook lead ad";

        private static string? FullName(Dictionary<string, string> fields) =>
            First(fields, NameFields)
            ?? (string.Join(' ', new[] { First(fields, new[] { "first_name" }), First(fields, new[] { "last_name" }) }
                .Where(s => !string.IsNullOrWhiteSpace(s))) is { Length: > 0 } joined ? joined : null);

        private static string? First(Dictionary<string, string> fields, IEnumerable<string> names) =>
            names.Select(n => fields.TryGetValue(n, out var v) ? v : null).FirstOrDefault(v => !string.IsNullOrWhiteSpace(v));

        private static string? Truncate(string? s, int max) => s == null || s.Length <= max ? s : s[..max];
    }

    /// Checks every 10 minutes for queries whose follow-up deadline has passed and alerts their follow-up person once.
    public class AdQueryOverdueService : BackgroundService
    {
        private readonly IServiceProvider _services;
        private readonly ILogger<AdQueryOverdueService> _logger;

        public AdQueryOverdueService(IServiceProvider services, ILogger<AdQueryOverdueService> logger)
        {
            _services = services;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await Task.Delay(TimeSpan.FromMinutes(3), stoppingToken);
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _services.CreateScope();
                    var n = await scope.ServiceProvider.GetRequiredService<IAdQueryService>().NotifyOverdueAsync(stoppingToken);
                    if (n > 0) _logger.LogInformation("{Count} lead-form query follow-up(s) overdue.", n);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Overdue query check failed.");
                }
                await Task.Delay(TimeSpan.FromMinutes(10), stoppingToken);
            }
        }
    }
}
