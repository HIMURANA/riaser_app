using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using ProBix.Service.Media.Meta;

namespace ProBix.Controllers
{
    /// <summary>
    /// Callback URL for the Meta Messenger Platform (Facebook Page / Instagram messaging) webhook.
    /// Register this route (https://your-domain/api/facebook/webhook) under
    /// App Dashboard > Messenger > Settings > Webhooks.
    /// Public by design — Meta calls it unauthenticated; trust is established via
    /// the verify token (GET) and the X-Hub-Signature-256 header (POST).
    /// </summary>
    [Route("api/facebook/webhook")]
    [ApiController]
    [Microsoft.AspNetCore.Authorization.AllowAnonymous] // public by design: called by an external service (signature/token checked inside), not by a logged-in user
    public class FacebookWebhookController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<FacebookWebhookController> _logger;
        private readonly MetaLeadQueue _leadQueue;
        private readonly IOptionsMonitor<MetaMarketingOptions> _metaOptions;

        public FacebookWebhookController(IConfiguration configuration, ILogger<FacebookWebhookController> logger,
            MetaLeadQueue leadQueue, IOptionsMonitor<MetaMarketingOptions> metaOptions)
        {
            _configuration = configuration;
            _logger = logger;
            _leadQueue = leadQueue;
            _metaOptions = metaOptions;
        }

        private string VerifyToken => _configuration["FacebookWebhook:VerifyToken"] ?? "";
        private string AppSecret => _configuration["FacebookWebhook:AppSecret"] ?? "";

        /// <summary>
        /// One-time handshake Meta performs when you click "Verify and Save" for the Webhooks product.
        /// </summary>
        [HttpGet]
        public IActionResult Verify(
            [FromQuery(Name = "hub.mode")] string? mode,
            [FromQuery(Name = "hub.verify_token")] string? token,
            [FromQuery(Name = "hub.challenge")] string? challenge)
        {
            if (mode == "subscribe" && !string.IsNullOrEmpty(VerifyToken) && token == VerifyToken)
            {
                _logger.LogInformation("Facebook webhook verified.");
                return Content(challenge ?? "", "text/plain");
            }

            _logger.LogWarning("Facebook webhook verification failed (mode={Mode}).", mode);
            return StatusCode(403);
        }

        /// <summary>
        /// Delivery endpoint for Messenger/Instagram event notifications. Must ack within
        /// 5 seconds with 200 OK, or Meta retries and can eventually unsubscribe the Page.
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
                _logger.LogWarning("Facebook webhook signature validation failed.");
                return Unauthorized();
            }

            _logger.LogInformation("Facebook webhook received:\n{Body}", rawBody);

            string? objectType;
            List<string> leadgenIds;
            try
            {
                using var doc = JsonDocument.Parse(rawBody);
                objectType = doc.RootElement.TryGetProperty("object", out var objProp) ? objProp.GetString() : null;
                leadgenIds = objectType == "page" ? LeadgenIds(doc.RootElement) : new();
            }
            catch (JsonException ex)
            {
                _logger.LogWarning(ex, "Facebook webhook received malformed JSON body.");
                return BadRequest();
            }

            // Only "page" notifications carry Messenger/Instagram messaging events.
            if (objectType != "page")
            {
                _logger.LogWarning("Facebook webhook received unexpected object type: {ObjectType}", objectType);
                return NotFound();
            }

            // Lead-ad submissions: queue for MetaLeadWebhookWorker so Meta gets its 200 well within 5 s.
            if (leadgenIds.Count > 0)
            {
                if (_metaOptions.CurrentValue.IsConfigured)
                {
                    foreach (var id in leadgenIds) _leadQueue.Enqueue(id);
                    _logger.LogInformation("Queued {Count} Meta lead(s) for ingestion.", leadgenIds.Count);
                }
                else
                {
                    _logger.LogWarning("Received {Count} Meta lead(s) but MetaMarketing:AccessToken is not set; ignored.", leadgenIds.Count);
                }
            }

            // TODO: parse entry[].messaging[] (sender/recipient/message/postback/etc.) and
            // route to a message-handling service once inbound Messenger business logic is defined.

            return Content("EVENT_RECEIVED", "text/plain");
        }

        /// entry[].changes[] where field == "leadgen" → value.leadgen_id. Changes for another Page than
        /// MetaMarketing:PageId (when set) are skipped.
        private List<string> LeadgenIds(JsonElement root)
        {
            var ids = new List<string>();
            if (!root.TryGetProperty("entry", out var entries) || entries.ValueKind != JsonValueKind.Array) return ids;

            var pageIds = _metaOptions.CurrentValue.PageIds;
            foreach (var entry in entries.EnumerateArray())
            {
                if (!entry.TryGetProperty("changes", out var changes) || changes.ValueKind != JsonValueKind.Array) continue;
                foreach (var change in changes.EnumerateArray())
                {
                    if (!change.TryGetProperty("field", out var field) || field.GetString() != "leadgen") continue;
                    if (!change.TryGetProperty("value", out var value) || value.ValueKind != JsonValueKind.Object) continue;

                    var changePage = MetaGraphClient.Str(value, "page_id");
                    if (pageIds.Length > 0 && changePage != null && !pageIds.Contains(changePage)) continue;

                    var leadgenId = MetaGraphClient.Str(value, "leadgen_id");
                    if (!string.IsNullOrWhiteSpace(leadgenId)) ids.Add(leadgenId);
                }
            }
            return ids;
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
