using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using ProBix.Data;
using ProBix.Entity.Messaging;
using ProBix.Service.Listing;
using ProBix.Service.Submission;

namespace ProBix.Service.Messaging
{
    /// <summary>A property shown inside the chat. Built from Probix's own listing snapshot, never from what the AI wrote.</summary>
    public record AiPropertyCard(string PropertyId, string Slug, string? Title, string Purpose, string Type, string? Area, string? City, decimal? Price, decimal? SizeValue, string? SizeUnit, int? Bedrooms, int? Bathrooms, string? Image);

    /// <summary>SenderName is set only for a staff reply: the name of the advisor who wrote it, shown to the visitor.</summary>
    public record AiChatMessageDto(int Id, string Sender, string Body, long SentAt, IReadOnlyList<string> QuickReplies, IReadOnlyList<AiPropertyCard> Properties, bool LeadCaptured, string? SenderName = null);

    public record AiChatReply(string Token, IReadOnlyList<AiChatMessageDto> Messages, bool HumanTakeover);

    /// <summary>The chat token is unknown (expired or never existed).</summary>
    public class AiChatGoneException : Exception { }

    /// <summary>
    /// Public AI property assistant. Every message is stored in the staff inbox (channel "ai"); the reply comes from an n8n workflow
    /// (config AiAssistant:WebhookUrl + AiAssistant:Secret) that knows the business rules and searches the live inventory.
    /// When a visitor shares a name and phone, a call-center query is created (Form Queries). When n8n is not configured or fails,
    /// the visitor gets a polite fallback and the chat simply waits for staff, so no message is ever lost.
    /// </summary>
    public class AiChatService
    {
        private const int MaxLength = 1000;
        private const int PerChatPerDay = 200;
        private const int HistoryTurns = 12;

        private readonly AppDbContext _db;
        private readonly WhatsAppInboxService _inbox;
        private readonly IPublicListingStore _store;
        private readonly IAdQueryService _queries;
        private readonly IHttpClientFactory _http;
        private readonly IConfiguration _config;
        private readonly IMemoryCache _cache;
        private readonly ILogger<AiChatService> _logger;

        public AiChatService(AppDbContext db, WhatsAppInboxService inbox, IPublicListingStore store, IAdQueryService queries, IHttpClientFactory http, IConfiguration config, IMemoryCache cache, ILogger<AiChatService> logger)
        {
            _db = db; _inbox = inbox; _store = store; _queries = queries; _http = http; _config = config; _cache = cache; _logger = logger;
        }

        private static long Now() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        private static string HashToken(string token) => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();

        private static string NormalizeCode(string? code) => new string((code ?? "").Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();

        private static bool Bangla(string? locale) => string.Equals(locale, "bn", StringComparison.OrdinalIgnoreCase);

        private async Task<WhatsAppConversation?> FindAsync(string? token)
        {
            if (string.IsNullOrWhiteSpace(token) || token.Length > 128) return null;
            var hash = HashToken(token);
            return await _db.WhatsAppConversations.FirstOrDefaultAsync(c => c.VisitorTokenHash == hash && c.Channel == WhatsAppChannel.Ai);
        }

        // ---------- public entry points ----------

        /// <summary>The visitor says something. Creates the chat on the first message.</summary>
        public async Task<AiChatReply> SendAsync(string? token, string text, string? locale, string? propertyId, string mediaOrigin)
        {
            text = (text ?? "").Trim();
            if (text.Length == 0 || text.Length > MaxLength) throw new WhatsAppSendException($"Please write a message (up to {MaxLength} characters).");

            WhatsAppConversation conv;
            if (string.IsNullOrWhiteSpace(token))
            {
                token = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)).Replace('+', '-').Replace('/', '_').TrimEnd('=');
                conv = new WhatsAppConversation
                {
                    WaId = "ai-" + Guid.NewGuid().ToString("N")[..12], ProfileName = Bangla(locale) ? "ওয়েবসাইট ভিজিটর (AI)" : "Website visitor (AI)",
                    Channel = WhatsAppChannel.Ai, VisitorTokenHash = HashToken(token), LastMessageAt = Now(),
                };
                _db.WhatsAppConversations.Add(conv);
            }
            else
            {
                conv = await FindAsync(token) ?? throw new AiChatGoneException();
                var since = Now() - 24L * 60 * 60 * 1000;
                if (await _db.WhatsAppMessages.CountAsync(m => m.ConversationId == conv.Id && m.Direction == WhatsAppDirection.Inbound && m.SentAt > since) >= PerChatPerDay)
                    throw new WhatsAppSendException("Too many messages today. Please call us instead.");
            }

