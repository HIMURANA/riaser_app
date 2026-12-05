using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Media;
using ProBix.Entity.Notification;
using ProBix.Entity.Product;
using System.Security.Claims;
using System.Text.RegularExpressions;

namespace ProBix.Service.Media
{
    /// Expected workflow failure (bad state, missing permission, duplicate PI code…). Controllers map
    /// StatusCode straight to the HTTP response; anything else is a real 500.
    public class MediaWorkflowException : Exception
    {
        public int StatusCode { get; }
        public MediaWorkflowException(string message, int statusCode = 400) : base(message) => StatusCode = statusCode;
    }

    public record CreateMediaRequestInput(int ProductId, MediaPriority Priority, MediaShootType ShootType, string? PlanNote, long PreferredDate, string? Remarks, MediaRequestKind Kind = MediaRequestKind.Shoot);

    /// The only place a MediaRequest changes status. Every transition: checks the caller's menu permission and the
    /// allowed-next table, writes a MediaRequestLog row, applies side effects (linked follow-up, PI code, edit tasks)
    /// and notifies the next actor. Actors are found by permission (IMediaActorResolver), never by user id.
    public interface IMediaWorkflowService
    {
        Task<MediaRequest> CreateAsync(ClaimsPrincipal actor, CreateMediaRequestInput input);
        Task<MediaRequest> CreateFromFollowUpAsync(ProductFollowUp followUp, int actorUserId, MediaPriority? priority = null, MediaShootType? shootType = null);
        Task<bool> HasOpenRequestAsync(int productId);
        Task<MediaRequest> UpdateAsync(ClaimsPrincipal actor, int requestId, MediaPriority? priority, MediaShootType? shootType, string? planNote, long? preferredDate, string? remarks);
        Task<MediaRequest> CancelAsync(ClaimsPrincipal actor, int requestId, string? reason);

        Task<MediaRequest> ApproveAsync(ClaimsPrincipal actor, int requestId, long scheduledDate, int? assigneeId, string? note);
        Task<MediaRequest> RescheduleAsync(ClaimsPrincipal actor, int requestId, long scheduledDate, string reason);
        Task<MediaRequest> RejectAsync(ClaimsPrincipal actor, int requestId, string reason);
        Task<MediaRequest> MarkShootDoneAsync(ClaimsPrincipal actor, int requestId, long doneDate, string? rawMediaLink, string? note);
        Task<MediaRequest> SendBackAsync(ClaimsPrincipal actor, int requestId, string reason);

        Task<MediaRequest> AssignPiCodeAsync(ClaimsPrincipal actor, int requestId, string piCode);
        Task<MediaEditTask> SetEstimateAsync(ClaimsPrincipal actor, int taskId, long estStartAt, long estCompleteAt);
        Task<MediaEditTask> CompleteEditTaskAsync(ClaimsPrincipal actor, int taskId, string? outputLink, string? note);

        // Hooks called by the existing product onboarding endpoints.
        Task OnMediaUploadedAsync(int productId);
        Task OnOnboardRequestedAsync(int productId);
        Task OnOnboardRejectedAsync(int productId);
        Task OnOnboardApprovedAsync(int productId);

        Task<bool> IsPiCodeTakenAsync(string piCode, int? exceptProductId = null);
        Task<string> SuggestNextPiCodeAsync();
    }

    public class MediaWorkflowService : IMediaWorkflowService
    {
        public static readonly MediaRequestStatus[] ClosedStatuses =
            { MediaRequestStatus.Completed, MediaRequestStatus.Rejected, MediaRequestStatus.Cancelled };

        /// Statuses from which QC or an editor may send the footage back for a re-shoot.
        private static readonly MediaRequestStatus[] ReshootableStatuses =
            { MediaRequestStatus.ShootDone, MediaRequestStatus.PiCodeAssigned, MediaRequestStatus.EditingScheduled };

        private static readonly Dictionary<MediaRequestStatus, MediaRequestStatus[]> AllowedNext = new()
        {
            [MediaRequestStatus.Requested] = new[] { MediaRequestStatus.Scheduled, MediaRequestStatus.Rejected, MediaRequestStatus.Cancelled },
            [MediaRequestStatus.Scheduled] = new[] { MediaRequestStatus.Scheduled, MediaRequestStatus.ShootDone, MediaRequestStatus.Cancelled },
            [MediaRequestStatus.ShootDone] = new[] { MediaRequestStatus.PiCodeAssigned, MediaRequestStatus.ReshootRequested },
            [MediaRequestStatus.PiCodeAssigned] = new[] { MediaRequestStatus.EditingScheduled, MediaRequestStatus.ReshootRequested },
            [MediaRequestStatus.EditingScheduled] = new[] { MediaRequestStatus.EditingDone, MediaRequestStatus.ReshootRequested },
            [MediaRequestStatus.EditingDone] = new[] { MediaRequestStatus.MediaUploaded },
            [MediaRequestStatus.MediaUploaded] = new[] { MediaRequestStatus.Completed, MediaRequestStatus.EditingDone },
            [MediaRequestStatus.ReshootRequested] = new[] { MediaRequestStatus.Scheduled, MediaRequestStatus.Cancelled },
        };

