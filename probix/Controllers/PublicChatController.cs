using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ProBix.Service.Messaging;

namespace ProBix.Controllers
{
    public record PublicChatStartRequest(string? Name, string? Phone, string? Message, string? Website);
    public record PublicChatSendRequest(string? Token, string? Message);

    /// <summary>
    /// Live chat widget on the public website. The visitor gets a random session token (kept in their browser) when they start;
    /// every other call needs it. Staff see and answer these chats in the WhatsApp Inbox (channel "web"); the widget polls for replies.
    /// Anonymous and rate limited per client IP; responses never contain staff ids or other visitors' data.
    /// </summary>
    [Route("api/public/chat")]
    [ApiController]
    [AllowAnonymous]
    public class PublicChatController : ControllerBase
    {
        private readonly WhatsAppInboxService _service;

        public PublicChatController(WhatsAppInboxService service) => _service = service;

        [HttpPost("start")]
        [EnableRateLimiting("public-chat-start")]
        public async Task<IActionResult> Start([FromBody] PublicChatStartRequest req)
        {
            // honeypot: real visitors never see this field; bots fill it. Answer success so they learn nothing.
            if (!string.IsNullOrWhiteSpace(req.Website)) return Ok(new { success = true, token = "", messages = Array.Empty<object>() });
            try
            {
                var r = await _service.StartWebChatAsync(req.Name ?? "", req.Phone ?? "", req.Message ?? "");
                return Ok(new { success = true, token = r.Token, messages = r.Messages });
            }
            catch (WhatsAppSendException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        [HttpPost("send")]
        [EnableRateLimiting("public-chat")]
        public async Task<IActionResult> Send([FromBody] PublicChatSendRequest req)
        {
            try
            {
                var m = await _service.PostWebMessageAsync(req.Token, req.Message ?? "");
                return Ok(new { success = true, message = m });
            }
            catch (WhatsAppSendException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        /// <summary>Token goes in a header (not the URL) so it never lands in access logs.</summary>
        [HttpGet("messages")]
        [EnableRateLimiting("public-chat")]
        public async Task<IActionResult> Messages([FromHeader(Name = "X-Chat-Token")] string? token, [FromQuery] int after = 0)
        {
            var rows = await _service.GetWebMessagesAsync(token, Math.Max(after, 0));
            return rows == null ? NotFound(new { success = false, message = "Chat not found." }) : Ok(new { success = true, messages = rows });
        }
    }
}
