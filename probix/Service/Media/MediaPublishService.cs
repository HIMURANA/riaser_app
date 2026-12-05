using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Media;
using ProBix.Entity.Notification;
using System.Security.Claims;
using System.Text.Json;

namespace ProBix.Service.Media
{
    public record MediaPublishRow(
        int Id, int Kind, string Title, string? OutputLink, int? RequestId, int? ProductId, int? WorkItemId,
        string? EditorName, long EditedAt, int Status, int Platforms, Dictionary<string, string> PostLinks,
        string? Note, string? HandlerName, long? HandledAt,
        /// Planned work only: "PI-745 · House 5, Road 3, Bashundhara" of the property chosen when it was marked done.
        string? ProductLabel = null,
        /// Planned work only: the remark written when it was marked done.
        string? EditorNote = null);

    public record MediaPublishCounts(int Pending, int Posted, int Skipped);

    public record MediaPublishList(MediaPublishCounts Counts, IReadOnlyList<MediaPublishRow> Items);

    /// The "post it on social media" step that follows editing. SEO (writers of the ad_campaign permission) sees every
    /// finished edit and either marks where it was posted or skips it. The same queue serves both sources of edits:
    /// a shoot request's edit tasks and planned Photo edit / Video edit work on the media calendar.
    public interface IMediaPublishService
    {
        /// Call after an edit task is saved as Done. Creates the post task (or refreshes a pending one) and notifies SEO.
        Task OnEditTaskDoneAsync(MediaEditTask task, MediaRequest request, string propertyLabel);

        /// Call after a calendar work item's status is saved. Done photo edit / video edit / design -> post task; moved back -> the
        /// pending post task is removed (posted and skipped ones stay as history).
        Task OnWorkItemStatusChangedAsync(MediaWorkItem item);

        Task<MediaPublishList> ListAsync(ClaimsPrincipal actor, MediaPublishStatus status, int take);
        Task MarkPostedAsync(ClaimsPrincipal actor, int id, MediaPublishPlatform platforms, Dictionary<string, string>? links, string? note);
        Task SkipAsync(ClaimsPrincipal actor, int id, string reason);
        Task ReopenAsync(ClaimsPrincipal actor, int id);
    }

    public class MediaPublishService : IMediaPublishService
    {
        /// SEO: the people who run the ad campaigns also post the edited media.
        private const string SeoKey = MediaContentKeys.AdCampaign;
        private const string PanelLink = "/";
        private const MediaPublishPlatform AllPlatforms =
            MediaPublishPlatform.Facebook | MediaPublishPlatform.Instagram | MediaPublishPlatform.YouTube |
            MediaPublishPlatform.TikTok | MediaPublishPlatform.LinkedIn | MediaPublishPlatform.Website;

        private readonly AppDbContext _db;
        private readonly IMenuPermissionChecker _permissions;
        private readonly IMediaActorResolver _actors;
        private readonly INotificationService _notifications;

        public MediaPublishService(AppDbContext db, IMenuPermissionChecker permissions, IMediaActorResolver actors, INotificationService notifications)
        {
            _db = db;
            _permissions = permissions;
            _actors = actors;
            _notifications = notifications;
        }

        /// Calendar work whose finished output SEO posts: photo edits, video edits and designs.
        public static bool GoesToSeo(MediaWorkKind kind) =>
            kind == MediaWorkKind.PhotoEdit || kind == MediaWorkKind.VideoEdit || kind == MediaWorkKind.Design;

        // ── Created by the editing steps ─────────────────────────────────────────

        public async Task OnEditTaskDoneAsync(MediaEditTask task, MediaRequest request, string propertyLabel)
        {
            // A re-shoot makes the editor finish the same task again: refresh the waiting post task, or start a new
            // one when the earlier output was already posted / skipped (the new edit is new content).
            var pending = await _db.MediaPublishTasks.FirstOrDefaultAsync(p => p.EditTaskId == task.Id && p.Status == MediaPublishStatus.Pending);
            if (pending == null)
            {
                pending = new MediaPublishTask { EditTaskId = task.Id, Kind = task.Kind };
                _db.MediaPublishTasks.Add(pending);
            }
            pending.RequestId = request.Id;
            pending.ProductId = request.ProductId;
            pending.Title = Clip(propertyLabel, 300);
            pending.OutputLink = task.OutputLink;
            pending.EditorId = task.AssigneeId;
            pending.EditedAt = task.CompletedAt ?? Now();
            await _db.SaveChangesAsync();

            await NotifySeoAsync(pending);
        }