        private const string RequestLink = "/media/requests";

        private readonly AppDbContext _db;
        private readonly IMenuPermissionChecker _permissions;
        private readonly IMediaActorResolver _actors;
        private readonly INotificationService _notifications;
        private readonly IMediaPublishService _publish;

        public MediaWorkflowService(AppDbContext db, IMenuPermissionChecker permissions, IMediaActorResolver actors, INotificationService notifications, IMediaPublishService publish)
        {
            _db = db;
            _permissions = permissions;
            _actors = actors;
            _notifications = notifications;
            _publish = publish;
        }

        // ── Step 1: product person ───────────────────────────────────────────────

        public async Task<MediaRequest> CreateAsync(ClaimsPrincipal actor, CreateMediaRequestInput input)
        {
            var userId = await RequireAsync(actor, MediaContentKeys.Request);

            var product = await _db.ProductBasicInfo.FirstOrDefaultAsync(p => p.Id == input.ProductId)
                ?? throw new MediaWorkflowException("Property not found.", 404);
            await EnsureNoOpenRequestAsync(product.Id);

            if (input.Kind == MediaRequestKind.EditOnly)
                return await CreateEditOnlyAsync(product, userId, input);

            var request = NewRequest(product.Id, userId, input);
            var followUp = new ProductFollowUp
            {
                PropertyId = product.Id,
                FollowUpType = FollowUpType.PictureAndVideo,
                FollowUpDate = input.PreferredDate,
                Remarks = input.PlanNote,
            };

            await using var tx = await _db.Database.BeginTransactionAsync();
            _db.MediaRequests.Add(request);
            _db.ProductFollowUp.Add(followUp);
            await _db.SaveChangesAsync();

            request.FollowUpId = followUp.Id;
            followUp.MediaRequestId = request.Id;
            AddLog(request, null, MediaRequestStatus.Requested, newDate: input.PreferredDate, note: input.PlanNote);
            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            await NotifyAsync(await _actors.GetWritersAsync(MediaContentKeys.ShootApproval), ENotificationType.MediaRequestCreated,
                "New shoot request", $"{await PropertyLabelAsync(product.Id)} — {input.Priority} priority, preferred {FormatDate(input.PreferredDate)}.", request.Id);

            return request;
        }

        /// The shoot of this property is already done: the product person asks the editors to (re-)edit it.
        /// No shooter/QC step — the request starts at PiCodeAssigned and the photo/video editors get their tasks at once;
        /// from there the flow is the same (estimate → editing done → upload → onboard).
        private async Task<MediaRequest> CreateEditOnlyAsync(ProductBasicInfo product, int userId, CreateMediaRequestInput input)
        {
            // Allowed for a property with a recorded finished shoot, or one approved for listing (its media may predate this workflow).
            var shotBefore = await _db.MediaRequests.AnyAsync(r => r.ProductId == product.Id && r.Kind == MediaRequestKind.Shoot && r.ShootDoneAt != null);
            if (!shotBefore)
            {
                var latest = await _db.ProductOnboardActivities.Where(a => a.ProductId == product.Id)
                    .OrderByDescending(a => a.CreatedAt).Select(a => (ProductOnboardStatus?)a.Status).FirstOrDefaultAsync();
                var listingApproved = latest >= ProductOnboardStatus.ApproveForListing && latest <= ProductOnboardStatus.ApproveOnboard;
                if (!listingApproved)
                    throw new MediaWorkflowException("An edit request needs a property that is approved for listing or already shot. Request a shoot instead.", 409);
            }
            if (input.ShootType == 0)
                throw new MediaWorkflowException("Choose what to edit: photos, video or both.");

            var request = NewRequest(product.Id, userId, input);
            request.Status = MediaRequestStatus.PiCodeAssigned;

            await using var tx = await _db.Database.BeginTransactionAsync();
            _db.MediaRequests.Add(request);
            await _db.SaveChangesAsync();

            var tasks = await CreateEditTasksAsync(request);
            AddLog(request, null, MediaRequestStatus.PiCodeAssigned, newDate: input.PreferredDate, note: string.IsNullOrWhiteSpace(input.PlanNote) ? "Edit request (shoot already done)" : $"Edit request (shoot already done): {input.PlanNote}");
            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            var label = await PropertyLabelAsync(product.Id);
            foreach (var task in tasks)
            {
                var key = task.Kind == MediaEditKind.Photo ? MediaContentKeys.EditPhoto : MediaContentKeys.EditVideo;
                var editors = task.AssigneeId.HasValue ? new List<int> { task.AssigneeId.Value } : await _actors.GetWritersAsync(key);
                await NotifyAsync(editors, ENotificationType.MediaPiCodeAssigned,
                    $"{task.Kind} edit request — estimate needed", $"{label} — {input.Priority} priority, needed by {FormatDate(input.PreferredDate)}.", request.Id);
            }
            return request;
        }

