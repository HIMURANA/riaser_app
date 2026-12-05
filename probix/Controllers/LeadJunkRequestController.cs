using System.Security.Claims;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Lead;
using ProBix.Entity.Notification;
using ProBix.Entity.Product;
using ProBix.Repository;
using ProBix.Service;
using ProBix.Service.Access;

namespace ProBix.Controllers
{
    /// <summary>
    /// Junk requests. A sales advisor cannot junk a lead: they ask, and the request goes to whoever assigned the lead
    /// (usually the call center agent). The agent gets a call follow-up for the next working day, calls the client and then
    /// approves the junk or reassigns the lead. While a request waits, the lead is view-only for the seller.
    /// </summary>
    [Route("api/lead-junk-requests")]
    [ApiController]
    [Authorize]
    public class LeadJunkRequestController : ControllerBase
    {

        private readonly AppDbContext _db;
        private readonly IUserRepository _users;
        private readonly ILeadRepository _leads;
        private readonly ILeadFollowUpSlaService _sla;
        private readonly INotificationService _notifications;
        private readonly IWhatsAppNotificationService _whatsApp;

        public LeadJunkRequestController(AppDbContext db, IUserRepository users, ILeadRepository leads, ILeadFollowUpSlaService sla,
            INotificationService notifications, IWhatsAppNotificationService whatsApp)
        {
            _db = db;
            _users = users;
            _leads = leads;
            _sla = sla;
            _notifications = notifications;
            _whatsApp = whatsApp;
        }

        // ── Requests ───────────────────────────────────────────────────────────────────────────────

        public class CreateBody
        {
            [JsonPropertyName("lead_id")] public int LeadId { get; set; }
            [JsonPropertyName("reason")] public string? Reason { get; set; }
            /// <summary>The follow-up the seller was working on; it is completed with <see cref="CompletedNote"/> (defaults to the reason).</summary>
            [JsonPropertyName("follow_up_id")] public int? FollowUpId { get; set; }
            [JsonPropertyName("completed_note")] public string? CompletedNote { get; set; }
        }

        /// POST api/lead-junk-requests — a sales advisor asks to junk one of their leads.
        [HttpPost]
        [PermissionCheckedInCode("CallerAsync: lead access; sales advisors request junk")]
        public async Task<IActionResult> Create([FromBody] CreateBody body)
        {
            var (me, role, error) = await CallerAsync();
            if (error != null) return error;

            var reason = body.Reason?.Trim();
            if (string.IsNullOrEmpty(reason)) return Ok(new { success = false, message = "Write why this lead is junk." });
            if (reason.Length > 1000) return Ok(new { success = false, message = "The reason is too long (1000 characters at most)." });

            var lead = await _db.Leads.AsNoTracking().FirstOrDefaultAsync(l => l.Id == body.LeadId);
            if (lead == null) return NotFound(new { success = false, message = "Lead not found." });

            var assign = await LatestAssignAsync(body.LeadId);
            if (assign == null || assign.AssignTo != me)
                return StatusCode(403, new { success = false, message = "Only the sales advisor this lead is assigned to can ask to junk it." });

            var readOnly = await _leads.GetReadOnlyReasonAsync(body.LeadId, me);
            if (readOnly == "junk_requested") return Ok(new { success = false, message = "A junk request for this lead is already waiting." });
            if (readOnly != null) return StatusCode(403, new { success = false, message = "This lead is view-only for you, so it cannot be sent to junk." });

            var latest = await LatestStatusAsync(body.LeadId);
            if (latest is LeadActivityStatus.Junk or LeadActivityStatus.Registration)
                return Ok(new { success = false, message = latest == LeadActivityStatus.Junk ? "This lead is already junk." : "A registered lead cannot be junked." });

            // The reviewer is whoever assigned the lead; if the seller assigned it to themselves, whoever entered it.
            var reviewerId = assign.CreatedBy != me ? assign.CreatedBy : lead.CreatedBy != me ? lead.CreatedBy : 0;
            if (reviewerId == 0 || !await _db.Users.AnyAsync(u => u.Id == reviewerId && u.IsActive != false))
                return Ok(new { success = false, message = "Nobody is available to review this request (the person who assigned the lead is not active). Ask your manager to junk or reassign it." });

            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var dueAt = await NextWorkingDayAsync();
            var sellerName = await _db.Users.Where(u => u.Id == me).Select(u => u.Name).FirstOrDefaultAsync() ?? "A sales advisor";

            await using var tx = await _db.Database.BeginTransactionAsync();

            // The seller's work on the lead stops here: their open follow-ups are closed (the one they were on gets their note).
            var open = await _db.LeadFollowUp.Where(f => f.LeadId == body.LeadId && !f.IsCompleted).ToListAsync();
            foreach (var f in open)
            {
                f.IsCompleted = true;
                f.CompletedDate = now;
                f.CompletedNote = f.Id == body.FollowUpId && !string.IsNullOrWhiteSpace(body.CompletedNote)
                    ? body.CompletedNote.Trim()
                    : $"Junk requested: {reason}";
            }

            var reviewCall = new LeadFollowUp
            {
                LeadId = body.LeadId,
                FollowUpType = FollowUpType.Call,
                FollowUpDate = dueAt,
                IsCompleted = false,
                Remarks = $"Junk request from {sellerName}: {reason}",
                CreatedBy = reviewerId
            };
            _db.LeadFollowUp.Add(reviewCall);
            await _db.SaveChangesAsync();

            var request = new LeadJunkRequest
            {
                LeadId = body.LeadId,
                RequestedBy = me,
                Reason = reason,
                ReviewerId = reviewerId,
                FollowUpId = reviewCall.Id,
                Status = ELeadJunkRequestStatus.Pending
            };
            _db.LeadJunkRequests.Add(request);
            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            // Asking counts as the seller acting on the lead (first follow-up clock).
            try { await _sla.MarkFollowedUpAsync(body.LeadId, me); }
            catch (Exception ex) { Console.Error.WriteLine($"Lead follow-up SLA update failed: {ex.Message}"); }

            try
            {
                await _notifications.NotifyUserAsync(reviewerId, ENotificationType.LeadJunkRequested,
                    "Junk request to review",
                    $"{sellerName} asked to junk lead #{body.LeadId}: {Short(reason)}",
                    link: "/lead/junk-requests", relatedId: body.LeadId);
            }
            catch (Exception ex) { Console.Error.WriteLine($"Junk request in-app notification failed: {ex.Message}"); }
            await _whatsApp.NotifyJunkRequestedAsync(reviewerId, body.LeadId, sellerName, reason);

            return Ok(new { success = true, data = new { request.Id, request.LeadId, request.ReviewerId, followUpDate = dueAt } });
        }

