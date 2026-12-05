using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Service.Messaging;

using ProBix.Service;
using ProBix.Service.Access;

namespace ProBix.Controllers
{
    public record InboundWhatsAppRequest(string? WaId, string? Name, string? Text, string? MessageId, long? Timestamp);
    public record OutboundWhatsAppRequest(string? WaId, string? Text, string? MessageId);
    public record SendWhatsAppRequest(string? Text);
    public record BotPauseRequest(bool Paused);

    /// <summary>
    /// WhatsApp staff inbox. "ingest/*" and "bot-status" are called by n8n and protected by the shared key header X-Inbox-Key
    /// (config WhatsAppInbox:IngestKey); everything else needs a logged-in staff user.
    /// </summary>
    [Route("api/whatsapp/inbox")]
    [ApiController]
    [RequirePermission("whatsapp_inbox")]
    public class WhatsAppInboxController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly WhatsAppInboxService _service;
        private readonly IConfiguration _config;

        public WhatsAppInboxController(AppDbContext db, WhatsAppInboxService service, IConfiguration config)
        {
            _db = db; _service = service; _config = config;
        }

        private int? UserId => int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : null;

        private bool HasValidIngestKey()
        {
            var expected = _config["WhatsAppInbox:IngestKey"];
            if (string.IsNullOrEmpty(expected)) return false;
            var sent = Request.Headers["X-Inbox-Key"].ToString();
            return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(sent), Encoding.UTF8.GetBytes(expected));
        }

        // ---------- n8n ----------

        [AllowAnonymous, HttpPost("ingest/inbound")]
        public async Task<IActionResult> IngestInbound([FromBody] InboundWhatsAppRequest req)
        {
            if (!HasValidIngestKey()) return Unauthorized();
            if (string.IsNullOrWhiteSpace(req.WaId) || string.IsNullOrWhiteSpace(req.Text)) return BadRequest(new { success = false, message = "waId and text are required." });
            var saved = await _service.IngestInboundAsync(req.WaId, req.Name, req.Text, req.MessageId, NormalizeTimestamp(req.Timestamp));
            return Ok(new { success = true, duplicate = saved == null });
        }

        [AllowAnonymous, HttpPost("ingest/outbound")]
        public async Task<IActionResult> IngestOutbound([FromBody] OutboundWhatsAppRequest req)
        {
            if (!HasValidIngestKey()) return Unauthorized();
            if (string.IsNullOrWhiteSpace(req.WaId) || string.IsNullOrWhiteSpace(req.Text)) return BadRequest(new { success = false, message = "waId and text are required." });
            var saved = await _service.RecordBotReplyAsync(req.WaId, req.Text, req.MessageId);
            return Ok(new { success = true, duplicate = saved == null });
        }

        /// <summary>n8n asks before running the AI agent: botActive=false means a staff member has taken over.</summary>
        [AllowAnonymous, HttpGet("bot-status")]
        public async Task<IActionResult> BotStatus([FromQuery] string? waId)
        {
            if (!HasValidIngestKey()) return Unauthorized();
            return Ok(new { botActive = await _service.IsBotActiveAsync(waId ?? "") });
        }

        /// <summary>Meta timestamps are unix seconds; accept seconds or ms.</summary>
        private static long? NormalizeTimestamp(long? t) => t is null or <= 0 ? null : t < 100_000_000_000 ? t * 1000 : t;

        // ---------- staff ----------

        [Authorize, HttpGet("conversations")]
        public async Task<IActionResult> Conversations([FromQuery] string? search, [FromQuery] bool unreadOnly = false, [FromQuery] int take = 100)
        {
            take = Math.Clamp(take, 1, 200);
            var q = _db.WhatsAppConversations.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                q = q.Where(c => c.WaId.Contains(s) || (c.ProfileName != null && c.ProfileName.Contains(s)) || (c.LastMessagePreview != null && c.LastMessagePreview.Contains(s)));
            }
            if (unreadOnly) q = q.Where(c => c.UnreadCount > 0);
            var rows = await q.OrderByDescending(c => c.LastMessageAt).Take(take).ToListAsync();
            var unreadTotal = await _db.WhatsAppConversations.AsNoTracking().SumAsync(c => (int?)c.UnreadCount) ?? 0;
            return Ok(new { success = true, data = rows.Select(WhatsAppInboxService.ToDto), unreadTotal });
        }

        [Authorize, HttpGet("conversations/{id:int}/messages")]
        public async Task<IActionResult> Messages(int id, [FromQuery] long? before, [FromQuery] int take = 50)
        {
            take = Math.Clamp(take, 1, 200);
            var conv = await _db.WhatsAppConversations.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
            if (conv == null) return NotFound(new { success = false, message = "Conversation not found." });
            var q = _db.WhatsAppMessages.AsNoTracking().Where(m => m.ConversationId == id);
            if (before.HasValue) q = q.Where(m => m.SentAt < before.Value);
            var rows = await q.OrderByDescending(m => m.SentAt).ThenByDescending(m => m.Id).Take(take + 1).ToListAsync();
            var hasMore = rows.Count > take;
            var page = rows.Take(take).Reverse().Select(WhatsAppInboxService.ToDto).ToList();
            return Ok(new { success = true, data = page, hasMore, conversation = WhatsAppInboxService.ToDto(conv) });
        }

        [Authorize, HttpPost("conversations/{id:int}/send")]
        public async Task<IActionResult> Send(int id, [FromBody] SendWhatsAppRequest req)
        {
            var userId = UserId;
            if (userId == null) return Unauthorized();
            try
            {
                var msg = await _service.SendStaffReplyAsync(id, req.Text ?? "", userId.Value);
                return Ok(new { success = msg.Status == "sent", data = msg, message = msg.ErrorText });
            }
            catch (WhatsAppSendException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        [Authorize, HttpPost("conversations/{id:int}/read")]
        public async Task<IActionResult> MarkRead(int id)
        {
            var dto = await _service.MarkReadAsync(id);
            return dto == null ? NotFound(new { success = false, message = "Conversation not found." }) : Ok(new { success = true, data = dto });
        }

        [Authorize, HttpPost("conversations/{id:int}/bot")]
        public async Task<IActionResult> SetBot(int id, [FromBody] BotPauseRequest req)
        {
            var dto = await _service.SetBotPausedAsync(id, req.Paused);
            return dto == null ? NotFound(new { success = false, message = "Conversation not found." }) : Ok(new { success = true, data = dto });
        }
    }
}