        /// Merge: a "Picture & Video" follow-up created from the follow-up screen becomes a shoot request too.
        public Task<bool> HasOpenRequestAsync(int productId) =>
            _db.MediaRequests.AnyAsync(r => r.ProductId == productId && !ClosedStatuses.Contains(r.Status));

        public async Task<MediaRequest> CreateFromFollowUpAsync(ProductFollowUp followUp, int actorUserId, MediaPriority? priority = null, MediaShootType? shootType = null)
        {
            if (followUp.FollowUpType != FollowUpType.PictureAndVideo)
                throw new MediaWorkflowException("Only Picture & Video follow-ups create a shoot request.");
            await EnsureNoOpenRequestAsync(followUp.PropertyId);

            var request = NewRequest(followUp.PropertyId, actorUserId,
                new CreateMediaRequestInput(followUp.PropertyId, priority ?? MediaPriority.Medium, shootType ?? MediaShootType.Both, followUp.Remarks, followUp.FollowUpDate, null));
            request.FollowUpId = followUp.Id;
            _db.MediaRequests.Add(request);
            await _db.SaveChangesAsync();

            followUp.MediaRequestId = request.Id;
            AddLog(request, null, MediaRequestStatus.Requested, newDate: followUp.FollowUpDate, note: "Created from a Picture & Video follow-up");
            await _db.SaveChangesAsync();

            await NotifyAsync(await _actors.GetWritersAsync(MediaContentKeys.ShootApproval), ENotificationType.MediaRequestCreated,
                "New shoot request", $"{await PropertyLabelAsync(followUp.PropertyId)} — preferred {FormatDate(followUp.FollowUpDate)}.", request.Id);

            return request;
        }

        /// The requester may change their request until the shooter approves it.
        public async Task<MediaRequest> UpdateAsync(ClaimsPrincipal actor, int requestId, MediaPriority? priority, MediaShootType? shootType, string? planNote, long? preferredDate, string? remarks)
        {
            var userId = await RequireAsync(actor, MediaContentKeys.Request);
            var request = await LoadAsync(requestId);
            if (request.RequestedBy != userId && !IsSuper(actor))
                throw new MediaWorkflowException("Only the requester can edit this request.", 403);
            if (request.Status != MediaRequestStatus.Requested)
                throw new MediaWorkflowException("The request can't be edited once it is approved.", 409);

            if (priority.HasValue) request.Priority = priority.Value;
            if (shootType.HasValue && shootType.Value != 0) request.ShootType = shootType.Value;
            if (planNote != null) request.PlanNote = planNote;
            if (remarks != null) request.Remarks = remarks;
            if (preferredDate.HasValue && preferredDate.Value != request.PreferredDate)
            {
                AddLog(request, request.Status, request.Status, request.PreferredDate, preferredDate, note: "Preferred date changed");
                request.PreferredDate = preferredDate.Value;
                await SyncFollowUpAsync(request, followUpDate: preferredDate.Value);
            }

            await _db.SaveChangesAsync();
            return request;
        }

        public async Task<MediaRequest> CancelAsync(ClaimsPrincipal actor, int requestId, string? reason)
        {
            var userId = ActorId(actor);
            var request = await LoadAsync(requestId);

            // The requester may withdraw an unapproved request; the shooter may cancel any scheduled one.
            var isShooter = await _permissions.HasAsync(actor, MediaContentKeys.ShootApproval, EPermissionType.Write);
            if (!isShooter && !(request.RequestedBy == userId && request.Status == MediaRequestStatus.Requested))
                throw new MediaWorkflowException("You can't cancel this request.", 403);

            Transition(request, MediaRequestStatus.Cancelled, reason: reason);
            await SyncFollowUpAsync(request, complete: true, note: $"Shoot request cancelled. {reason}".Trim());
            await _db.SaveChangesAsync();
            return request;
        }

        // ── Step 2: shooter (Tanvir) ─────────────────────────────────────────────

