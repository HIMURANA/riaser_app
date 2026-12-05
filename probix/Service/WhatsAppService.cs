using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;

namespace ProBix.Service
{
    /// <summary>
    /// Central point for sending WhatsApp messages (Meta WhatsApp Business Cloud API).
    /// Inject this interface from any controller/service/background job that needs to
    /// send a WhatsApp message — do not call the Graph API directly elsewhere.
    /// </summary>
    public interface IWhatsAppService
    {
        Task<bool> SendTextAsync(string to, string message);

        /// <summary>
        /// Sends an approved template. Body parameters are sanitised (no newlines/tabs/long runs of
        /// spaces, never empty). Pass <paramref name="documentUrl"/> for templates that have a DOCUMENT header.
        /// </summary>
        Task<bool> SendTemplateAsync(string to, string templateName, IReadOnlyList<string> bodyParameters,
            string? documentUrl = null, string? documentFilename = null, string languageCode = "en_US");

        /// <summary>
        /// Same as <see cref="SendTemplateAsync"/> but also returns Meta's error message on failure
        /// (e.g. "Template name does not exist", "Re-engagement message"), so callers can show it to the user.
        /// </summary>
        Task<(bool Ok, string? Error)> SendTemplateDetailedAsync(string to, string templateName, IReadOnlyList<string> bodyParameters,
            string? documentUrl = null, string? documentFilename = null, string languageCode = "en_US");

        Task<bool> SendDocumentAsync(string to, string documentUrl, string caption, string filename);
    }

    public class WhatsAppService : IWhatsAppService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        private readonly ILogger<WhatsAppService> _logger;

        public WhatsAppService(IHttpClientFactory httpClientFactory, IConfiguration configuration, ILogger<WhatsAppService> logger)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
            _logger = logger;
        }

        private string PhoneNumberId => _configuration["WhatsAppCloud:PhoneNumberId"] ?? "";
        private string AccessToken => _configuration["WhatsAppCloud:AccessToken"] ?? "";
        private string ApiVersion => _configuration["WhatsAppCloud:ApiVersion"] ?? "v25.0";
        private string MessagesUrl => $"https://graph.facebook.com/{ApiVersion}/{PhoneNumberId}/messages";

        public Task<bool> SendTextAsync(string to, string message)
        {
            var payload = new
            {
                messaging_product = "whatsapp",
                to,
                type = "text",
                text = new { body = message }
            };
            return PostAsync(payload, to);
        }

        // Template variables can't contain newlines, tabs or 4+ consecutive spaces, and can't be empty.
        private static string SanitizeParam(string? value)
        {
            var s = System.Text.RegularExpressions.Regex.Replace(value ?? "", @"[\r\n\t]+|\s{4,}", " ").Trim();
            if (s.Length == 0) return "-";
            if (s.Length <= 1000) return s;

            // Cut at the last space before the limit so a word (or multi-byte character) isn't
            // sliced in half; fall back to a hard cut only if there's no space to break on.
            var cut = s[..997];
            var lastSpace = cut.LastIndexOf(' ');
            if (lastSpace > 800) cut = cut[..lastSpace];
            return cut.TrimEnd() + "...";
        }

        public async Task<bool> SendTemplateAsync(string to, string templateName, IReadOnlyList<string> bodyParameters,
            string? documentUrl = null, string? documentFilename = null, string languageCode = "en_US")
            => (await SendTemplateDetailedAsync(to, templateName, bodyParameters, documentUrl, documentFilename, languageCode)).Ok;

        public async Task<(bool Ok, string? Error)> SendTemplateDetailedAsync(string to, string templateName, IReadOnlyList<string> bodyParameters,
            string? documentUrl = null, string? documentFilename = null, string languageCode = "en_US")
        {
            var template = new Dictionary<string, object>
            {
                ["name"] = templateName,
                ["language"] = new { code = languageCode }
            };

            var components = new List<object>();
            if (!string.IsNullOrEmpty(documentUrl))
            {
                components.Add(new
                {
                    type = "header",
                    parameters = new[]
                    {
                        new { type = "document", document = new { link = documentUrl, filename = documentFilename ?? "report.pdf" } }
                    }
                });
            }
            if (bodyParameters is { Count: > 0 })
            {
                components.Add(new
                {
                    type = "body",
                    parameters = bodyParameters.Select(p => new { type = "text", text = SanitizeParam(p) }).ToArray()
                });
            }
            if (components.Count > 0) template["components"] = components;

            var payload = new
            {
                messaging_product = "whatsapp",
                to,
                type = "template",
                template
            };

            var (ok, body) = await PostRawAsync(payload, to);
            return (ok, ok ? null : ExtractError(body));
        }

        /// Meta errors look like { "error": { "message": "...", "error_user_msg": "..." } }.
        private static string? ExtractError(string body)
        {
            if (string.IsNullOrWhiteSpace(body)) return "WhatsApp is not configured or could not be reached.";
            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(body);
                if (doc.RootElement.TryGetProperty("error", out var e))
                {
                    if (e.TryGetProperty("error_user_msg", out var um) && um.GetString() is { Length: > 0 } u) return u;
                    if (e.TryGetProperty("message", out var m)) return m.GetString();
                }
            }
            catch (System.Text.Json.JsonException) { }
            return body.Length > 300 ? body[..300] : body;
        }

        public Task<bool> SendDocumentAsync(string to, string documentUrl, string caption, string filename)
        {
            // Cloud API needs a publicly reachable URL (or a pre-uploaded media id) for
            // "link" — unlike UltraMsg it cannot take a base64 data URI here.
            var payload = new
            {
                messaging_product = "whatsapp",
                to,
                type = "document",
                document = new { link = documentUrl, caption, filename }
            };
            return PostAsync(payload, to);
        }

        private async Task<bool> PostAsync(object payload, string to) => (await PostRawAsync(payload, to)).ok;

        private async Task<(bool ok, string body)> PostRawAsync(object payload, string to)
        {
            try
            {
                if (string.IsNullOrEmpty(PhoneNumberId) || string.IsNullOrEmpty(AccessToken))
                {
                    _logger.LogWarning("WhatsAppCloud PhoneNumberId or AccessToken not configured.");
                    return (false, "");
                }

                var client = _httpClientFactory.CreateClient();
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", AccessToken);

                var response = await client.PostAsJsonAsync(MessagesUrl, payload);
                var body = await response.Content.ReadAsStringAsync();
                _logger.LogInformation("WhatsApp message sent to {To}. Status: {Status}, Response: {Body}", to, response.StatusCode, body);
                return (response.IsSuccessStatusCode, body);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send WhatsApp message to {To}", to);
                return (false, ex.Message);
            }
        }
    }
}