        /// GET api/lead-junk-requests?status=pending|decided&scope=mine|all|requested
        /// mine = waiting for me to decide; all = everyone's (managers / supervisors); requested = the ones I asked (sellers).
        [HttpGet]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> List([FromQuery] string? status, [FromQuery] string? scope, [FromQuery] string? search)
        {
            var (me, role, error) = await CallerAsync();
            if (error != null) return error;

            var canSeeAll = await CanSeeAllAsync(me, role);
            var isSeller = await this.InPoolAsync(AccessKeys.PoolSalesAdvisor);
            var wanted = (scope ?? "").Trim().ToLowerInvariant();
            if (wanted == "") wanted = isSeller ? "requested" : "mine";
            if (wanted == "all" && !canSeeAll) wanted = "mine";

            var q = _db.LeadJunkRequests.AsNoTracking().AsQueryable();
            var junkLines = await this.BusinessLinesAsync(_db);
            var junkAll = junkLines.All;
            var junkList = junkLines.List;
            q = q.Where(r => junkAll || junkList.Contains(r.Lead!.ClientRequirment!.Purpose)); // business lines
            q = wanted switch
            {
                "requested" => q.Where(r => r.RequestedBy == me),
                "all" => q,
                _ => q.Where(r => r.ReviewerId == me)
            };

            var pendingCount = await q.CountAsync(r => r.Status == ELeadJunkRequestStatus.Pending);

            q = (status ?? "pending").Trim().ToLowerInvariant() == "decided"
                ? q.Where(r => r.Status != ELeadJunkRequestStatus.Pending)
                : q.Where(r => r.Status == ELeadJunkRequestStatus.Pending);

            var term = search?.Trim();
            if (!string.IsNullOrEmpty(term))
            {
                var digits = new string(term.Where(char.IsDigit).ToArray());
                // Phone ignores formatting: "01675827778" finds "+880 1675-827778" (both reduce to "1675827778").
                var phoneKey = PhoneNumberHelper.ToContainsKey(term) ?? "";
                q = q.Where(r => r.Lead!.ClientInformation!.FullName.Contains(term)
                                 || (phoneKey != "" && r.Lead.ClientInformation.Phone != null
                                     && r.Lead.ClientInformation.Phone.Replace(" ", "").Replace("-", "").Replace("(", "").Replace(")", "").Replace("+", "").Contains(phoneKey))
                                 || (digits.Length > 0 && digits.Length <= 7 && digits == term && r.LeadId.ToString() == digits));
            }

            var rows = await q
                .OrderBy(r => r.Status == ELeadJunkRequestStatus.Pending ? 0 : 1)
                .ThenByDescending(r => r.Status == ELeadJunkRequestStatus.Pending ? 0 : r.DecidedAt ?? 0)
                .ThenBy(r => r.CreatedAt)
                .Take(300)
                .Select(r => new
                {
                    r.Id,
                    r.LeadId,
                    status = (int)r.Status,
                    r.Reason,
                    requestedAt = r.CreatedAt,
                    r.RequestedBy,
                    requestedByName = _db.Users.Where(u => u.Id == r.RequestedBy).Select(u => u.Name).FirstOrDefault(),
                    r.ReviewerId,
                    reviewerName = _db.Users.Where(u => u.Id == r.ReviewerId).Select(u => u.Name).FirstOrDefault(),
                    r.DecidedBy,
                    decidedByName = r.DecidedBy == null ? null : _db.Users.Where(u => u.Id == r.DecidedBy).Select(u => u.Name).FirstOrDefault(),
                    r.DecidedAt,
                    r.DecisionNote,
                    r.ReassignedTo,
                    reassignedToName = r.ReassignedTo == null ? null : _db.Users.Where(u => u.Id == r.ReassignedTo).Select(u => u.Name).FirstOrDefault(),
                    clientName = r.Lead!.ClientInformation!.FullName,
                    clientPhone = r.Lead.ClientInformation.Phone,
                    purpose = (int?)r.Lead.ClientRequirment!.Purpose,
                    areaName = r.Lead.ClientRequirment.Area!.Name,
                    followUpId = r.FollowUpId,
                    followUpDate = _db.LeadFollowUp.Where(f => f.Id == r.FollowUpId).Select(f => (long?)f.FollowUpDate).FirstOrDefault(),
                    followUpDone = _db.LeadFollowUp.Where(f => f.Id == r.FollowUpId).Select(f => (bool?)f.IsCompleted).FirstOrDefault() ?? false,
                    lastStep = r.Lead.leadActivities
                        .Where(a => a.Status != LeadActivityStatus.Assign && a.Status != LeadActivityStatus.Transfer && a.Status != LeadActivityStatus.LeadEntry)
                        .OrderByDescending(a => a.CreatedAt).Select(a => (int?)a.Status).FirstOrDefault()
                })
                .ToListAsync();

            return Ok(new { success = true, data = rows, pendingCount, scope = wanted, canSeeAll });
        }