        public async Task<MediaRequest> ApproveAsync(ClaimsPrincipal actor, int requestId, long scheduledDate, int? assigneeId, string? note)
        {
            var userId = await RequireAsync(actor, MediaContentKeys.ShootApproval);
            var request = await LoadAsync(requestId);
            if (request.Status != MediaRequestStatus.Requested)
                throw new MediaWorkflowException("Only a new request can be approved; use reschedule to change the date.", 409);

            var assignee = assigneeId ?? userId;
            if (assignee != userId && !await _actors.IsWriterAsync(assignee, MediaContentKeys.ShootApproval))
                throw new MediaWorkflowException("The assignee has no Shoot Schedule permission.");

            request.AssigneeId = assignee;
            request.ScheduledDate = scheduledDate;
            Transition(request, MediaRequestStatus.Scheduled, newDate: scheduledDate, note: note);
            await SyncFollowUpAsync(request, followUpDate: scheduledDate);
            await _db.SaveChangesAsync();

            await NotifyAsync(new[] { request.RequestedBy, assignee }.Where(id => id != userId), ENotificationType.MediaShootScheduled,
                "Shoot scheduled", $"{await PropertyLabelAsync(request.ProductId)} — shoot on {FormatDate(scheduledDate)}.", request.Id);
            return request;
        }

        public async Task<MediaRequest> RescheduleAsync(ClaimsPrincipal actor, int requestId, long scheduledDate, string reason)
        {
            var userId = await RequireAsync(actor, MediaContentKeys.ShootApproval);
            RequireText(reason, "A reason is required to reschedule.");
            var request = await LoadAsync(requestId);
            if (request.Status != MediaRequestStatus.Scheduled && request.Status != MediaRequestStatus.ReshootRequested)
                throw new MediaWorkflowException("Only a scheduled shoot or a re-shoot can be rescheduled.", 409);

            var oldDate = request.ScheduledDate;
            request.ScheduledDate = scheduledDate;
            request.AssigneeId ??= userId;
            Transition(request, MediaRequestStatus.Scheduled, oldDate: oldDate, newDate: scheduledDate, reason: reason);
            await SyncFollowUpAsync(request, followUpDate: scheduledDate);
            await _db.SaveChangesAsync();

            await NotifyAsync(new[] { request.RequestedBy }, ENotificationType.MediaShootScheduled,
                "Shoot rescheduled", $"{await PropertyLabelAsync(request.ProductId)} — moved to {FormatDate(scheduledDate)}: {reason}", request.Id);
            return request;
        }

        public async Task<MediaRequest> RejectAsync(ClaimsPrincipal actor, int requestId, string reason)
        {
            await RequireAsync(actor, MediaContentKeys.ShootApproval);
            RequireText(reason, "A reason is required to reject.");
            var request = await LoadAsync(requestId);

            Transition(request, MediaRequestStatus.Rejected, reason: reason);
            await SyncFollowUpAsync(request, complete: true, note: $"Shoot request rejected: {reason}");
            await _db.SaveChangesAsync();

            await NotifyAsync(new[] { request.RequestedBy }, ENotificationType.MediaShootScheduled,
                "Shoot request rejected", $"{await PropertyLabelAsync(request.ProductId)}: {reason}", request.Id);
            return request;
        }

        public async Task<MediaRequest> MarkShootDoneAsync(ClaimsPrincipal actor, int requestId, long doneDate, string? rawMediaLink, string? note)
        {
            await RequireAsync(actor, MediaContentKeys.ShootApproval);
            if (doneDate > DateTimeOffset.UtcNow.AddMinutes(5).ToUnixTimeMilliseconds())
                throw new MediaWorkflowException("The shoot date can't be in the future.");

            var request = await LoadAsync(requestId);
            request.ShootDoneAt = doneDate;
            request.RawMediaLink = rawMediaLink ?? request.RawMediaLink;
            Transition(request, MediaRequestStatus.ShootDone, newDate: doneDate, note: note);
            // Completing the linked follow-up keeps the existing Picture & Video report counts correct.
            await SyncFollowUpAsync(request, complete: true, note: note ?? "Shoot done");
            await _db.SaveChangesAsync();

            var recipients = (await _actors.GetWritersAsync(MediaContentKeys.PiCode)).Append(request.RequestedBy);
            await NotifyAsync(recipients, ENotificationType.MediaShootDone,
                "Shoot done — PI code needed", $"{await PropertyLabelAsync(request.ProductId)} was shot on {FormatDate(doneDate)}.", request.Id);
            return request;
        }

