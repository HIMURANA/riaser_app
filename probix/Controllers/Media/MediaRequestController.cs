using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProBix.Entity.Auth;
using ProBix.Model.Media;
using ProBix.Repository;
using ProBix.Service;
using ProBix.Service.Access;
using ProBix.Service.Media;
using System.Security.Claims;

namespace ProBix.Controllers.Media
{
    /// Picture/video shoot workflow: product person requests → shooter approves/reschedules/shoots → QC assigns the PI code
    /// → photo/video editors estimate and finish → (product person uploads + onboard request via the existing endpoints).
    /// Every write goes through IMediaWorkflowService, which enforces menu permissions and the status rules;
    /// every write returns the refreshed request detail.
    [Route("api/media-request")]
    [ApiController]
    [Authorize]
    [PermissionCheckedInCode("each action checks its content key in the controller / workflow service")]
    public class MediaRequestController : ControllerBase
    {
        private static readonly string[] ReadKeys =
        {
            MediaContentKeys.Request, MediaContentKeys.ShootApproval, MediaContentKeys.PiCode,
            MediaContentKeys.EditPhoto, MediaContentKeys.EditVideo, MediaContentKeys.AdCampaign, MediaContentKeys.Calendar,
        };

        private static readonly string[] AssigneeKeys =
        {
            MediaContentKeys.ShootApproval, MediaContentKeys.PiCode, MediaContentKeys.EditPhoto,
            MediaContentKeys.EditVideo, MediaContentKeys.AdCampaign,
        };

        private readonly IMediaWorkflowService _workflow;
        private readonly IMediaRequestRepository _requests;
        private readonly IMediaActorResolver _actors;
        private readonly IMenuPermissionChecker _permissions;
        private readonly IUserRepository _userRepository;
        private readonly ILogger<MediaRequestController> _logger;

        public MediaRequestController(
            IMediaWorkflowService workflow,
            IMediaRequestRepository requests,
            IMediaActorResolver actors,
            IMenuPermissionChecker permissions,
            IUserRepository userRepository,
            ILogger<MediaRequestController> logger)
        {
            _workflow = workflow;
            _requests = requests;
            _actors = actors;
            _permissions = permissions;
            _userRepository = userRepository;
            _logger = logger;
        }

        // ── Reads ────────────────────────────────────────────────────────────────

        [HttpGet]
        public Task<IActionResult> GetList([FromQuery] MediaRequestListQuery query) => Run(async () =>
        {
            await RequireReadAsync();
            var userRole = await CurrentUserRoleAsync();
            return await _requests.GetListAsync(userRole, query);
        });

        [HttpGet("{id:int}")]
        public Task<IActionResult> GetById(int id) => Run(async () =>
        {
            await RequireReadAsync();
            return await _requests.GetDetailAsync(id) ?? throw new MediaWorkflowException("Shoot request not found.", 404);
        });

        /// Property dropdown for the request form.
        [HttpGet("properties")]
        public Task<IActionResult> GetProperties([FromQuery] string? search) => Run(async () =>
        {
            await RequireAsync(MediaContentKeys.Request, EPermissionType.Write);
            var userRole = await CurrentUserRoleAsync();
            return await _requests.GetPropertyOptionsAsync(userRole, search);
        });

        [HttpGet("calendar")]
        public Task<IActionResult> GetCalendar([FromQuery] long from, [FromQuery] long to) => Run(async () =>
        {
            await RequireReadAsync();
            if (to <= from || to - from > TimeSpan.FromDays(100).TotalMilliseconds)
                throw new MediaWorkflowException("Pick a range of up to 100 days.");
            return await _requests.GetCalendarAsync(from, to);
        });

        [HttpGet("dashboard")]
        public Task<IActionResult> GetDashboard() => Run(async () =>
        {
            await RequireReadAsync();
            return await _requests.GetDashboardAsync();
        });

        /// People who can be assigned for a step, e.g. ?key=media_shoot_approval for the shooter dropdown.
        [HttpGet("assignees")]
        public Task<IActionResult> GetAssignees([FromQuery] string key) => Run(async () =>
        {
            await RequireReadAsync();
            if (!AssigneeKeys.Contains(key)) throw new MediaWorkflowException("Unknown permission key.");
            // Work is given to the marketing team only: other departments that hold the permission (e.g. IT, for support) are left out.
            var writers = await _actors.GetWritersAsync(key);
            var marketing = await _actors.GetMarketingMembersAsync();
            var team = writers.Where(marketing.Contains).ToList();
            return await _requests.GetUsersAsync(team.Count > 0 ? team : writers);
        });

        // ── Step 1: product person ───────────────────────────────────────────────

