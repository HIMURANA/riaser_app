using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace ProBix.Service.Media.Meta
{
    /// "MetaMarketing" in appsettings. The access token is a Business Manager system-user token with ads_read
    /// (ads_management / leads_retrieval for the later phases). Keep it out of source control — set it through
    /// an environment variable (MetaMarketing__AccessToken) or user-secrets.
    public class MetaMarketingOptions
    {
        public string ApiVersion { get; set; } = "v26.0";
        public string? AdAccountId { get; set; }
        /// One Facebook Page id, or several separated by commas (every Page must be assigned to the token's system user).
        public string? PageId { get; set; }
        public string[] PageIds => (PageId ?? "").Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        public string? AccessToken { get; set; }
        /// Adds appsecret_proof to every call when set (recommended; reuse FacebookWebhook:AppSecret if it is the same app).
        public string? AppSecret { get; set; }
        public int SyncIntervalMinutes { get; set; } = 180;
        /// How many days back each sync re-reads (Meta revises recent days for a while).
        public int SyncLookbackDays { get; set; } = 7;
        /// How many days back the nightly lead-ads reconciliation re-reads each form (idempotent, so overlap is harmless).
        public int LeadReconcileLookbackDays { get; set; } = 3;
        /// Phase D: Instagram account id used in creatives when a campaign runs on Instagram (optional).
        public string? InstagramUserId { get; set; }
        /// Phase D: public property page for Traffic/Awareness/Engagement ads, e.g.
        /// "https://propertyindexbd.com/property/{piCode}". Placeholders: {piCode}, {id} (product id).
        public string? PropertyUrlTemplate { get; set; }
        /// Estimate shown next to USD amounts (1 USD = n BDT). 0 = no BDT figure.
        public decimal UsdToBdtRate { get; set; }

        public bool IsConfigured => !string.IsNullOrWhiteSpace(AccessToken);

        /// "act_123" whether the setting holds "123" or "act_123".
        /// Every configured ad account as an act_ path. AdAccountId may list several, separated by commas.
        public string[] AdAccountPaths => (AdAccountId ?? "").Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(a => a.StartsWith("act_") ? a : "act_" + a).ToArray();
        public string? AdAccountPath => AdAccountPaths.FirstOrDefault();
    }

    /// A Meta targeting search hit: interests have Id, locations have Key/Type ("city", "region", "country", …).
    public record MetaTargetingOption(string? Id, string? Key, string Name, string? Type, string? Description);

    public record MetaLeadForm(string Id, string Name, string? Status);

    public record MetaInsightDay(int Date, long Impressions, long Reach, long Clicks, decimal Ctr, decimal Spend, int Leads, string RawJson,
        decimal Cpc = 0, decimal Cpm = 0, decimal Frequency = 0, long LinkClicks = 0, long OutboundClicks = 0, int Messages = 0);

    /// One ad of the account with the bits Probix shows: its campaign / ad set, objective, budget (major units) and CTA.
    public record MetaAdInfo(string Id, string Name, string? EffectiveStatus, string? CampaignId, string? CampaignName,
        string? AdSetId, string? AdSetName, string? Objective, string? Cta, string? Headline, string? Body,
        decimal? DailyBudget, decimal? LifetimeBudget, long? StartTime, long? EndTime, long? CreatedTime, string? Currency = null);

    public record MetaAccountInfo(string? Name, string Currency, string? TimeZone);

    /// A lead-ad form submission. <see cref="Fields"/> is field_data flattened to name → first value; CreatedAt is unix ms.
    public record MetaLead(string Id, string? AdId, string? FormId, long? CreatedAt, Dictionary<string, string> Fields);

    public class MetaGraphException : Exception
    {
        public MetaGraphException(string message) : base(message) { }
    }

    /// Thin client for the Graph / Marketing API. Typed HttpClient (registered with AddHttpClient).
    public class MetaGraphClient
    {
        /// Per-call limit for ordinary requests; video uploads get <see cref="UploadTimeout"/>.
        private static readonly TimeSpan CallTimeout = TimeSpan.FromSeconds(60);
        private static readonly TimeSpan UploadTimeout = TimeSpan.FromMinutes(15);

        // Meta reports form leads under different action types depending on where the lead came from.
        private static readonly string[] LeadActionTypes = { "lead", "onsite_conversion.lead_grouped", "offsite_conversion.fb_pixel_lead" };

        private readonly HttpClient _http;
        private readonly MetaMarketingOptions _options;

        public MetaGraphClient(HttpClient http, IOptions<MetaMarketingOptions> options)
        {
            _http = http;
            _options = options.Value;
            _http.BaseAddress ??= new Uri("https://graph.facebook.com/");
            _http.Timeout = UploadTimeout; // ordinary calls are capped tighter per request
        }

        public bool IsConfigured => _options.IsConfigured;

        /// What is still missing before everything works; shown to staff so they know what to ask the admin for.
        public List<string> MissingSettings()
        {
            var missing = new List<string>();
            if (string.IsNullOrWhiteSpace(_options.AccessToken)) missing.Add("MetaMarketing:AccessToken");
            if (string.IsNullOrWhiteSpace(_options.AdAccountId)) missing.Add("MetaMarketing:AdAccountId");
            if (string.IsNullOrWhiteSpace(_options.PageId)) missing.Add("MetaMarketing:PageId (needed for lead-form queries)");
            return missing;
        }

        public MetaMarketingOptions Options => _options;

        /// Daily insights for one ad between two dates (inclusive), following pagination.
        public async Task<List<MetaInsightDay>> GetAdInsightsAsync(string adId, DateOnly since, DateOnly until, CancellationToken ct = default)
        {
            var range = JsonSerializer.Serialize(new { since = since.ToString("yyyy-MM-dd"), until = until.ToString("yyyy-MM-dd") });
            var url = Url($"{adId}/insights", new()
            {
                ["fields"] = InsightFields,
                ["time_increment"] = "1",
                ["time_range"] = range,
                ["limit"] = "100",
            });

            var days = new List<MetaInsightDay>();
            while (url != null)
            {
                using var doc = await GetAsync(url, ct);
                foreach (var row in doc.RootElement.GetProperty("data").EnumerateArray())
                    days.Add(ParseDay(row));

                url = doc.RootElement.TryGetProperty("paging", out var paging) && paging.TryGetProperty("next", out var next)
                    ? next.GetString()
                    : null;
            }
            return days;
        }

        private const string InsightFields = "date_start,impressions,reach,clicks,ctr,cpc,cpm,frequency,spend,inline_link_clicks,outbound_clicks,actions";

        /// Currency and time zone of the ad account.
        public Task<MetaAccountInfo> GetAccountAsync(CancellationToken ct = default) =>
            GetAccountAsync(_options.AdAccountPath ?? throw new MetaGraphException("MetaMarketing:AdAccountId is not set."), ct);

        private async Task<MetaAccountInfo> GetAccountAsync(string path, CancellationToken ct)
        {
            using var doc = await GetAsync(Url(path, new() { ["fields"] = "name,currency,timezone_name" }), ct);
            return new MetaAccountInfo(Str(doc.RootElement, "name"), Str(doc.RootElement, "currency") ?? "USD", Str(doc.RootElement, "timezone_name"));
        }

        /// Every ad of the account with its campaign, ad set and creative CTA.
        public async Task<List<MetaAdInfo>> GetAccountAdsAsync(CancellationToken ct = default)
        {
            var all = new List<MetaAdInfo>();
            var accounts = _options.AdAccountPaths;
            if (accounts.Length == 0) throw new MetaGraphException("MetaMarketing:AdAccountId is not set.");
            foreach (var account in accounts)
            {
                var currency = (await GetAccountAsync(account, ct)).Currency;
                all.AddRange((await GetAccountAdsAsync(account, ct)).Select(a => a with { Currency = currency }));
            }
            return all;
        }

        private async Task<List<MetaAdInfo>> GetAccountAdsAsync(string path, CancellationToken ct)
        {
            var url = Url($"{path}/ads", new()
            {
                ["fields"] = "id,name,effective_status,created_time,campaign{id,name,objective,daily_budget,lifetime_budget},adset{id,name,daily_budget,lifetime_budget,start_time,end_time},creative{title,body,call_to_action_type}",
                ["limit"] = "100",
            });

            var ads = new List<MetaAdInfo>();
            while (url != null)
            {
                using var doc = await GetAsync(url, ct);
                foreach (var row in doc.RootElement.GetProperty("data").EnumerateArray())
                {
                    var id = Str(row, "id");
                    if (id == null) continue;
                    JsonElement campaign = default, adset = default, creative = default;
                    var hasCampaign = row.TryGetProperty("campaign", out campaign);
                    var hasAdset = row.TryGetProperty("adset", out adset);
                    var hasCreative = row.TryGetProperty("creative", out creative);

                    // Budgets sit on the ad set or, with campaign budget optimisation, on the campaign. Minor units -> major.
                    decimal? Budget(string field)
                    {
                        var v = (hasAdset ? Str(adset, field) : null) ?? (hasCampaign ? Str(campaign, field) : null);
                        return decimal.TryParse(v, NumberStyles.Any, CultureInfo.InvariantCulture, out var d) && d > 0 ? d / 100m : null;
                    }

                    ads.Add(new MetaAdInfo(id, Str(row, "name") ?? id, Str(row, "effective_status"),
                        hasCampaign ? Str(campaign, "id") : null, hasCampaign ? Str(campaign, "name") : null,
                        hasAdset ? Str(adset, "id") : null, hasAdset ? Str(adset, "name") : null,
                        hasCampaign ? Str(campaign, "objective") : null,
                        hasCreative ? Str(creative, "call_to_action_type") : null,
                        hasCreative ? Str(creative, "title") : null, hasCreative ? Str(creative, "body") : null,
                        Budget("daily_budget"), Budget("lifetime_budget"),
                        hasAdset && adset.TryGetProperty("start_time", out var st) ? ParseTime(st) : null,
                        hasAdset && adset.TryGetProperty("end_time", out var et) ? ParseTime(et) : null,
                        row.TryGetProperty("created_time", out var created) ? ParseTime(created) : null));
                }
                url = doc.RootElement.TryGetProperty("paging", out var paging) && paging.TryGetProperty("next", out var next) ? next.GetString() : null;
            }
            return ads;
        }

        /// Daily insights for every ad of the account in one paginated call: (adId, day).
        public async Task<List<(string AdId, MetaInsightDay Day)>> GetAccountInsightsAsync(DateOnly since, DateOnly until, CancellationToken ct = default)
        {
            var accounts = _options.AdAccountPaths;
            if (accounts.Length == 0) throw new MetaGraphException("MetaMarketing:AdAccountId is not set.");
            var all = new List<(string AdId, MetaInsightDay Day)>();
            foreach (var account in accounts) all.AddRange(await GetAccountInsightsAsync(account, since, until, ct));
            return all;
        }

        private async Task<List<(string AdId, MetaInsightDay Day)>> GetAccountInsightsAsync(string path, DateOnly since, DateOnly until, CancellationToken ct)
        {
            var range = JsonSerializer.Serialize(new { since = since.ToString("yyyy-MM-dd"), until = until.ToString("yyyy-MM-dd") });
            var url = Url($"{path}/insights", new()
            {
                ["level"] = "ad",
                ["fields"] = "ad_id," + InsightFields,
                ["time_increment"] = "1",
                ["time_range"] = range,
                ["limit"] = "500",
            });

            var rows = new List<(string, MetaInsightDay)>();
            while (url != null)
            {
                using var doc = await GetAsync(url, ct);
                foreach (var row in doc.RootElement.GetProperty("data").EnumerateArray())
                {
                    var adId = Str(row, "ad_id");
                    if (adId != null) rows.Add((adId, ParseDay(row)));
                }
                url = doc.RootElement.TryGetProperty("paging", out var paging) && paging.TryGetProperty("next", out var next) ? next.GetString() : null;
            }
            return rows;
        }

        /// ACTIVE, PAUSED, CAMPAIGN_PAUSED, ADSET_PAUSED, DISAPPROVED, PENDING_REVIEW, ARCHIVED, DELETED, …
        public async Task<string?> GetAdEffectiveStatusAsync(string adId, CancellationToken ct = default)
        {
            using var doc = await GetAsync(Url(adId, new() { ["fields"] = "effective_status" }), ct);
            return doc.RootElement.TryGetProperty("effective_status", out var s) ? s.GetString() : null;
        }

        private const string LeadFields = "id,ad_id,form_id,field_data,created_time";

        /// One lead-ad submission (needs leads_retrieval on the Page).
        public async Task<MetaLead> GetLeadAsync(string leadgenId, CancellationToken ct = default)
        {
            using var doc = await GetAsync(Url(leadgenId, new() { ["fields"] = LeadFields }), ct);
            return ParseLead(doc.RootElement, leadgenId);
        }

        /// Every lead a form received after <paramref name="sinceUnixSeconds"/>, following pagination.
        public async Task<List<MetaLead>> GetFormLeadsAsync(string formId, long sinceUnixSeconds, CancellationToken ct = default)
        {
            var filtering = JsonSerializer.Serialize(new[] { new { field = "time_created", @operator = "GREATER_THAN", value = sinceUnixSeconds } });
            var url = Url($"{formId}/leads", new()
            {
                ["fields"] = LeadFields,
                ["filtering"] = filtering,
                ["limit"] = "100",
            });

            var leads = new List<MetaLead>();
            while (url != null)
            {
                using var doc = await GetAsync(url, ct);
                foreach (var row in doc.RootElement.GetProperty("data").EnumerateArray())
                    leads.Add(ParseLead(row, null));

                url = doc.RootElement.TryGetProperty("paging", out var paging) && paging.TryGetProperty("next", out var next)
                    ? next.GetString()
                    : null;
            }
            return leads;
        }

        // ── Phase D: writes, targeting search, lead forms ───────────────────────

        /// POST /{path} with form fields (objects/arrays already JSON-encoded). Returns the response body.
        public async Task<JsonDocument> PostAsync(string path, Dictionary<string, string> fields, CancellationToken ct = default)
        {
            Authorize(fields, null);
            using var content = new FormUrlEncodedContent(fields);
            using var timeout = Linked(ct, CallTimeout);
            using var response = await _http.PostAsync($"{_options.ApiVersion}/{path}", content, timeout.Token);
            return await ReadAsync(response, timeout.Token);
        }

        /// POST /{path} as multipart with one file part (video uploads).
        public async Task<JsonDocument> PostFileAsync(string path, Dictionary<string, string> fields, string fileField,
            Stream file, string fileName, CancellationToken ct = default)
        {
            Authorize(fields, null);
            using var content = new MultipartFormDataContent();
            foreach (var (k, v) in fields) content.Add(new StringContent(v), k);
            content.Add(new StreamContent(file), fileField, fileName);
            using var timeout = Linked(ct, UploadTimeout);
            using var response = await _http.PostAsync($"{_options.ApiVersion}/{path}", content, timeout.Token);
            return await ReadAsync(response, timeout.Token);
        }

        /// GET /{path} with the given query; for one-off reads the typed methods don't cover.
        public Task<JsonDocument> GetObjectAsync(string path, Dictionary<string, string> query, CancellationToken ct = default) =>
            GetAsync(Url(path, query), ct);

        /// kind "interest" → adinterest search; "location" → cities/regions/countries (Bangladesh first).
        public async Task<List<MetaTargetingOption>> SearchTargetingAsync(string kind, string q, CancellationToken ct = default)
        {
            var query = kind == "location"
                ? new Dictionary<string, string>
                {
                    ["type"] = "adgeolocation",
                    ["q"] = q,
                    ["location_types"] = "[\"city\",\"region\",\"country\"]",
                    ["limit"] = "25",
                }
                : new Dictionary<string, string> { ["type"] = "adinterest", ["q"] = q, ["limit"] = "25" };

            using var doc = await GetAsync(Url("search", query), ct);
            var result = new List<MetaTargetingOption>();
            foreach (var row in doc.RootElement.GetProperty("data").EnumerateArray())
            {
                var name = Str(row, "name");
                if (name == null) continue;
                var place = string.Join(", ", new[] { Str(row, "region"), Str(row, "country_name") }.Where(s => !string.IsNullOrEmpty(s)));
                result.Add(kind == "location"
                    ? new MetaTargetingOption(null, Str(row, "key"), name, Str(row, "type"), place.Length > 0 ? place : null)
                    : new MetaTargetingOption(Str(row, "id"), null, name, "interest",
                        row.TryGetProperty("path", out var p) && p.ValueKind == JsonValueKind.Array
                            ? string.Join(" › ", p.EnumerateArray().Select(x => x.GetString())) : null));
            }
            return result;
        }

        /// The Page's lead forms. leadgen_forms wants a Page token, which the system-user token can mint.
        public async Task<List<MetaLeadForm>> GetLeadFormsAsync(CancellationToken ct = default)
        {
            var pageIds = _options.PageIds;
            if (pageIds.Length == 0) throw new MetaGraphException("MetaMarketing:PageId is not set.");

            var forms = new List<MetaLeadForm>();
            foreach (var pageId in pageIds)
            {
                string pageToken;
                using (var page = await GetAsync(Url(pageId, new() { ["fields"] = "access_token" }), ct))
                    pageToken = Str(page.RootElement, "access_token")
                        ?? throw new MetaGraphException($"The Meta token has no access to Page {pageId} (pages_manage_ads / pages_read_engagement).");

                var url = Url($"{pageId}/leadgen_forms", new() { ["fields"] = "id,name,status", ["limit"] = "100" }, pageToken);
                while (url != null)
                {
                    using var doc = await GetAsync(url, ct);
                    foreach (var row in doc.RootElement.GetProperty("data").EnumerateArray())
                        forms.Add(new MetaLeadForm(Str(row, "id")!, Str(row, "name") ?? "", Str(row, "status")));
                    url = doc.RootElement.TryGetProperty("paging", out var paging) && paging.TryGetProperty("next", out var next)
                        ? next.GetString()
                        : null;
                }
            }
            return forms;
        }

        private async Task<JsonDocument> GetAsync(string url, CancellationToken ct)
        {
            using var timeout = Linked(ct, CallTimeout);
            using var response = await _http.GetAsync(url, timeout.Token);
            return await ReadAsync(response, timeout.Token);
        }

        private static async Task<JsonDocument> ReadAsync(HttpResponseMessage response, CancellationToken ct)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            if (!response.IsSuccessStatusCode)
            {
                // Graph errors: { "error": { "message": "...", "error_user_title": "...", "error_user_msg": "...", "code": 100 } }
                // The user_* texts say what to fix (e.g. a housing targeting rule), so they win when present.
                string message = body;
                try
                {
                    using var err = JsonDocument.Parse(body);
                    if (err.RootElement.TryGetProperty("error", out var e))
                    {
                        var userMsg = Str(e, "error_user_msg");
                        var userTitle = Str(e, "error_user_title");
                        message = userMsg != null
                            ? (userTitle != null ? $"{userTitle}: {userMsg}" : userMsg)
                            : Str(e, "message") ?? body;
                    }
                }
                catch (JsonException) { }
                throw new MetaGraphException($"Meta API {(int)response.StatusCode}: {message}");
            }
            return JsonDocument.Parse(body);
        }

        private static CancellationTokenSource Linked(CancellationToken ct, TimeSpan after)
        {
            var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(after);
            return cts;
        }

        private string Url(string path, Dictionary<string, string> query, string? token = null)
        {
            Authorize(query, token);
            var qs = string.Join("&", query.Select(kv => $"{Uri.EscapeDataString(kv.Key)}={Uri.EscapeDataString(kv.Value)}"));
            return $"{_options.ApiVersion}/{path}?{qs}";
        }

        private void Authorize(Dictionary<string, string> parameters, string? token)
        {
            if (!IsConfigured) throw new MetaGraphException("Meta Marketing API is not configured (MetaMarketing:AccessToken).");

            token ??= _options.AccessToken!;
            parameters["access_token"] = token;
            if (!string.IsNullOrWhiteSpace(_options.AppSecret))
                parameters["appsecret_proof"] = AppSecretProof(token, _options.AppSecret!);
        }

        private static string AppSecretProof(string token, string secret)
        {
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
            return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();
        }

        private static MetaInsightDay ParseDay(JsonElement row)
        {
            var date = DateOnly.ParseExact(row.GetProperty("date_start").GetString()!, "yyyy-MM-dd", CultureInfo.InvariantCulture);

            var leads = 0;
            var messages = 0;
            if (row.TryGetProperty("actions", out var actions))
            {
                foreach (var a in actions.EnumerateArray())
                {
                    var type = a.GetProperty("action_type").GetString();
                    if (type != null && LeadActionTypes.Contains(type))
                        leads = Math.Max(leads, (int)Dec(a, "value"));
                    else if (type != null && type.StartsWith("onsite_conversion.messaging_conversation_started", StringComparison.Ordinal))
                        messages = Math.Max(messages, (int)Dec(a, "value"));
                }
            }

            // outbound_clicks is a list of { action_type, value }.
            long outbound = 0;
            if (row.TryGetProperty("outbound_clicks", out var ob) && ob.ValueKind == JsonValueKind.Array)
                foreach (var o in ob.EnumerateArray()) outbound += (long)Dec(o, "value");

            return new MetaInsightDay(
                date.Year * 10000 + date.Month * 100 + date.Day,
                (long)Dec(row, "impressions"),
                (long)Dec(row, "reach"),
                (long)Dec(row, "clicks"),
                Math.Round(Dec(row, "ctr"), 4),
                Math.Round(Dec(row, "spend"), 2),
                leads,
                row.GetRawText(),
                Math.Round(Dec(row, "cpc"), 4),
                Math.Round(Dec(row, "cpm"), 4),
                Math.Round(Dec(row, "frequency"), 4),
                (long)Dec(row, "inline_link_clicks"),
                outbound,
                messages);
        }

        private static MetaLead ParseLead(JsonElement row, string? fallbackId)
        {
            var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (row.TryGetProperty("field_data", out var data))
            {
                foreach (var f in data.EnumerateArray())
                {
                    var name = f.TryGetProperty("name", out var n) ? n.GetString() : null;
                    if (string.IsNullOrWhiteSpace(name) || !f.TryGetProperty("values", out var values)) continue;
                    var value = values.EnumerateArray()
                        .Select(v => v.ValueKind == JsonValueKind.String ? v.GetString() : v.GetRawText())
                        .FirstOrDefault(v => !string.IsNullOrWhiteSpace(v));
                    if (value != null) fields[name] = value.Trim();
                }
            }

            return new MetaLead(
                Str(row, "id") ?? fallbackId ?? throw new MetaGraphException("Meta lead without an id."),
                Str(row, "ad_id"),
                Str(row, "form_id"),
                row.TryGetProperty("created_time", out var created) ? ParseTime(created) : null,
                fields);
        }

        /// Ids come back as strings, but webhook payloads sometimes carry them as numbers.
        internal static string? Str(JsonElement e, string name) =>
            !e.TryGetProperty(name, out var v) ? null
            : v.ValueKind == JsonValueKind.String ? v.GetString()
            : v.ValueKind == JsonValueKind.Number ? v.GetRawText()
            : null;

        /// "2026-10-20T08:15:00+0000" from the Graph API, or unix seconds from the webhook → unix ms.
        private static long? ParseTime(JsonElement v)
        {
            if (v.ValueKind == JsonValueKind.Number && v.TryGetInt64(out var secs))
                return secs * 1000;
            if (v.ValueKind != JsonValueKind.String) return null;

            var s = v.GetString();
            if (string.IsNullOrWhiteSpace(s)) return null;
            if (long.TryParse(s, out secs)) return secs * 1000;
            // .NET wants "+00:00"; Graph sends "+0000".
            if (s.Length > 5 && (s[^5] == '+' || s[^5] == '-') && s[^4..].All(char.IsDigit))
                s = s[..^2] + ":" + s[^2..];
            return DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var dto)
                ? dto.ToUnixTimeMilliseconds()
                : null;
        }

        /// Graph returns numbers as strings ("123.45").
        private static decimal Dec(JsonElement e, string name) =>
            e.TryGetProperty(name, out var v) && decimal.TryParse(v.ValueKind == JsonValueKind.String ? v.GetString() : v.GetRawText(),
                NumberStyles.Any, CultureInfo.InvariantCulture, out var d) ? d : 0m;
    }
}