        /// QC or an editor sends unusable footage back to the shooter, who then reschedules.
        public async Task<MediaRequest> SendBackAsync(ClaimsPrincipal actor, int requestId, string reason)
        {
            RequireText(reason, "A reason is required to request a re-shoot.");
            var request = await LoadAsync(requestId);

            var allowed = await _permissions.HasAsync(actor, MediaContentKeys.PiCode, EPermissionType.Write)
                       || await _permissions.HasAsync(actor, MediaContentKeys.EditPhoto, EPermissionType.Write)
                       || await _permissions.HasAsync(actor, MediaContentKeys.EditVideo, EPermissionType.Write);
            if (!allowed) throw new MediaWorkflowException("You don't have permission to request a re-shoot.", 403);
            if (request.Kind == MediaRequestKind.EditOnly)
                throw new MediaWorkflowException("This is an edit-only request — the shoot was done earlier, so it can't be sent back for a re-shoot.", 409);
            if (!ReshootableStatuses.Contains(request.Status))
                throw new MediaWorkflowException("A re-shoot can only be requested after the shoot and before editing is done.", 409);

            request.ReshootCount++;
            request.ShootDoneAt = null;
            foreach (var task in await _db.MediaEditTasks.Where(t => t.RequestId == request.Id && t.Status != MediaEditTaskStatus.Done).ToListAsync())
            {
                task.Status = MediaEditTaskStatus.Pending;
                task.EstStartAt = null;
                task.EstCompleteAt = null;
            }
            Transition(request, MediaRequestStatus.ReshootRequested, reason: reason);
            await SyncFollowUpAsync(request, reopen: true);
            await _db.SaveChangesAsync();

            var recipients = new List<int> { request.RequestedBy };
            if (request.AssigneeId.HasValue) recipients.Add(request.AssigneeId.Value);
            else recipients.AddRange(await _actors.GetWritersAsync(MediaContentKeys.ShootApproval));
            recipients.AddRange(await _actors.GetWritersAsync(MediaContentKeys.PiCode));

            await NotifyAsync(recipients.Where(id => id != ActorId(actor)), ENotificationType.MediaReshootRequested,
                "Re-shoot requested", $"{await PropertyLabelAsync(request.ProductId)}: {reason}", request.Id);
            return request;
        }

        // ── Step 3: QC ───────────────────────────────────────────────────────────

        public async Task<MediaRequest> AssignPiCodeAsync(ClaimsPrincipal actor, int requestId, string piCode)
        {
            await RequireAsync(actor, MediaContentKeys.PiCode);
            var request = await LoadAsync(requestId);
            if (request.Status != MediaRequestStatus.ShootDone)
                throw new MediaWorkflowException("The PI code is entered once the shoot is done.", 409);

            var code = NormalizePiCode(piCode);
            if (await IsPiCodeTakenAsync(code, request.ProductId))
                throw new MediaWorkflowException($"PI code \"{code}\" is already used by another property.", 409);

            var product = await _db.ProductBasicInfo.FirstAsync(p => p.Id == request.ProductId);
            var oldCode = product.PropertyId;
            product.PropertyId = code;

            var tasks = await CreateEditTasksAsync(request);
            Transition(request, MediaRequestStatus.PiCodeAssigned, note: oldCode != null && oldCode != code ? $"PI code {oldCode} → {code}" : $"PI code {code}");
            await _db.SaveChangesAsync();

            var label = await PropertyLabelAsync(request.ProductId);
            foreach (var task in tasks)
            {
                var key = task.Kind == MediaEditKind.Photo ? MediaContentKeys.EditPhoto : MediaContentKeys.EditVideo;
                var editors = task.AssigneeId.HasValue ? new List<int> { task.AssigneeId.Value } : await _actors.GetWritersAsync(key);
                await NotifyAsync(editors, ENotificationType.MediaPiCodeAssigned,
                    $"{task.Kind} editing — estimate needed", $"{label} ({code}) is ready for {task.Kind.ToString().ToLower()} editing.", request.Id);
            }
            await NotifyAsync(await _actors.GetWritersAsync(MediaContentKeys.AdCampaign), ENotificationType.MediaPiCodeAssigned,
                "New property in production", $"{label} ({code}) — plan its ad campaign once editors give estimates.", request.Id);

            return request;
        }

        // ── Step 4: Creative / Visual designer ──────────────────────────────────