        // ── Decisions ──────────────────────────────────────────────────────────────────────────────

        public class DecideBody
        {
            /// <summary>What the client said on the review call. Required: it completes the reviewer's follow-up.</summary>
            [JsonPropertyName("note")] public string? Note { get; set; }
            [JsonPropertyName("assign_to")] public int? AssignTo { get; set; }
            [JsonPropertyName("remarks")] public string? Remarks { get; set; }
        }

        /// POST api/lead-junk-requests/{id}/approve — the lead becomes Junk.
        [HttpPost("{id:int}/approve")]
        [RequirePermission(AccessKeys.LeadSupervise, EPermissionType.Write)]
        public async Task<IActionResult> Approve(int id, [FromBody] DecideBody body)
        {
            var (request, me, error) = await LoadForDecisionAsync(id, body);
            if (error != null) return error;
            var note = body.Note!.Trim();
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            await using var tx = await _db.Database.BeginTransactionAsync();
            _db.LeadActivities.Add(new LeadActivity
            {
                LeadId = request!.LeadId,
                Status = LeadActivityStatus.Junk,
                ActivityAt = now,
                Remarks = $"Junk approved. Seller: {request.Reason} — Call center: {note}"
            });
            await CloseFollowUpsAsync(request, note, now, $"Lead junked: {note}");
            Decide(request, me, ELeadJunkRequestStatus.Approved, note, null, now);
            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            try
            {
                await _notifications.NotifyUserAsync(request.RequestedBy, ENotificationType.LeadJunkDecided,
                    "Junk request approved", $"Lead #{request.LeadId} was moved to junk.", link: "/lead/junk", relatedId: request.LeadId);
            }
            catch (Exception ex) { Console.Error.WriteLine($"Junk approved in-app notification failed: {ex.Message}"); }
            var approverName = await _db.Users.Where(u => u.Id == me).Select(u => u.Name).FirstOrDefaultAsync();
            await _whatsApp.NotifyJunkApprovedAsync(request.RequestedBy, request.LeadId, approverName, note);

            return Ok(new { success = true, data = new { request.Id, status = (int)request.Status } });
        }

