using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Media;
using ProBix.Repository;
using ProBix.Service;
using ProBix.Service.Media;
using ProBix.Service.Access;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace ProBix.Controllers.Media
{
    /// Work planned directly on the media calendar, with no property request behind it. Two groups:
    ///  - shoots and photo / video editing a person plans through the permission that makes them part of the property
    ///    workflow (branding video shoots, an editor's own projects);
    ///  - everyday team work (design, content, social posts, ads, live, planning, calls and follow-up, events...) that any
    ///    marketing member plans for themselves with the Media Calendar permission. A manager can plan it for others.
    /// Together they give the marketing report one record of what each member did each day.
    [Route("api/media-work")]
    [ApiController]
    [Authorize]
    public class MediaWorkController : ControllerBase
    {

        private readonly AppDbContext _db;
        private readonly IMenuPermissionChecker _permissions;
        private readonly IMediaActorResolver _actors;
        private readonly IUserRepository _users;
        private readonly IMediaPublishService _publish;
        private readonly ILogger<MediaWorkController> _logger;

        public MediaWorkController(AppDbContext db, IMenuPermissionChecker permissions, IMediaActorResolver actors, IUserRepository users, IMediaPublishService publish, ILogger<MediaWorkController> logger)
        {
            _db = db;
            _permissions = permissions;
            _actors = actors;
            _users = users;
            _publish = publish;
            _logger = logger;
        }

        public class WorkSaveRequest
        {
            [Required, MaxLength(200)] public string Title { get; set; } = string.Empty;
            [MaxLength(2000)] public string? Description { get; set; }
            public MediaWorkKind Kind { get; set; }
            public long StartAt { get; set; }
            public long? EndAt { get; set; }
            /// How many things the plan covers (10 designs, 4 lives...). Optional.
            [Range(1, 10000)] public int? Quantity { get; set; }
            /// Defaults to the caller.
            public int? AssigneeId { get; set; }
        }

        /// ProductId / OutputLink / Note are read only when the status is Done: the answers of the "Mark done" pop-up.
        public record StatusBody(MediaWorkStatus Status, int? ProductId = null, string? OutputLink = null, string? Note = null);

        /// Kinds the caller may plan, and whether they can plan team work for other people.
        [HttpGet("kinds")]
        [PermissionCheckedInCode("checked in the action")]
        public Task<IActionResult> GetKinds() => Run(async () =>
        {
            var userId = CurrentUserId();
            var kinds = new List<int>();
            foreach (var k in Enum.GetValues<MediaWorkKind>())
                if (await _permissions.HasAsync(User, KeyFor(k), EPermissionType.Write)) kinds.Add((int)k);
            return new { kinds, manager = await IsManagerAsync(userId) };
        });

        /// People who can be given a kind of work: marketing members only (those who do that kind, for shoot / edit work).
        /// Just the caller for someone who is not SEO or QC.
        [HttpGet("assignees")]
        [PermissionCheckedInCode("checked in the action")]
        public Task<IActionResult> GetAssignees([FromQuery] MediaWorkKind kind) => Run(async () =>
        {
            var userId = CurrentUserId();
            List<int> ids;
            if (!await IsManagerAsync(userId))
                ids = new List<int> { userId };
            else if (IsTeamKind(kind))
                ids = await MarketingMembersAsync();
            else
            {
                var marketing = await MarketingMembersAsync();
                ids = (await _actors.GetWritersAsync(KeyFor(kind))).Where(marketing.Contains).ToList();
            }
            return await _db.Users.AsNoTracking().Where(u => ids.Contains(u.Id)).OrderBy(u => u.Name)
                .Select(u => new { u.Id, u.Name }).ToListAsync();
        });

        [HttpPut]
        [PermissionCheckedInCode("checked in the action")]
        public Task<IActionResult> Create([FromBody] WorkSaveRequest body) => Run(async () =>
        {
            var userId = await RequireAsync(body.Kind);
            Validate(body);
            var assignee = await ResolveAssigneeAsync(body.Kind, userId, body.AssigneeId);

            var item = new MediaWorkItem
            {
                Title = body.Title.Trim(),
                Description = body.Description?.Trim(),
                Kind = body.Kind,
                StartAt = body.StartAt,
                EndAt = body.EndAt,
                Quantity = body.Quantity,
                AssigneeId = assignee,
            };
            _db.MediaWorkItems.Add(item);
            await _db.SaveChangesAsync();
            return new { item.Id };
        });

        [HttpPatch("{id:int}")]
        [PermissionCheckedInCode("checked in the action")]
        public Task<IActionResult> Update(int id, [FromBody] WorkSaveRequest body) => Run(async () =>
        {
            var item = await LoadAsync(id);
            var userId = await RequireManageAsync(item);
            Validate(body);

            // The kind can be changed: the caller must be allowed to plan the new kind too, and whoever
            // the work is for must be able to do that kind of work.
            var kindChanged = body.Kind != item.Kind;
            if (kindChanged)
            {
                await RequireAsync(body.Kind);
                item.Kind = body.Kind;
            }
            if (kindChanged || (body.AssigneeId.HasValue && body.AssigneeId != item.AssigneeId))
                item.AssigneeId = await ResolveAssigneeAsync(item.Kind, userId, body.AssigneeId ?? item.AssigneeId);
            item.Title = body.Title.Trim();
            item.Description = body.Description?.Trim();
            item.StartAt = body.StartAt;
            item.EndAt = body.EndAt;
            item.Quantity = body.Quantity;
            await _db.SaveChangesAsync();
            return new { item.Id };
        });

        [HttpPost("{id:int}/status")]
        [PermissionCheckedInCode("checked in the action")]
        public Task<IActionResult> SetStatus(int id, [FromBody] StatusBody body) => Run(async () =>
        {
            var item = await LoadAsync(id);
            await RequireManageAsync(item);
            if (!Enum.IsDefined(body.Status)) throw new MediaWorkflowException("Unknown status.");
            if (body.Status == MediaWorkStatus.Done) await ApplyDoneDetailsAsync(item, body);
            item.Status = body.Status;
            item.CompletedAt = body.Status == MediaWorkStatus.Done ? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() : null;
            await _db.SaveChangesAsync();
            // a finished photo edit / video edit / design goes to SEO to post (or skip); moving it back withdraws the waiting post
            await _publish.OnWorkItemStatusChangedAsync(item);
            return new { item.Id };
        });

        // ── Helpers ──────────────────────────────────────────────────────────────

        /// Everything beyond shoot / photo edit / video edit is everyday team work.
        private static bool IsTeamKind(MediaWorkKind kind) => kind != MediaWorkKind.Shoot && kind != MediaWorkKind.PhotoEdit && kind != MediaWorkKind.VideoEdit;

        private static string KeyFor(MediaWorkKind kind) => kind switch
        {
            MediaWorkKind.PhotoEdit => MediaContentKeys.EditPhoto,
            MediaWorkKind.VideoEdit => MediaContentKeys.EditVideo,
            MediaWorkKind.Shoot => MediaContentKeys.ShootApproval,
            _ => MediaContentKeys.Calendar,
        };

        /// What the "Mark done" pop-up collected. Photo edit / video edit / design: a link to the finished file (SEO
        /// posts from it) and, when the work is about one property, that property. Every kind: an optional remark.
        private async Task ApplyDoneDetailsAsync(MediaWorkItem item, StatusBody body)
        {
            var note = body.Note?.Trim();
            if (note?.Length > 1000) throw new MediaWorkflowException("The remark is too long (1000 characters at most).");
            item.DoneNote = string.IsNullOrEmpty(note) ? null : note;

            if (!MediaPublishService.GoesToSeo(item.Kind)) return;

            // The Drive link is optional for every kind (photo edit, video edit, design); when given it must be a web address.
            var link = body.OutputLink?.Trim();
            if (string.IsNullOrEmpty(link))
                link = null;
            else if (link.Length > 1000 || !Uri.TryCreate(link, UriKind.Absolute, out var parsed) || (parsed.Scheme != Uri.UriSchemeHttp && parsed.Scheme != Uri.UriSchemeHttps))
                throw new MediaWorkflowException("The Drive link is not a valid web address.");
            if (body.ProductId.HasValue && !await _db.ProductBasicInfo.AsNoTracking().AnyAsync(p => p.Id == body.ProductId))
                throw new MediaWorkflowException("That product was not found.");

            item.OutputLink = link;
            item.ProductId = body.ProductId;
        }

        private static void Validate(WorkSaveRequest b)
        {
            if (string.IsNullOrWhiteSpace(b.Title)) throw new MediaWorkflowException("Give the work a title.");
            if (b.StartAt <= 0) throw new MediaWorkflowException("Pick a start time.");
            if (b.EndAt.HasValue && b.EndAt <= b.StartAt) throw new MediaWorkflowException("The end must be after the start.");
        }

        private int CurrentUserId() =>
            int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : throw new MediaWorkflowException("Unauthorized User", 401);

        private Task<List<int>> MarketingMembersAsync() => _actors.GetMarketingMembersAsync();

        /// Who plans work for other people: super users, and marketing roles that do SEO (ad campaign permission)
        /// or QC (PI code permission). Everyone else plans only their own work.
        private async Task<bool> IsManagerAsync(int userId)
        {
            if (await _db.Users.AsNoTracking().AnyAsync(u => u.Id == userId && u.IsSuper == true)) return true;
            if (!await _permissions.InPoolAsync(User, AccessKeys.PoolMarketing)) return false;
            return await _permissions.HasAsync(User, MediaContentKeys.AdCampaign, EPermissionType.Write)
                || await _permissions.HasAsync(User, MediaContentKeys.PiCode, EPermissionType.Write);
        }

        private async Task<int> ResolveAssigneeAsync(MediaWorkKind kind, int userId, int? requested)
        {
            var assignee = requested ?? userId;
            if (assignee == userId) return assignee;

            if (!await IsManagerAsync(userId)) throw new MediaWorkflowException("Only SEO and QC plan work for someone else.", 403);
            if (!(await MarketingMembersAsync()).Contains(assignee)) throw new MediaWorkflowException("That person isn't in the marketing team.");
            if (!IsTeamKind(kind) && !await _actors.IsWriterAsync(assignee, KeyFor(kind)))
                throw new MediaWorkflowException("That person doesn't do this kind of work.");
            return assignee;
        }

        private async Task<int> RequireAsync(MediaWorkKind kind)
        {
            var userId = CurrentUserId();
            if (!await _permissions.HasAsync(User, KeyFor(kind), EPermissionType.Write))
                throw new MediaWorkflowException("You don't plan this kind of work.", 403);
            return userId;
        }

        /// Shoot / edit work: the matching permission. Team work: the person it is for, who made it, or a manager.
        private async Task<int> RequireManageAsync(MediaWorkItem item)
        {
            var userId = await RequireAsync(item.Kind);
            if (IsTeamKind(item.Kind) && item.AssigneeId != userId && item.CreatedBy != userId && !await IsManagerAsync(userId))
                throw new MediaWorkflowException("This work belongs to someone else.", 403);
            return userId;
        }

        private async Task<MediaWorkItem> LoadAsync(int id) =>
            await _db.MediaWorkItems.FirstOrDefaultAsync(w => w.Id == id) ?? throw new MediaWorkflowException("Work item not found.", 404);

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
                _logger.LogError(ex, "Media work API failed");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
    }
}