        public async Task OnWorkItemStatusChangedAsync(MediaWorkItem item)
        {
            if (!GoesToSeo(item.Kind)) return;

            var pending = await _db.MediaPublishTasks.FirstOrDefaultAsync(p => p.WorkItemId == item.Id && p.Status == MediaPublishStatus.Pending);
            if (item.Status != MediaWorkStatus.Done)
            {
                if (pending != null)
                {
                    _db.MediaPublishTasks.Remove(pending);
                    await _db.SaveChangesAsync();
                }
                return;
            }

            // Done again after it was already posted / skipped: nothing new to post.
            if (pending == null && await _db.MediaPublishTasks.AnyAsync(p => p.WorkItemId == item.Id)) return;

            var isNew = pending == null;
            pending ??= new MediaPublishTask { WorkItemId = item.Id };
            if (isNew) _db.MediaPublishTasks.Add(pending);
            pending.Kind = item.Kind switch
            {
                MediaWorkKind.PhotoEdit => MediaEditKind.Photo,
                MediaWorkKind.Design => MediaEditKind.Design,
                _ => MediaEditKind.Video,
            };
            pending.Title = Clip(item.Title, 300);
            pending.ProductId = item.ProductId;
            pending.OutputLink = item.OutputLink;
            pending.EditorId = item.AssigneeId;
            pending.EditedAt = item.CompletedAt ?? Now();
            await _db.SaveChangesAsync();

            if (isNew) await NotifySeoAsync(pending);
        }

        // ── SEO panel ────────────────────────────────────────────────────────────

        public async Task<MediaPublishList> ListAsync(ClaimsPrincipal actor, MediaPublishStatus status, int take)
        {
            await RequireAsync(actor, EPermissionType.Read);
            take = Math.Clamp(take, 1, 200);

            var byStatus = await _db.MediaPublishTasks.AsNoTracking().GroupBy(p => p.Status).Select(g => new { g.Key, Count = g.Count() }).ToListAsync();
            int Count(MediaPublishStatus s) => byStatus.FirstOrDefault(x => x.Key == s)?.Count ?? 0;

            var query = _db.MediaPublishTasks.AsNoTracking().Where(p => p.Status == status);
            // waiting work: oldest first (post it first); history: newest first
            query = status == MediaPublishStatus.Pending ? query.OrderBy(p => p.EditedAt) : query.OrderByDescending(p => p.HandledAt);

            var rows = await query.Take(take).Select(p => new
            {
                p.Id, p.Kind, p.Title, p.OutputLink, p.RequestId, p.ProductId, p.WorkItemId,
                EditorName = p.Editor != null ? p.Editor.Name : null,
                p.EditedAt, p.Status, p.Platforms, p.PostLinks, p.Note,
                HandlerName = p.Handler != null ? p.Handler.Name : null,
                p.HandledAt,
                EditorNote = p.WorkItem != null ? p.WorkItem.DoneNote : null,
            }).ToListAsync();

            // Planned work carries its own title, so the property it is about is shown beside it.
            var productIds = rows.Where(p => p.WorkItemId != null && p.ProductId != null).Select(p => p.ProductId!.Value).Distinct().ToList();
            var products = productIds.Count == 0
                ? new Dictionary<int, string>()
                : (await _db.ProductBasicInfo.AsNoTracking().Where(x => productIds.Contains(x.Id))
                    .Select(x => new { x.Id, x.PropertyId, x.HouseNo, x.Road, Area = x.Area != null ? x.Area.Name : null }).ToListAsync())
                    .ToDictionary(x => x.Id, x =>
                    {
                        var address = string.Join(", ", new[] { string.IsNullOrWhiteSpace(x.HouseNo) ? null : $"House {x.HouseNo}", x.Road, x.Area }.Where(s => !string.IsNullOrWhiteSpace(s)));
                        var code = string.IsNullOrWhiteSpace(x.PropertyId) ? $"#{x.Id}" : x.PropertyId;
                        return address.Length > 0 ? $"{code} · {address}" : code;
                    });

            var items = rows.Select(p => new MediaPublishRow(
                p.Id, (int)p.Kind, p.Title, p.OutputLink, p.RequestId, p.ProductId, p.WorkItemId, p.EditorName, p.EditedAt,
                (int)p.Status, (int)p.Platforms, ParseLinks(p.PostLinks), p.Note, p.HandlerName, p.HandledAt,
                p.ProductId != null && products.TryGetValue(p.ProductId.Value, out var label) ? label : null, p.EditorNote)).ToList();

            return new MediaPublishList(new MediaPublishCounts(Count(MediaPublishStatus.Pending), Count(MediaPublishStatus.Posted), Count(MediaPublishStatus.Skipped)), items);
        }

