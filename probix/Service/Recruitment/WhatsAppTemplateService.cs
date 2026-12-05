using Microsoft.Extensions.Caching.Memory;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ProBix.Service.Recruitment
{
    /// A WhatsApp message template used for recruitment. Body uses named placeholders ({{candidate_name}});
    /// when submitted to Meta they become positional ({{1}}, {{2}}…) in the order of <see cref="Variables"/>.
    /// <param name="InComposer">False for templates sent by a specific feature (offer letters) rather than chosen by hand in the candidate message composer.</param>
    public record WhatsAppTemplateDef(string Name, string Label, string Language, string[] Variables, string[] Examples, string Body, bool InComposer = true);

    public record TemplateStatus(string Name, string Status, string? Reason);

    public record TemplateSubmitResult(string Name, bool Ok, string Message);

    public interface IWhatsAppTemplateService
    {
        /// True when the Cloud API token and phone number id are present (templates can be sent).
        bool CanSend { get; }
        /// True when the WhatsApp Business Account id is present (templates can be checked / submitted from here).
        bool CanManage { get; }

        IReadOnlyList<WhatsAppTemplateDef> Templates { get; }
        WhatsAppTemplateDef? Find(string name);

        /// Fills the body with named values (used for the preview and the contact log).
        string Render(WhatsAppTemplateDef def, IReadOnlyDictionary<string, string> values);

        /// Values in the positional order Meta expects.
        List<string> Parameters(WhatsAppTemplateDef def, IReadOnlyDictionary<string, string> values);

        /// Name → status from Meta. Null when the business account id isn't configured or Meta couldn't be reached.
        Task<Dictionary<string, TemplateStatus>?> GetStatusesAsync(bool forceRefresh = false);

        Task<List<TemplateSubmitResult>> SubmitMissingAsync();
    }

    public class WhatsAppTemplateService : IWhatsAppTemplateService
    {
        private const string Language = "en_US";
        private const string StatusCacheKey = "wa-recruitment-template-status";

        private readonly IConfiguration _config;
        private readonly IHttpClientFactory _http;
        private readonly IMemoryCache _cache;
        private readonly ILogger<WhatsAppTemplateService> _logger;

        public WhatsAppTemplateService(IConfiguration config, IHttpClientFactory http, IMemoryCache cache, ILogger<WhatsAppTemplateService> logger)
        {
            _config = config;
            _http = http;
            _cache = cache;
            _logger = logger;
        }

        private string Company => _config["Recruitment:CompanyName"] is { Length: > 0 } c ? c : "our company";
        private string ApiVersion => _config["WhatsAppCloud:ApiVersion"] ?? "v25.0";
        private string? AccessToken => _config["WhatsAppCloud:AccessToken"];
        private string? WabaId => _config["WhatsAppCloud:BusinessAccountId"];

        // Also false while recruitment WhatsApp is switched off (WhatsAppNotifications:Recruitment, off by default).
        public bool CanSend => WhatsAppFeatures.IsEnabled(_config, WhatsAppFeatures.Recruitment)
            && !string.IsNullOrWhiteSpace(_config["WhatsAppCloud:PhoneNumberId"]) && !string.IsNullOrWhiteSpace(AccessToken);
        public bool CanManage => !string.IsNullOrWhiteSpace(WabaId) && !string.IsNullOrWhiteSpace(AccessToken);

        // The text becomes part of what Meta approves — editing it later means submitting a new template name.
        public IReadOnlyList<WhatsAppTemplateDef> Templates => new[]
        {
            new WhatsAppTemplateDef(
                "hr_interview_invitation", "Interview / test invitation", Language,
                new[] { "candidate_name", "job_title", "step_name", "date", "time", "venue" },
                new[] { "Rahim Uddin", "Sales Executive", "Technical interview", "Sunday, 12 October 2026", "10:30 AM", "Head Office, 3rd Floor" },
                $"Hello {{{{candidate_name}}}}, thank you for applying for {{{{job_title}}}} at {Company}. We would like to invite you to the next step: {{{{step_name}}}} on {{{{date}}}} at {{{{time}}}}. Venue or link: {{{{venue}}}}. Please reply to confirm your availability."),
            new WhatsAppTemplateDef(
                "hr_interview_reminder", "Reminder", Language,
                new[] { "candidate_name", "step_name", "job_title", "date", "time", "venue" },
                new[] { "Rahim Uddin", "Technical interview", "Sales Executive", "Sunday, 12 October 2026", "10:30 AM", "Head Office, 3rd Floor" },
                $"Hello {{{{candidate_name}}}}, this is a reminder about your {{{{step_name}}}} for {{{{job_title}}}} at {Company} on {{{{date}}}} at {{{{time}}}}. Venue or link: {{{{venue}}}}. We look forward to meeting you."),
            new WhatsAppTemplateDef(
                "hr_application_update", "Moving forward", Language,
                new[] { "candidate_name", "job_title" },
                new[] { "Rahim Uddin", "Sales Executive" },
                $"Hello {{{{candidate_name}}}}, thank you for your time. We are pleased to share that you are moving forward in the hiring process for {{{{job_title}}}} at {Company}. Our team will contact you shortly with the next steps."),
            new WhatsAppTemplateDef(
                "hr_application_regret", "Regret / not selected", Language,
                new[] { "candidate_name", "job_title" },
                new[] { "Rahim Uddin", "Sales Executive" },
                $"Hello {{{{candidate_name}}}}, thank you for your interest in {{{{job_title}}}} at {Company} and for the time you invested in our process. After careful consideration we will not be moving forward with your application at this time. We wish you every success."),
            new WhatsAppTemplateDef(
                "hr_offer_letter", "Offer letter", Language,
                new[] { "candidate_name", "designation", "letter_link" },
                new[] { "Rahim Uddin", "Sales Executive", "https://example.com/offer.pdf" },
                $"Hello {{{{candidate_name}}}}, congratulations! We are pleased to offer you the position of {{{{designation}}}} at {Company}. You can view and download your offer letter here: {{{{letter_link}}}} . Please review it and reply to confirm your decision.",
                InComposer: false),
            new WhatsAppTemplateDef(
                "hr_appointment_letter", "Appointment letter", Language,
                new[] { "candidate_name", "designation", "letter_link" },
                new[] { "Rahim Uddin", "Sales Executive", "https://example.com/appointment.pdf" },
                $"Hello {{{{candidate_name}}}}, we are pleased to confirm your appointment as {{{{designation}}}} at {Company}. You can view and download your appointment letter here: {{{{letter_link}}}} . Please review it, sign the acceptance section and return a copy.",
                InComposer: false)
        };

        public WhatsAppTemplateDef? Find(string name) => Templates.FirstOrDefault(t => t.Name == name);

        public string Render(WhatsAppTemplateDef def, IReadOnlyDictionary<string, string> values) =>
            Regex.Replace(def.Body, @"{{(\w+)}}", m => values.TryGetValue(m.Groups[1].Value, out var v) ? v : "");

        public List<string> Parameters(WhatsAppTemplateDef def, IReadOnlyDictionary<string, string> values) =>
            def.Variables.Select(v => values.TryGetValue(v, out var x) ? x : "").ToList();

        // ── Meta management API ──────────────────────────────────────────────

        private HttpClient Client()
        {
            var client = _http.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", AccessToken);
            client.Timeout = TimeSpan.FromSeconds(30);
            return client;
        }

        private string TemplatesUrl => $"https://graph.facebook.com/{ApiVersion}/{WabaId}/message_templates";

        public async Task<Dictionary<string, TemplateStatus>?> GetStatusesAsync(bool forceRefresh = false)
        {
            if (!CanManage) return null;
            if (!forceRefresh && _cache.TryGetValue(StatusCacheKey, out Dictionary<string, TemplateStatus>? cached)) return cached;

            try
            {
                using var response = await Client().GetAsync($"{TemplatesUrl}?fields=name,status,language,rejected_reason&limit=200");
                var body = await response.Content.ReadAsStringAsync();
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("Reading WhatsApp templates failed: {Body}", body);
                    return null;
                }

                var result = new Dictionary<string, TemplateStatus>();
                var ours = Templates.Select(t => t.Name).ToHashSet();
                using var doc = JsonDocument.Parse(body);
                if (doc.RootElement.TryGetProperty("data", out var data))
                {
                    foreach (var t in data.EnumerateArray())
                    {
                        var name = t.GetProperty("name").GetString() ?? "";
                        if (!ours.Contains(name) || (t.TryGetProperty("language", out var l) && l.GetString() != Language)) continue;
                        var reason = t.TryGetProperty("rejected_reason", out var r) && r.GetString() is { Length: > 0 } rr && rr != "NONE" ? rr : null;
                        result[name] = new TemplateStatus(name, t.GetProperty("status").GetString() ?? "UNKNOWN", reason);
                    }
                }

                _cache.Set(StatusCacheKey, result, TimeSpan.FromMinutes(5));
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Reading WhatsApp templates failed");
                return null;
            }
        }

        public async Task<List<TemplateSubmitResult>> SubmitMissingAsync()
        {
            var results = new List<TemplateSubmitResult>();
            if (!CanManage)
            {
                results.Add(new TemplateSubmitResult("", false, "WhatsAppCloud:BusinessAccountId is not configured."));
                return results;
            }

            var existing = await GetStatusesAsync(forceRefresh: true);
            if (existing == null)
            {
                results.Add(new TemplateSubmitResult("", false, "Could not read your WhatsApp templates from Meta. Check the access token has whatsapp_business_management permission."));
                return results;
            }

            foreach (var def in Templates)
            {
                if (existing.ContainsKey(def.Name))
                {
                    results.Add(new TemplateSubmitResult(def.Name, true, $"Already exists ({existing[def.Name].Status})."));
                    continue;
                }

                // Named placeholders → {{1}}, {{2}}… in the declared order.
                var text = def.Body;
                for (var i = 0; i < def.Variables.Length; i++)
                    text = text.Replace("{{" + def.Variables[i] + "}}", "{{" + (i + 1) + "}}");

                var payload = new
                {
                    name = def.Name,
                    language = def.Language,
                    category = "UTILITY",
                    components = new object[]
                    {
                        new { type = "BODY", text, example = new { body_text = new[] { def.Examples } } }
                    }
                };

                try
                {
                    using var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
                    using var response = await Client().PostAsync(TemplatesUrl, content);
                    var body = await response.Content.ReadAsStringAsync();
                    results.Add(response.IsSuccessStatusCode
                        ? new TemplateSubmitResult(def.Name, true, "Submitted to Meta for review.")
                        : new TemplateSubmitResult(def.Name, false, ErrorOf(body)));
                }
                catch (Exception ex)
                {
                    results.Add(new TemplateSubmitResult(def.Name, false, ex.Message));
                }
            }

            _cache.Remove(StatusCacheKey);
            return results;
        }

        private static string ErrorOf(string body)
        {
            try
            {
                using var doc = JsonDocument.Parse(body);
                if (doc.RootElement.TryGetProperty("error", out var e))
                {
                    if (e.TryGetProperty("error_user_msg", out var um) && um.GetString() is { Length: > 0 } u) return u;
                    if (e.TryGetProperty("message", out var m) && m.GetString() is { } msg) return msg;
                }
            }
            catch (JsonException) { }
            return body.Length > 300 ? body[..300] : body;
        }
    }
}