        /// POST api/lead-junk-requests/{id}/reassign — the lead goes (back) to a seller, like a normal assignment.
        [HttpPost("{id:int}/reassign")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Reassign(int id, [FromBody] DecideBody body)
        {
            var (request, me, error) = await LoadForDecisionAsync(id, body);
            if (error != null) return error;
            if (body.AssignTo is not > 0) return Ok(new { success = false, message = "Choose the sales advisor to give the lead to." });
            var assignTo = body.AssignTo.Value;
            if (!await _db.Users.AnyAsync(u => u.Id == assignTo && u.IsActive != false))
                return Ok(new { success = false, message = "That sales advisor was not found or is not active." });

            var note = body.Note!.Trim();
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            long dueAt;
            try { dueAt = await _sla.GetDueAtAsync(); }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Lead follow-up deadline calculation failed: {ex}");
                dueAt = DateTimeOffset.UtcNow.AddHours(3).ToUnixTimeMilliseconds();
            }

            await using var tx = await _db.Database.BeginTransactionAsync();
            _db.LeadActivities.Add(new LeadActivity
            {
                LeadId = request!.LeadId,
                Status = LeadActivityStatus.Assign,
                AssignTo = assignTo,
                Remarks = string.IsNullOrWhiteSpace(body.Remarks) ? $"Junk request declined: {note}" : body.Remarks.Trim()
            });
            await CloseFollowUpsAsync(request, note, now, "Lead reassigned");
            // Same first-contact follow-up a normal assignment creates.
            _db.LeadFollowUp.Add(new LeadFollowUp
            {
                LeadId = request.LeadId,
                FollowUpType = FollowUpType.Call,
                FollowUpDate = dueAt,
                IsCompleted = false,
                IsAutoCreated = true,
                CreatedBy = assignTo
            });
            Decide(request, me, ELeadJunkRequestStatus.Reassigned, note, assignTo, now);
            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            // The SLA clock needs the saved Assign activity, so it starts after the commit (as in LeadController.AssignLead).
            try { await _sla.StartAsync(new[] { request.LeadId }, assignTo, dueAt); }
            catch (Exception ex) { Console.Error.WriteLine($"Lead follow-up SLA start failed: {ex}"); }

            var deciderName = await _db.Users.Where(u => u.Id == me).Select(u => u.Name).FirstOrDefaultAsync();
            try
            {
                await _notifications.NotifyUserAsync(assignTo, ENotificationType.LeadAssigned,
                    "New lead assigned to you", $"{deciderName ?? "Someone"} assigned lead #{request.LeadId} to you.",
                    link: "/lead/follow-up", relatedId: request.LeadId);
            }
            catch (Exception ex) { Console.Error.WriteLine($"Lead assigned in-app notification failed: {ex.Message}"); }
            try { await _whatsApp.NotifyLeadAssignedAsync(assignTo, new[] { request.LeadId }, deciderName); }
            catch (Exception ex) { Console.Error.WriteLine($"Lead assigned WhatsApp failed: {ex.Message}"); }
            if (request.RequestedBy != assignTo)
                await _notifications.NotifyUserAsync(request.RequestedBy, ENotificationType.LeadJunkDecided,
                    "Junk request declined", $"Lead #{request.LeadId} was not junked; it was reassigned.", relatedId: request.LeadId);

            return Ok(new { success = true, data = new { request.Id, status = (int)request.Status } });
        }

        /// <summary>
        /// Closes the lead's pending junk request when the lead is junked or reassigned some other way (Lead List assign /
        /// transfer, a manager junking directly), so no request is left waiting. Saves its own changes.
        /// </summary>
        public static async Task CloseOpenRequestsAsync(AppDbContext db, int leadId, int decidedBy, ELeadJunkRequestStatus status, string note, int? reassignedTo = null)
        {
            var open = await db.LeadJunkRequests.Where(r => r.LeadId == leadId && r.Status == ELeadJunkRequestStatus.Pending).ToListAsync();
            if (open.Count == 0) return;
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            foreach (var r in open)
            {
                Decide(r, decidedBy, status, note, reassignedTo, now);
                var call = r.FollowUpId == null ? null : await db.LeadFollowUp.FirstOrDefaultAsync(f => f.Id == r.FollowUpId && !f.IsCompleted);
                if (call != null)
                {
                    call.IsCompleted = true;
                    call.CompletedDate = now;
                    call.CompletedNote = note;
                }
            }
            await db.SaveChangesAsync();
        }