            var snapshot = await _store.GetAsync();
            var visitor = await _inbox.AppendAsync(conv, WhatsAppDirection.Inbound, WhatsAppSender.Customer, text);
            var result = new List<AiChatMessageDto> { ToDto(visitor, snapshot, mediaOrigin) };

            // a staff member (or the assistant itself) handed this chat to people: the assistant stays quiet
            if (conv.BotPausedUntil.HasValue && conv.BotPausedUntil.Value > Now())
                return new AiChatReply(token, result, true);

            var answer = await AskAssistantAsync(conv, text, locale, propertyId);
            if (answer == null)
            {
                var fallback = Bangla(locale)
                    ? "ধন্যবাদ! আমাদের একজন অ্যাডভাইজার শীঘ্রই এখানে উত্তর দেবেন। চাইলে এখনই কল বা হোয়াটসঅ্যাপও করতে পারেন।"
                    : "Thank you! One of our advisors will reply here shortly. You can also call or WhatsApp us right now.";
                result.Add(ToDto(await _inbox.AppendAsync(conv, WhatsAppDirection.Outbound, WhatsAppSender.Bot, fallback), snapshot, mediaOrigin));
                return new AiChatReply(token, result, false);
            }

            var leadCaptured = await TryCaptureLeadAsync(conv, answer.Lead, answer.PropertyCodes);
            if (answer.Handoff) conv.BotPausedUntil = Now() + WhatsAppInboxService.BotPauseMs;

            var payload = JsonSerializer.Serialize(new Payload(answer.QuickReplies, answer.PropertyCodes, leadCaptured));
            var bot = await _inbox.AppendAsync(conv, WhatsAppDirection.Outbound, WhatsAppSender.Bot, answer.Reply, payload);
            result.Add(ToDto(bot, snapshot, mediaOrigin));
            return new AiChatReply(token, result, answer.Handoff);
        }

        /// <summary>New messages (staff replies after a hand-off, or anything not yet shown). Null when the token is unknown.</summary>
        public async Task<IReadOnlyList<AiChatMessageDto>?> MessagesAsync(string? token, int afterId, string mediaOrigin)
        {
            var conv = await FindAsync(token);
            if (conv == null) return null;
            var rows = await _db.WhatsAppMessages.AsNoTracking()
                .Where(m => m.ConversationId == conv.Id && m.Id > afterId && m.Status != WhatsAppMessageStatus.Failed)
                .OrderByDescending(m => m.Id).Take(100).ToListAsync();
            rows.Reverse();
            var snapshot = await _store.GetAsync();
            // the visitor sees which advisor is answering: only the name, nothing else about the staff account
            var staffIds = rows.Where(m => m.Sender == WhatsAppSender.Staff && m.StaffUserId != null).Select(m => m.StaffUserId!.Value).Distinct().ToList();
            var names = staffIds.Count == 0
                ? new Dictionary<int, string?>()
                : await _db.Users.AsNoTracking().Where(u => staffIds.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.Name);
            return rows.Select(m => ToDto(m, snapshot, mediaOrigin, m.StaffUserId != null && names.TryGetValue(m.StaffUserId.Value, out var n) && !string.IsNullOrWhiteSpace(n) ? n.Trim() : null)).ToList();
        }

