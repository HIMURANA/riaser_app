using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ProBix.Service.Messaging;

namespace ProBix.Controllers
{
    public record PublicAiChatSendRequest(string? Token, string? Message, string? Locale, string? PropertyId, string? Website);
    public record PublicAiChatHandoffRequest(string? Token, string? Name, string? Phone, string? Locale);

    /// <summary>
    /// The AI property assistant on the public website. The browser never talks to n8n: this API stores the chat in the staff inbox,
    /// asks the n8n workflow, builds verified property cards from its own listing snapshot and creates the call-center query when a
    /// visitor shares their number. The session token lives in the visitor's browser and travels in a header (never in a URL).
    /// Anonymous and rate limited per client IP.
    /// </summary>
    [Route("api/public/ai-chat")]
    [ApiController]
    [AllowAnonymous]
    public class PublicAiChatController : ControllerBase
    {
        private readonly AiChatService _service;
        private readonly IConfiguration _config;

        public PublicAiChatController(AiChatService service, IConfiguration config)
        {
            _service = service; _config = config;
        }

        private string MediaOrigin
        {
            get
            {
                var configured = _config["Media:PublicBaseUrl"];
                return !string.IsNullOrWhiteSpace(configured) ? configured.TrimEnd('/') : $"{Request.Scheme}://{Request.Host}";
            }
        }

        [HttpPost("message")]
        [EnableRateLimiting("public-ai-chat")]
        [RequestSizeLimit(8 * 1024)]
        public async Task<IActionResult> Send([FromBody] PublicAiChatSendRequest req)
        {
            // bots fill the hidden field: answer success, store nothing
            if (!string.IsNullOrWhiteSpace(req.Website)) return Ok(new { success = true, token = "", messages = Array.Empty<object>(), humanTakeover = false });
            try
            {
                var r = await _service.SendAsync(req.Token, req.Message ?? "", req.Locale, req.PropertyId, MediaOrigin);
                return Ok(new { success = true, token = r.Token, messages = r.Messages, humanTakeover = r.HumanTakeover });
            }
            catch (WhatsAppSendException ex) { return BadRequest(new { success = false, message = ex.Message }); }
            catch (AiChatGoneException) { return NotFound(new { success = false, message = "Chat not found." }); }
        }

        /// <summary>Token goes in a header so it never lands in access logs.</summary>
        [HttpGet("messages")]
        [EnableRateLimiting("public-chat")]
        public async Task<IActionResult> Messages([FromHeader(Name = "X-Chat-Token")] string? token, [FromQuery] int after = 0)
        {
            var rows = await _service.MessagesAsync(token, Math.Max(after, 0), MediaOrigin);
            return rows == null ? NotFound(new { success = false, message = "Chat not found." }) : Ok(new { success = true, messages = rows });
        }

        [HttpPost("handoff")]
        [EnableRateLimiting("public-chat-start")]
        public async Task<IActionResult> Handoff([FromBody] PublicAiChatHandoffRequest req)
        {
            try
            {
                var r = await _service.HandoffAsync(req.Token, req.Name, req.Phone, req.Locale, MediaOrigin);
                return Ok(new { success = true, token = r.Token, messages = r.Messages, humanTakeover = true });
            }
            catch (AiChatGoneException) { return NotFound(new { success = false, message = "Chat not found." }); }
        }
    }
}