        // ── Helpers ────────────────────────────────────────────────────────────────────────────────

        private async Task<(LeadJunkRequest? Request, int Me, IActionResult? Error)> LoadForDecisionAsync(int id, DecideBody body)
        {
            var (me, role, error) = await CallerAsync();
            if (error != null) return (null, 0, error);

            var request = await _db.LeadJunkRequests.FirstOrDefaultAsync(r => r.Id == id);
            if (request == null) return (null, me, NotFound(new { success = false, message = "Junk request not found." }));
            if (request.Status != ELeadJunkRequestStatus.Pending)
                return (null, me, StatusCode(409, new { success = false, message = "This request was already decided." }));
            if (request.ReviewerId != me && !await CanSeeAllAsync(me, role))
                return (null, me, StatusCode(403, new { success = false, message = "Only the person who assigned this lead, or a manager, can decide." }));

            var note = body.Note?.Trim();
            if (string.IsNullOrEmpty(note)) return (null, me, Ok(new { success = false, message = "Write what the client said on the call." }));
            if (note.Length > 1000) return (null, me, Ok(new { success = false, message = "The note is too long (1000 characters at most)." }));

            var latest = await LatestStatusAsync(request.LeadId);
            if (latest == LeadActivityStatus.Junk || latest == LeadActivityStatus.Registration)
                return (null, me, StatusCode(409, new { success = false, message = "This lead was already closed. Refresh the list." }));

            return (request, me, null);
        }

        /// <summary>Completes the reviewer's call with the note and closes every other open follow-up of the lead.</summary>
        private async Task CloseFollowUpsAsync(LeadJunkRequest request, string note, long now, string otherNote)
        {
            var open = await _db.LeadFollowUp.Where(f => f.LeadId == request.LeadId && !f.IsCompleted).ToListAsync();
            foreach (var f in open)
            {
                f.IsCompleted = true;
                f.CompletedDate = now;
                f.CompletedNote = f.Id == request.FollowUpId ? note : otherNote;
            }
        }

        private static void Decide(LeadJunkRequest r, int by, ELeadJunkRequestStatus status, string note, int? reassignedTo, long now)
        {
            r.Status = status;
            r.DecidedBy = by;
            r.DecidedAt = now;
            r.DecisionNote = note.Length > 1000 ? note[..1000] : note;
            r.ReassignedTo = reassignedTo;
        }

        private async Task<(int Me, Entity.Auth.UserRole? Role, IActionResult? Error)> CallerAsync()
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var me))
                return (0, null, Unauthorized(new { success = false, message = "Unauthorized User" }));
            var userRoleId = User.FindFirstValue("user_role_id");
            if (string.IsNullOrEmpty(userRoleId)) return (me, null, Unauthorized(new { success = false, message = "Unauthorized User" }));
            var role = await _users.GetUserRolesByIdAsync(userRoleId);
            if (role?.Role == null) return (me, null, Ok(new { success = false, message = "Role not found" }));
            return (me, role, null);
        }
        /// <summary>Supervisors (Access Rules > lead_supervise) and super users see and decide every request.</summary>
        private Task<bool> CanSeeAllAsync(int me, Entity.Auth.UserRole? role) =>
            this.HasPermissionAsync(AccessKeys.LeadSupervise, EPermissionType.Read);

        private Task<LeadActivity?> LatestAssignAsync(int leadId) =>
            _db.LeadActivities.AsNoTracking()
                .Where(a => a.LeadId == leadId && a.AssignTo != null && (a.Status == LeadActivityStatus.Assign || a.Status == LeadActivityStatus.Transfer))
                .OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
                .FirstOrDefaultAsync();

        private Task<LeadActivityStatus?> LatestStatusAsync(int leadId) =>
            _db.LeadActivities.AsNoTracking()
                .Where(a => a.LeadId == leadId)
                .OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
                .Select(a => (LeadActivityStatus?)a.Status)
                .FirstOrDefaultAsync();

        /// <summary>Office opening time on the next working day (off days and holidays skipped).</summary>
        private async Task<long> NextWorkingDayAsync()
        {
            try
            {
                var schedule = await OfficeSchedule.LoadAsync(_db);
                return new DateTimeOffset(schedule.NextWorkingDayOpen(DateTime.Now)).ToUnixTimeMilliseconds();
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Office schedule failed, junk review call set to tomorrow: {ex.Message}");
                return new DateTimeOffset(DateTime.Today.AddDays(1).AddHours(10)).ToUnixTimeMilliseconds();
            }
        }

        private static string Short(string s) => s.Length > 120 ? s[..117] + "..." : s;
    }
}
