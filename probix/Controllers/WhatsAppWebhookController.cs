using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;

namespace ProBix.Controllers
{
    /// <summary>
    /// Callback URL for the Meta WhatsApp Business Platform (Cloud API) webhook.
    /// Register this route (https://your-domain/api/whatsapp/webhook) under
    /// App Dashboard > WhatsApp > Webhooks > Configuration.
    /// Public by design — Meta calls it unauthenticated; trust is established via
    /// the verify token (GET) and the X-Hub-Signature-256 header (POST).
    /// </summary>
    [Route("api/whatsapp/webhook")]
    [ApiController]
    [Microsoft.AspNetCore.Authorization.AllowAnonymous] // public by design: called by an external service (signature/token checked inside), not by a logged-in user
    public class WhatsAppWebhookController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<WhatsAppWebhookController> _logger;

        public WhatsAppWebhookController(IConfiguration configuration, ILogger<WhatsAppWebhookController> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        private string VerifyToken => _configuration["WhatsAppWebhook:VerifyToken"] ?? "";
        private string AppSecret => _configuration["WhatsAppWebhook:AppSecret"] ?? "";

        /// <summary>
        /// One-time handshake Meta performs when you click "Verify and save" in the dashboard.
        /// </summary>
        [HttpGet]
        public IActionResult Verify(
            [FromQuery(Name = "hub.mode")] string? mode,
            [FromQuery(Name = "hub.verify_token")] string? token,
            [FromQuery(Name = "hub.challenge")] string? challenge)
        {
            if (mode == "subscribe" && !string.IsNullOrEmpty(VerifyToken) && token == VerifyToken)
            {
                _logger.LogInformation("WhatsApp webhook verified.");
                return Content(challenge ?? "", "text/plain");
            }

            _logger.LogWarning("WhatsApp webhook verification failed (mode={Mode}).", mode);
            return StatusCode(403);
        }

        /// <summary>
        /// Delivery endpoint for message/status change events. Must ack quickly (200 OK)
        /// regardless of downstream processing outcome, or Meta will retry and eventually
        /// flag the callback URL as unhealthy.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Receive()
        {
            Request.EnableBuffering();
            string rawBody;
            using (var reader = new StreamReader(Request.Body, Encoding.UTF8, leaveOpen: true))
            {
                rawBody = await reader.ReadToEndAsync();
            }
            Request.Body.Position = 0;

            if (!string.IsNullOrEmpty(AppSecret) &&
                !IsValidSignature(rawBody, Request.Headers["X-Hub-Signature-256"]))
            {
                _logger.LogWarning("WhatsApp webhook signature validation failed.");
                return Unauthorized();
            }

            _logger.LogInformation("WhatsApp webhook received:\n{Body}", rawBody);

            // TODO: parse entry[].changes[].value.messages / .statuses and route to a
            // message-handling service once inbound message business logic is defined.

            return Ok();
        }

        private bool IsValidSignature(string payload, string? signatureHeader)
        {
            if (string.IsNullOrEmpty(signatureHeader) || !signatureHeader.StartsWith("sha256="))
                return false;

            var expectedHex = signatureHeader["sha256=".Length..];
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(AppSecret));
            var computedHash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
            var computedHex = Convert.ToHexString(computedHash).ToLowerInvariant();

            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(computedHex),
                Encoding.UTF8.GetBytes(expectedHex));
        }
    }
}
