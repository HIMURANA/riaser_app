using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProBix.Service;
using ProBix.Service.Access;
using ProBix.Service.Recruitment;

namespace ProBix.Controllers.Recruitment
{
    /// The WhatsApp message templates recruitment uses: list them (with Meta approval status when available)
    /// and submit the missing ones to Meta for review.
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class RecruitmentWhatsAppController : ControllerBase
    {
        private readonly IMenuPermissionChecker _permissions;
        private readonly IWhatsAppTemplateService _templates;

        public RecruitmentWhatsAppController(IMenuPermissionChecker permissions, IWhatsAppTemplateService templates)
        {
            _permissions = permissions;
            _templates = templates;
        }

        private IActionResult Forbidden(string action) => StatusCode(403, new { success = false, message = $"You don't have permission to {action}." });

        private async Task<object> BuildAsync(bool refresh, bool composerOnly = false)
        {
            var statuses = await _templates.GetStatusesAsync(refresh);
            return new
            {
                can_send = _templates.CanSend,
                can_manage = _templates.CanManage,
                templates = _templates.Templates.Where(t => !composerOnly || t.InComposer).Select(t => new
                {
                    name = t.Name,
                    in_composer = t.InComposer,
                    label = t.Label,
                    language = t.Language,
                    variables = t.Variables,
                    body = t.Body,
                    // APPROVED | PENDING | REJECTED | PAUSED | NOT_SUBMITTED; null when Meta can't be asked.
                    status = statuses == null ? null : statuses.TryGetValue(t.Name, out var s) ? s.Status : "NOT_SUBMITTED",
                    reason = statuses != null && statuses.TryGetValue(t.Name, out var r) ? r.Reason : null
                })
            };
        }

        /// For the composer: which templates exist and which are approved.
        [HttpGet("templates")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> GetTemplates()
        {
            if (!await _permissions.HasAsync(User, "hiring_pipeline", EPermissionType.Read)) return Forbidden("view the hiring pipeline");
            return Ok(new { success = true, data = await BuildAsync(refresh: false, composerOnly: true) });
        }

        /// For the admin page: live status from Meta.
        [HttpGet("templates/status")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> GetStatus()
        {
            if (!await _permissions.HasAsync(User, "whatsapp_templates", EPermissionType.Read)) return Forbidden("view WhatsApp templates");
            return Ok(new { success = true, data = await BuildAsync(refresh: true) });
        }

        [HttpPost("templates/submit")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Submit()
        {
            if (!await _permissions.HasAsync(User, "whatsapp_templates", EPermissionType.Write)) return Forbidden("submit WhatsApp templates");

            var results = await _templates.SubmitMissingAsync();
            return Ok(new { success = results.All(r => r.Ok), results, data = await BuildAsync(refresh: false) });
        }
    }
}