        [HttpPut]
        public Task<IActionResult> Create([FromBody] MediaRequestCreateRequest body) => Write(async () =>
            (await _workflow.CreateAsync(User, new CreateMediaRequestInput(body.ProductId, body.Priority, body.ShootType, body.PlanNote, body.PreferredDate, body.Remarks, body.Kind))).Id);

        [HttpPatch("{id:int}")]
        public Task<IActionResult> Update(int id, [FromBody] MediaRequestUpdateRequest body) => Write(async () =>
            (await _workflow.UpdateAsync(User, id, body.Priority, body.ShootType, body.PlanNote, body.PreferredDate, body.Remarks)).Id);

        [HttpPost("{id:int}/cancel")]
        public Task<IActionResult> Cancel(int id, [FromBody] MediaReasonRequest body) => Write(async () =>
            (await _workflow.CancelAsync(User, id, body.Reason)).Id);

        // ── Step 2: shooter ──────────────────────────────────────────────────────

        [HttpPost("{id:int}/approve")]
        public Task<IActionResult> Approve(int id, [FromBody] MediaApproveRequest body) => Write(async () =>
            (await _workflow.ApproveAsync(User, id, body.ScheduledDate, body.AssigneeId, body.Note)).Id);

        [HttpPost("{id:int}/reschedule")]
        public Task<IActionResult> Reschedule(int id, [FromBody] MediaRescheduleRequest body) => Write(async () =>
            (await _workflow.RescheduleAsync(User, id, body.ScheduledDate, body.Reason)).Id);

        [HttpPost("{id:int}/reject")]
        public Task<IActionResult> Reject(int id, [FromBody] MediaReasonRequest body) => Write(async () =>
            (await _workflow.RejectAsync(User, id, body.Reason ?? "")).Id);

        [HttpPost("{id:int}/shoot-done")]
        public Task<IActionResult> ShootDone(int id, [FromBody] MediaShootDoneRequest body) => Write(async () =>
            (await _workflow.MarkShootDoneAsync(User, id, body.DoneDate, body.RawMediaLink, body.Note)).Id);

        /// QC or an editor: footage unusable → back to the shooter with a reason.
        [HttpPost("{id:int}/send-back")]
        public Task<IActionResult> SendBack(int id, [FromBody] MediaReasonRequest body) => Write(async () =>
            (await _workflow.SendBackAsync(User, id, body.Reason ?? "")).Id);

        // ── Step 3: QC ───────────────────────────────────────────────────────────

        [HttpPatch("{id:int}/pi-code")]
        public Task<IActionResult> AssignPiCode(int id, [FromBody] MediaPiCodeRequest body) => Write(async () =>
            (await _workflow.AssignPiCodeAsync(User, id, body.PiCode)).Id);

        // ── Step 4: editors ──────────────────────────────────────────────────────

        [HttpPatch("edit-task/{taskId:int}/estimate")]
        public Task<IActionResult> Estimate(int taskId, [FromBody] MediaEstimateRequest body) => Write(async () =>
            (await _workflow.SetEstimateAsync(User, taskId, body.EstStartAt, body.EstCompleteAt)).RequestId);

        [HttpPost("edit-task/{taskId:int}/done")]
        public Task<IActionResult> EditDone(int taskId, [FromBody] MediaEditDoneRequest body) => Write(async () =>
            (await _workflow.CompleteEditTaskAsync(User, taskId, body.OutputLink, body.Note)).RequestId);

        // ── Helpers ──────────────────────────────────────────────────────────────

        /// Runs a workflow action, then returns the refreshed detail of the request it touched.
        private Task<IActionResult> Write(Func<Task<int>> action) => Run(async () =>
        {
            var requestId = await action();
            return await _requests.GetDetailAsync(requestId);
        });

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
                _logger.LogError(ex, "Media request API failed");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        private async Task RequireReadAsync()
        {
            foreach (var key in ReadKeys)
                if (await _permissions.HasAsync(User, key, EPermissionType.Read)) return;
            throw new MediaWorkflowException("You don't have access to shoot requests.", 403);
        }

        private async Task RequireAsync(string key, EPermissionType type)
        {
            if (!await _permissions.HasAsync(User, key, type))
                throw new MediaWorkflowException("You don't have permission for this action.", 403);
        }

        private async Task<UserRole> CurrentUserRoleAsync()
        {
            var userRoleId = User.Claims.FirstOrDefault(c => c.Type == "user_role_id")?.Value;
            if (userRoleId == null || User.FindFirst(ClaimTypes.NameIdentifier) == null)
                throw new MediaWorkflowException("Unauthorized User", 401);
            return await _userRepository.GetUserRolesByIdAsync(userRoleId)
                   ?? throw new MediaWorkflowException("Role not found!", 401);
        }
    }
}