        /// <summary>"Talk to an advisor": the assistant steps back, staff are alerted, and the visitor's details (if given) become a call-center query.</summary>
        public async Task<AiChatReply> HandoffAsync(string? token, string? name, string? phone, string? locale, string mediaOrigin)
        {
            var conv = await FindAsync(token) ?? throw new AiChatGoneException();
            conv.BotPausedUntil = Now() + WhatsAppInboxService.BotPauseMs;
            conv.UnreadCount++; // makes the chat stand out in the inbox

            var captured = await TryCaptureLeadAsync(conv, new LeadInfo { Name = name, Phone = phone, Notes = "Asked to talk to an advisor." }, Array.Empty<string>());
            var text = Bangla(locale)
                ? "আপনার অনুরোধ আমাদের অ্যাডভাইজারদের জানানো হয়েছে। তাঁরা শীঘ্রই এখানে উত্তর দেবেন।" + (captured ? " আপনার নম্বরে কলও করা হতে পারে।" : "")
                : "I have asked our advisors to join this chat. They will reply here shortly." + (captured ? " They may also call the number you shared." : "");
            var payload = JsonSerializer.Serialize(new Payload(Array.Empty<string>(), Array.Empty<string>(), captured));
            var msg = await _inbox.AppendAsync(conv, WhatsAppDirection.Outbound, WhatsAppSender.Bot, text, payload);
            return new AiChatReply(token!, new[] { ToDto(msg, await _store.GetAsync(), mediaOrigin) }, true);
        }

        // ---------- n8n ----------

        private sealed record Payload(IReadOnlyList<string> Quick, IReadOnlyList<string> Codes, bool Lead);

        private sealed class LeadInfo
        {
            public string? Name, Phone, Purpose, PropertyType, Area, Budget, Bedrooms, Notes, Summary;
        }

        private sealed record Answer(string Reply, IReadOnlyList<string> QuickReplies, IReadOnlyList<string> PropertyCodes, LeadInfo? Lead, bool Handoff);