        public async Task<MediaEditTask> SetEstimateAsync(ClaimsPrincipal actor, int taskId, long estStartAt, long estCompleteAt)
        {
            if (estCompleteAt <= estStartAt) throw new MediaWorkflowException("The completion time must be after the start time.");

            var task = await LoadTaskAsync(taskId);
            var userId = await RequireEditorAsync(actor, task);
            if (task.Status == MediaEditTaskStatus.Done) throw new MediaWorkflowException("This task is already done.", 409);

            var request = await LoadAsync(task.RequestId);
            if (request.Status != MediaRequestStatus.PiCodeAssigned && request.Status != MediaRequestStatus.EditingScheduled)
                throw new MediaWorkflowException("Estimates can be given once the PI code is assigned.", 409);

            task.AssigneeId ??= userId;
            task.EstStartAt = estStartAt;
            task.EstCompleteAt = estCompleteAt;
            task.Status = MediaEditTaskStatus.Scheduled;
            AddLog(request, request.Status, request.Status, newDate: estCompleteAt, note: $"{task.Kind} editing estimated {FormatDate(estStartAt)} → {FormatDate(estCompleteAt)}");

            var allTasks = await _db.MediaEditTasks.Where(t => t.RequestId == request.Id).ToListAsync();
            if (request.Status == MediaRequestStatus.PiCodeAssigned && allTasks.All(t => t.EstCompleteAt.HasValue))
                Transition(request, MediaRequestStatus.EditingScheduled);

            await _db.SaveChangesAsync();

            await NotifyAsync((await _actors.GetWritersAsync(MediaContentKeys.AdCampaign)).Append(request.RequestedBy), ENotificationType.MediaEditDue,
                $"{task.Kind} editing scheduled", $"{await PropertyLabelAsync(request.ProductId)} — ready by {FormatDate(estCompleteAt)}.", request.Id);
            return task;
        }

        public async Task<MediaEditTask> CompleteEditTaskAsync(ClaimsPrincipal actor, int taskId, string? outputLink, string? note)
        {
            var task = await LoadTaskAsync(taskId);
            var userId = await RequireEditorAsync(actor, task);
            if (task.Status == MediaEditTaskStatus.Done) throw new MediaWorkflowException("This task is already done.", 409);
            if (task.Status != MediaEditTaskStatus.Scheduled) throw new MediaWorkflowException("Give an estimate before marking the task done.", 409);
            // The YouTube / Drive link is optional for both photo and video edits.
            if (!string.IsNullOrWhiteSpace(outputLink) && outputLink.Trim().Length > 1000)
                throw new MediaWorkflowException("The link is too long (1000 characters at most).");

            var request = await LoadAsync(task.RequestId);
            task.AssigneeId ??= userId;
            task.Status = MediaEditTaskStatus.Done;
            task.CompletedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            task.OutputLink = string.IsNullOrWhiteSpace(outputLink) ? task.OutputLink : outputLink.Trim();
            task.Remarks = note ?? task.Remarks;
            AddLog(request, request.Status, request.Status, note: $"{task.Kind} editing done");

            var allDone = await _db.MediaEditTasks.Where(t => t.RequestId == request.Id && t.Id != task.Id).AllAsync(t => t.Status == MediaEditTaskStatus.Done);
            if (allDone && request.Status == MediaRequestStatus.EditingScheduled)
                Transition(request, MediaRequestStatus.EditingDone);

            await _db.SaveChangesAsync();

            var label = await PropertyLabelAsync(request.ProductId);
            // every finished edit goes to SEO's "posts to publish" queue (they post it or skip it)
            await _publish.OnEditTaskDoneAsync(task, request, label);

            if (request.Status == MediaRequestStatus.EditingDone)
            {
                await NotifyAsync(new[] { request.RequestedBy }, ENotificationType.MediaEditingDone,
                    "Editing done — upload media", $"{label}: upload the final pictures/video and send the onboard request.", request.Id);
                await NotifyAsync(await _actors.GetWritersAsync(MediaContentKeys.AdCampaign), ENotificationType.MediaEditingDone,
                    "Editing done — ready to publish ads", label, request.Id);
            }
            return task;
        }

        // ── Steps 6/7: hooks into the existing onboarding endpoints ──────────────

        /// Saving the property's photos/video after editing is the upload step: no extra "mark uploaded" click.
        /// Needs a picture when the shoot included photos and a video when it included video.
        public async Task OnMediaUploadedAsync(int productId)
        {
            var request = await _db.MediaRequests.FirstOrDefaultAsync(r => r.ProductId == productId && r.Status == MediaRequestStatus.EditingDone);
            if (request == null) return;

            var kinds = await _db.ProductImageVideo.Where(m => m.PropertyId == productId).Select(m => m.MediaType).Distinct().ToListAsync();
            var hasPhoto = kinds.Contains(FileType.Image) || kinds.Contains(FileType.Thumbnail);
            var hasVideo = kinds.Contains(FileType.Video);
            if (request.ShootType.HasFlag(MediaShootType.Photo) && !hasPhoto) return;
            if (request.ShootType.HasFlag(MediaShootType.Video) && !hasVideo) return;

            Transition(request, MediaRequestStatus.MediaUploaded, note: "Photos/video uploaded");
            await _db.SaveChangesAsync();

            await NotifyAsync(await _actors.GetWritersAsync(MediaContentKeys.PiCode), ENotificationType.MediaEditingDone,
                "Media uploaded — ready to onboard", await PropertyLabelAsync(productId), request.Id);
        }