        public async Task MarkPostedAsync(ClaimsPrincipal actor, int id, MediaPublishPlatform platforms, Dictionary<string, string>? links, string? note)
        {
            var userId = await RequireAsync(actor, EPermissionType.Write);
            var task = await LoadAsync(id);
            if (task.Status == MediaPublishStatus.Skipped) throw new MediaWorkflowException("This item was skipped. Reopen it first.", 409);

            platforms &= AllPlatforms;
            if (platforms == MediaPublishPlatform.None) throw new MediaWorkflowException("Tick at least one place where it was posted.");

            // keep only links of ticked platforms, and only real web addresses
            var clean = new Dictionary<string, string>();
            foreach (var (key, value) in links ?? new Dictionary<string, string>())
            {
                if (!int.TryParse(key, out var bit) || !platforms.HasFlag((MediaPublishPlatform)bit) || string.IsNullOrWhiteSpace(value)) continue;
                var url = value.Trim();
                if (url.Length > 500 || !Uri.TryCreate(url, UriKind.Absolute, out var parsed) || (parsed.Scheme != Uri.UriSchemeHttp && parsed.Scheme != Uri.UriSchemeHttps))
                    throw new MediaWorkflowException($"The {(MediaPublishPlatform)bit} link is not a valid web address.");
                clean[key] = url;
            }

            task.Status = MediaPublishStatus.Posted;
            task.Platforms = platforms;
            task.PostLinks = clean.Count > 0 ? JsonSerializer.Serialize(clean) : null;
            task.Note = Clip(note?.Trim(), 500);
            task.HandledBy = userId;
            task.HandledAt = Now();
            await LogAsync(task, $"{task.Kind} posted on {PlatformNames(platforms)}");
            await _db.SaveChangesAsync();
        }

        public async Task SkipAsync(ClaimsPrincipal actor, int id, string reason)
        {
            var userId = await RequireAsync(actor, EPermissionType.Write);
            if (string.IsNullOrWhiteSpace(reason)) throw new MediaWorkflowException("Say why this needs no post.");
            var task = await LoadAsync(id);
            if (task.Status != MediaPublishStatus.Pending) throw new MediaWorkflowException("Only a waiting item can be skipped.", 409);

            task.Status = MediaPublishStatus.Skipped;
            task.Platforms = MediaPublishPlatform.None;
            task.PostLinks = null;
            task.Note = Clip(reason.Trim(), 500);
            task.HandledBy = userId;
            task.HandledAt = Now();
            await LogAsync(task, $"{task.Kind} post skipped: {task.Note}");
            await _db.SaveChangesAsync();
        }

        public async Task ReopenAsync(ClaimsPrincipal actor, int id)
        {
            await RequireAsync(actor, EPermissionType.Write);
            var task = await LoadAsync(id);
            if (task.Status == MediaPublishStatus.Pending) return;

            task.Status = MediaPublishStatus.Pending;
            task.Platforms = MediaPublishPlatform.None;
            task.PostLinks = null;
            task.Note = null;
            task.HandledBy = null;
            task.HandledAt = null;
            await LogAsync(task, $"{task.Kind} post reopened");
            await _db.SaveChangesAsync();
        }

        // ── Internals ────────────────────────────────────────────────────────────

        private async Task<int> RequireAsync(ClaimsPrincipal actor, EPermissionType type)
        {
            if (!int.TryParse(actor.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var userId))
                throw new MediaWorkflowException("Unauthorized User", 401);
            if (!await _permissions.HasAsync(actor, SeoKey, type))
                throw new MediaWorkflowException("You don't have permission for this action.", 403);
            return userId;
        }

        private async Task<MediaPublishTask> LoadAsync(int id) =>
            await _db.MediaPublishTasks.FirstOrDefaultAsync(p => p.Id == id) ?? throw new MediaWorkflowException("Post item not found.", 404);

        /// Shoot requests show the posting step in their own timeline (status unchanged).
        private async Task LogAsync(MediaPublishTask task, string note)
        {
            if (task.RequestId == null) return;
            var status = await _db.MediaRequests.Where(r => r.Id == task.RequestId).Select(r => (MediaRequestStatus?)r.Status).FirstOrDefaultAsync();
            if (status == null) return;
            _db.MediaRequestLogs.Add(new MediaRequestLog { RequestId = task.RequestId.Value, FromStatus = status, ToStatus = status.Value, Note = Clip(note, 1000) });
        }

        private async Task NotifySeoAsync(MediaPublishTask task) =>
            await _notifications.NotifyUsersAsync(await _actors.GetWritersAsync(SeoKey), ENotificationType.MediaEditingDone,
                $"{task.Kind} ready to post", $"{task.Title} — post it on social media, or skip it.", PanelLink, task.RequestId);

        private static Dictionary<string, string> ParseLinks(string? json)
        {
            if (string.IsNullOrWhiteSpace(json)) return new Dictionary<string, string>();
            try { return JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? new Dictionary<string, string>(); }
            catch (JsonException) { return new Dictionary<string, string>(); }
        }

        private static string PlatformNames(MediaPublishPlatform platforms) =>
            string.Join(", ", Enum.GetValues<MediaPublishPlatform>().Where(p => p != MediaPublishPlatform.None && platforms.HasFlag(p)));

        [return: System.Diagnostics.CodeAnalysis.NotNullIfNotNull(nameof(value))]
        private static string? Clip(string? value, int max) => value == null || value.Length <= max ? value : value[..max];

        private static long Now() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    }
}