        private async Task<Answer?> AskAssistantAsync(WhatsAppConversation conv, string text, string? locale, string? propertyId)
        {
            var url = _config["AiAssistant:WebhookUrl"];
            if (string.IsNullOrWhiteSpace(url)) return null;

            // spend guard: every call costs money
            var limit = _config.GetValue("AiAssistant:DailyLimit", 3000);
            var key = "ai-chat-calls-" + DateTime.UtcNow.ToString("yyyyMMdd");
            var used = _cache.GetOrCreate(key, e => { e.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(26); return new int[1]; })!;
            if (Interlocked.Increment(ref used[0]) > limit) { _logger.LogWarning("AI chat daily limit ({Limit}) reached.", limit); return null; }

            var history = await _db.WhatsAppMessages.AsNoTracking()
                .Where(m => m.ConversationId == conv.Id)
                .OrderByDescending(m => m.Id).Skip(1).Take(HistoryTurns).ToListAsync(); // Skip(1): the message being answered is sent separately
            history.Reverse();

            var inventory = BuildInventory(await _store.GetAsync());

            var body = JsonSerializer.Serialize(new
            {
                inventory,
                sessionId = conv.WaId,
                message = text,
                locale = Bangla(locale) ? "bn" : "en",
                propertyId = string.IsNullOrWhiteSpace(propertyId) ? null : propertyId.Trim(),
                known = new { name = conv.VisitorPhone == null ? null : conv.ProfileName, phone = conv.VisitorPhone },
                history = history.Select(m => new { role = m.Sender == WhatsAppSender.Customer ? "user" : "assistant", content = m.Body }),
            });

            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Post, url) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
                var secret = _config["AiAssistant:Secret"];
                if (!string.IsNullOrEmpty(secret)) req.Headers.TryAddWithoutValidation("X-AI-Secret", secret);

                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(_config.GetValue("AiAssistant:TimeoutSeconds", 25)));
                using var resp = await _http.CreateClient().SendAsync(req, cts.Token);
                var json = await resp.Content.ReadAsStringAsync(cts.Token);
                if (!resp.IsSuccessStatusCode)
                {
                    _logger.LogWarning("AI assistant webhook answered {Status}.", (int)resp.StatusCode);
                    return null;
                }
                return Parse(json);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            {
                _logger.LogWarning(ex, "AI assistant webhook failed.");
                return null;
            }
        }

        // ---------- live inventory summary (so the quick-reply options match what we really have) ----------

        private static (string Version, object Data)? _inventoryCache;

        /// <summary>
        /// Per purpose (sell / rent / land): how many listings, the areas that really have stock, price bands taken from the actual
        /// prices, and the bedroom counts that exist. The assistant builds its tap-to-answer options from this, so it never offers
        /// an area or budget range we have nothing for. Cached per listing snapshot version.
        /// </summary>
        private static object BuildInventory(ListingSnapshot snap)
        {
            if (_inventoryCache is { } c && c.Version == snap.Version) return c.Data;

            object ForPurpose(Entity.Product.PurposeType purpose)
            {
                var items = snap.Items.Where(i => i.Purpose == purpose).ToList();
                var prices = items.Where(i => i.Price is > 0).Select(i => i.Price!.Value).OrderBy(p => p).ToList();
                return new
                {
                    count = items.Count,
                    areas = items.Where(i => i.Area.Length > 0).GroupBy(i => i.Area).OrderByDescending(g => g.Count()).Take(8).Select(g => new { name = g.Key, count = g.Count() }),
                    types = items.Where(i => i.TypeName.Length > 0).GroupBy(i => i.TypeName).OrderByDescending(g => g.Count()).Take(6).Select(g => new { name = g.Key, count = g.Count() }),
                    price_min = prices.Count > 0 ? prices[0] : (decimal?)null,
                    price_max = prices.Count > 0 ? prices[^1] : (decimal?)null,
                    // 3 cut points (quartiles) give 4 bands that each contain real listings; the assistant words them as "Under X", "X-Y", ... "Above Z"
                    price_cuts = prices.Count >= 4 ? new[] { NiceRound(prices[prices.Count / 4]), NiceRound(prices[prices.Count / 2]), NiceRound(prices[prices.Count * 3 / 4]) }.Distinct().ToArray() : Array.Empty<decimal>(),
                    bedrooms = items.Where(i => i.Bedrooms is > 0).GroupBy(i => i.Bedrooms!.Value).OrderBy(g => g.Key).Select(g => new { value = g.Key, count = g.Count() }),
                };
            }

            var data = new
            {
                currency = "BDT",
                sell = ForPurpose(Entity.Product.PurposeType.Sell),
                rent = ForPurpose(Entity.Product.PurposeType.Rent),
                land = ForPurpose(Entity.Product.PurposeType.Land),
            };
            _inventoryCache = (snap.Version, data);
            return data;
        }

        /// <summary>Round a price to a "speakable" number: 0.5 crore steps above 1 crore, 5 lakh steps above 10 lakh, else 5,000.</summary>
        private static decimal NiceRound(decimal v)
        {
            var step = v >= 10_000_000m ? 500_000m : v >= 1_000_000m ? 100_000m : v >= 100_000m ? 10_000m : 1_000m;
            var r = Math.Round(v / step) * step;
            return r > 0 ? r : step;
        }

        private static string? Str(JsonElement e, string name) =>
            e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind is JsonValueKind.String or JsonValueKind.Number ? v.ToString().Trim() : null;

        private static IReadOnlyList<string> StrList(JsonElement e, string name, int max, int maxLen) =>
            e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Array
                ? v.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()!.Trim()).Where(s => s.Length > 0).Select(s => s.Length > maxLen ? s[..maxLen] : s).Distinct().Take(max).ToList()
                : Array.Empty<string>();

        /// <summary>Tolerant parser: n8n may answer an object or a one-item array, and a model may leave fields out.</summary>
        private static Answer? Parse(string json)
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.ValueKind == JsonValueKind.Array) root = root.GetArrayLength() > 0 ? root[0] : default;
            if (root.ValueKind != JsonValueKind.Object) return null;

            var reply = Str(root, "reply") ?? Str(root, "output") ?? Str(root, "text");
            if (string.IsNullOrWhiteSpace(reply)) return null;
            if (reply.Length > 3000) reply = reply[..3000];

            LeadInfo? lead = null;
            if (root.TryGetProperty("lead", out var l) && l.ValueKind == JsonValueKind.Object)
                lead = new LeadInfo
                {
                    Name = Str(l, "name"), Phone = Str(l, "phone"), Purpose = Str(l, "purpose"), PropertyType = Str(l, "property_type"), Area = Str(l, "area"),
                    Budget = Str(l, "budget"), Bedrooms = Str(l, "bedrooms"), Notes = Str(l, "notes"), Summary = Str(l, "summary"),
                };
            var handoff = root.TryGetProperty("handoff", out var h) && h.ValueKind == JsonValueKind.True;
            return new Answer(reply, StrList(root, "quick_replies", 4, 60), StrList(root, "property_codes", 3, 30), lead, handoff);
        }

        // ---------- lead ----------

        private async Task<bool> TryCaptureLeadAsync(WhatsAppConversation conv, LeadInfo? lead, IReadOnlyList<string> codes)
        {
            if (lead == null) return false;
            var phone = SubmissionText.NormalizeBdPhone(lead.Phone);
            var name = (lead.Name ?? "").Trim();
            if (phone == null || name.Length < 2) return false;

            conv.ProfileName = name.Length > 100 ? name[..100] : name;
            conv.VisitorPhone = phone;
            try
            {
                await _queries.CreateFromAiChatAsync(new AiChatLeadInput(conv.WaId, name, phone, lead.Purpose, lead.PropertyType, lead.Area, lead.Budget, lead.Bedrooms,
                    codes.Count > 0 ? string.Join(", ", codes) : null, lead.Notes, lead.Summary));
                return true;
            }
            catch (Exception ex)
            {
                // the chat is stored and visible in the inbox, so staff still see the number; never fail the visitor over it
                _logger.LogError(ex, "Creating a call-center query from AI chat {Chat} failed.", conv.WaId);
                return false;
            }
        }

        // ---------- output ----------

        private static AiChatMessageDto ToDto(WhatsAppMessage m, ListingSnapshot snapshot, string mediaOrigin, string? staffName = null)
        {
            IReadOnlyList<string> quick = Array.Empty<string>();
            IReadOnlyList<AiPropertyCard> cards = Array.Empty<AiPropertyCard>();
            var lead = false;
            if (!string.IsNullOrEmpty(m.Payload))
            {
                try
                {
                    var p = JsonSerializer.Deserialize<Payload>(m.Payload, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    if (p != null)
                    {
                        quick = p.Quick ?? Array.Empty<string>();
                        lead = p.Lead;
                        var wanted = (p.Codes ?? Array.Empty<string>()).Select(NormalizeCode).ToList();
                        cards = wanted.Select(w => snapshot.Items.FirstOrDefault(i => NormalizeCode(i.PropertyId) == w)).Where(i => i != null).Select(i => Card(i!, mediaOrigin)).ToList();
                    }
                }
                catch (JsonException) { /* a damaged payload only loses the extras, the text is still shown */ }
            }
            var sender = m.Sender switch { WhatsAppSender.Customer => "visitor", WhatsAppSender.Staff => "staff", _ => "bot" };
            return new AiChatMessageDto(m.Id, sender, m.Body, m.SentAt, quick, cards, lead, m.Sender == WhatsAppSender.Staff ? staffName : null);
        }

        private static AiPropertyCard Card(ListingItem p, string mediaOrigin)
        {
            var img = p.Images.FirstOrDefault();
            var image = string.IsNullOrEmpty(img) ? null : img.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? img : $"{mediaOrigin.TrimEnd('/')}/uploads/{Uri.EscapeDataString(img)}";
            return new AiPropertyCard(p.PropertyId, p.Slug, p.Title, p.Purpose.ToString().ToLowerInvariant(), p.TypeName, p.Area, p.City, p.Price, p.SizeValue, p.SizeUnit, p.Bedrooms, p.Bathrooms, image);
        }
    }
}