        public Task OnOnboardRequestedAsync(int productId) =>
            HookAsync(productId, MediaRequestStatus.EditingDone, MediaRequestStatus.MediaUploaded, "Media uploaded, onboard requested");

        public Task OnOnboardRejectedAsync(int productId) =>
            HookAsync(productId, MediaRequestStatus.MediaUploaded, MediaRequestStatus.EditingDone, "Onboard rejected");

        public Task OnOnboardApprovedAsync(int productId) =>
            HookAsync(productId, MediaRequestStatus.MediaUploaded, MediaRequestStatus.Completed, "Onboarded");

        private async Task HookAsync(int productId, MediaRequestStatus from, MediaRequestStatus to, string note)
        {
            var request = await _db.MediaRequests.FirstOrDefaultAsync(r => r.ProductId == productId && r.Status == from);
            if (request == null) return; // property was never in the media workflow

            Transition(request, to, note: note);
            await _db.SaveChangesAsync();
        }

        // ── PI code helpers ──────────────────────────────────────────────────────

        public Task<bool> IsPiCodeTakenAsync(string piCode, int? exceptProductId = null)
        {
            var code = NormalizePiCode(piCode);
            return _db.ProductBasicInfo.AnyAsync(p => p.PropertyId == code && (exceptProductId == null || p.Id != exceptProductId));
        }

        public async Task<string> SuggestNextPiCodeAsync()
        {
            var codes = await _db.ProductBasicInfo.Where(p => p.PropertyId != null && p.PropertyId.StartsWith("PI")).Select(p => p.PropertyId!).ToListAsync();
            var max = codes.Select(c => Regex.Match(c, @"\d+")).Where(m => m.Success).Select(m => int.Parse(m.Value)).DefaultIfEmpty(0).Max();
            return $"PI {max + 1}";
        }

        /// "pi745", " PI  745 " → "PI 745". Letters prefix, one space, digits; anything else is rejected.
        public static string NormalizePiCode(string? raw)
        {
            var m = Regex.Match((raw ?? "").Trim(), @"^([A-Za-z]{1,10})\s*-?\s*(\d{1,10})$");
            if (!m.Success) throw new MediaWorkflowException("PI code must look like \"PI 745\".");
            return $"{m.Groups[1].Value.ToUpperInvariant()} {m.Groups[2].Value}";
        }

        // ── Internals ────────────────────────────────────────────────────────────

        private static MediaRequest NewRequest(int productId, int userId, CreateMediaRequestInput input) => new()
        {
            ProductId = productId,
            RequestedBy = userId,
            CreatedBy = userId,
            Priority = input.Priority,
            ShootType = input.ShootType == 0 ? MediaShootType.Both : input.ShootType,
            PlanNote = input.PlanNote,
            PreferredDate = input.PreferredDate,
            Remarks = input.Remarks,
            Kind = input.Kind,
            Status = MediaRequestStatus.Requested,
            StatusChangedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
        };

        private async Task EnsureNoOpenRequestAsync(int productId)
        {
            if (await HasOpenRequestAsync(productId))
                throw new MediaWorkflowException("This property already has an open shoot request.", 409);
        }

        private void Transition(MediaRequest request, MediaRequestStatus to, long? oldDate = null, long? newDate = null, string? reason = null, string? note = null)
        {
            if (!AllowedNext.TryGetValue(request.Status, out var next) || !next.Contains(to))
                throw new MediaWorkflowException($"Can't move a request from {request.Status} to {to}.", 409);

            AddLog(request, request.Status, to, oldDate, newDate, reason, note);
            request.Status = to;
            request.StatusChangedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        }

        private void AddLog(MediaRequest request, MediaRequestStatus? from, MediaRequestStatus to, long? oldDate = null, long? newDate = null, string? reason = null, string? note = null)
        {
            _db.MediaRequestLogs.Add(new MediaRequestLog
            {
                RequestId = request.Id,
                Request = request.Id == 0 ? request : null,
                FromStatus = from,
                ToStatus = to,
                OldDate = oldDate,
                NewDate = newDate,
                Reason = reason,
                Note = note,
            });
        }

        private async Task<List<MediaEditTask>> CreateEditTasksAsync(MediaRequest request)
        {
            var existing = await _db.MediaEditTasks.Where(t => t.RequestId == request.Id).ToListAsync();
            var created = new List<MediaEditTask>();

            foreach (var kind in new[] { MediaEditKind.Photo, MediaEditKind.Video })
            {
                var flag = kind == MediaEditKind.Photo ? MediaShootType.Photo : MediaShootType.Video;
                if (!request.ShootType.HasFlag(flag)) continue;

                // After a re-shoot the task already exists (reset to Pending) — reuse it.
                var task = existing.FirstOrDefault(t => t.Kind == kind);
                if (task == null)
                {
                    var editors = await _actors.GetWritersAsync(kind == MediaEditKind.Photo ? MediaContentKeys.EditPhoto : MediaContentKeys.EditVideo);
                    task = new MediaEditTask
                    {
                        RequestId = request.Id,
                        Kind = kind,
                        AssigneeId = editors.Count == 1 ? editors[0] : null,
                        Status = MediaEditTaskStatus.Pending,
                    };
                    _db.MediaEditTasks.Add(task);
                }
                created.Add(task);
            }
            return created;
        }

        /// Keeps the linked "Picture & Video" follow-up in step with the request (dates, completion).
        private async Task SyncFollowUpAsync(MediaRequest request, long? followUpDate = null, bool complete = false, bool reopen = false, string? note = null)
        {
            if (request.FollowUpId == null) return;
            var followUp = await _db.ProductFollowUp.FirstOrDefaultAsync(f => f.Id == request.FollowUpId);
            if (followUp == null) return;

            if (followUpDate.HasValue) followUp.FollowUpDate = followUpDate.Value;
            // Already closed by hand: keep the user's own completion note.
            if (complete && !followUp.isCompleted)
            {
                followUp.isCompleted = true;
                followUp.CompletedNote = note;
            }
            if (reopen)
            {
                // Re-shoot: the earlier completion stays counted in history via the log; the follow-up is due again.
                followUp.isCompleted = false;
                followUp.CompletedNote = null;
            }
        }

        private async Task<MediaRequest> LoadAsync(int requestId) =>
            await _db.MediaRequests.FirstOrDefaultAsync(r => r.Id == requestId)
            ?? throw new MediaWorkflowException("Shoot request not found.", 404);

        private async Task<MediaEditTask> LoadTaskAsync(int taskId) =>
            await _db.MediaEditTasks.FirstOrDefaultAsync(t => t.Id == taskId)
            ?? throw new MediaWorkflowException("Editing task not found.", 404);

        private async Task<int> RequireAsync(ClaimsPrincipal actor, string contentKey)
        {
            var userId = ActorId(actor);
            if (!await _permissions.HasAsync(actor, contentKey, EPermissionType.Write))
                throw new MediaWorkflowException("You don't have permission for this action.", 403);
            return userId;
        }

        /// Editors act only on their own kind of task, and only on a task that is unclaimed or theirs.
        private async Task<int> RequireEditorAsync(ClaimsPrincipal actor, MediaEditTask task)
        {
            var key = task.Kind == MediaEditKind.Photo ? MediaContentKeys.EditPhoto : MediaContentKeys.EditVideo;
            var userId = await RequireAsync(actor, key);
            if (task.AssigneeId.HasValue && task.AssigneeId != userId && !IsSuper(actor))
                throw new MediaWorkflowException("This task is assigned to another editor.", 403);
            return userId;
        }

        private bool IsSuper(ClaimsPrincipal actor)
        {
            var id = ActorId(actor);
            return _db.Users.Any(u => u.Id == id && u.IsSuper == true);
        }

        private static int ActorId(ClaimsPrincipal actor) =>
            int.TryParse(actor.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id)
                ? id
                : throw new MediaWorkflowException("Unauthorized User", 401);

        private static void RequireText(string? value, string message)
        {
            if (string.IsNullOrWhiteSpace(value)) throw new MediaWorkflowException(message);
        }

        private async Task<string> PropertyLabelAsync(int productId)
        {
            var p = await _db.ProductBasicInfo.AsNoTracking()
                .Where(x => x.Id == productId)
                .Select(x => new { x.PropertyId, x.HouseNo, x.Road, Area = x.Area != null ? x.Area.Name : null })
                .FirstOrDefaultAsync();
            if (p == null) return $"Property #{productId}";

            var address = string.Join(", ", new[] { $"House {p.HouseNo}", p.Road, p.Area }.Where(s => !string.IsNullOrWhiteSpace(s)));
            return string.IsNullOrWhiteSpace(p.PropertyId) ? address : $"{p.PropertyId} · {address}";
        }

        private static string FormatDate(long unixMs) =>
            DateTimeOffset.FromUnixTimeMilliseconds(unixMs).ToOffset(TimeSpan.FromHours(6)).ToString("dd MMM yyyy, h:mm tt"); // Asia/Dhaka

        private Task NotifyAsync(IEnumerable<int> userIds, ENotificationType type, string title, string message, int requestId) =>
            _notifications.NotifyUsersAsync(userIds, type, title, message, $"{RequestLink}?id={requestId}", requestId);
    }
}
