using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Messaging;
using ProBix.Hubs;
using ProBix.Service;

namespace ProBix.Service.Messaging
{
    public record WhatsAppMessageDto(int Id, int ConversationId, string? WaMessageId, string Direction, string Sender, string Body, string Status, string? ErrorText, int? StaffUserId, long SentAt);

    public record WhatsAppConversationDto(int Id, string WaId, string? ProfileName, string Channel, string? VisitorPhone, long LastMessageAt, long? LastInboundAt, string? LastMessagePreview, int UnreadCount, bool BotPaused, bool CanReply);

    /// <summary>What the website visitor may see of a message: never staff ids or internal status.</summary>
    public record WebChatMessageDto(int Id, string Sender, string Body, long SentAt);

    public record WebChatStartResult(string Token, IReadOnlyList<WebChatMessageDto> Messages);

    public class WhatsAppSendException : Exception
    {
        public WhatsAppSendException(string message) : base(message) { }
    }

    /// <summary>
    /// Stores WhatsApp traffic for the staff inbox and sends staff replies through the Meta Cloud API.
    /// Inbound/bot messages arrive from n8n (it owns the Meta webhook); staff replies go out from here directly.
    /// Config: WhatsAppCloud:AccessToken, WhatsAppCloud:PhoneNumberId, WhatsAppCloud:ApiVersion (default v25.0).
    /// </summary>
    public class WhatsAppInboxService
    {
        public const long ReplyWindowMs = 24L * 60 * 60 * 1000;
        /// <summary>How long a staff reply keeps the n8n bot quiet for that customer.</summary>
        public const long BotPauseMs = 24L * 60 * 60 * 1000;

        private readonly AppDbContext _db;
        private readonly IHubContext<WhatsAppInboxHub> _hub;
        private readonly IHttpClientFactory _http;
        private readonly IConfiguration _config;
        private readonly ILogger<WhatsAppInboxService> _logger;
        private readonly IAdQueryService _queries;

        public WhatsAppInboxService(AppDbContext db, IHubContext<WhatsAppInboxHub> hub, IHttpClientFactory http, IConfiguration config, ILogger<WhatsAppInboxService> logger, IAdQueryService queries)
        {
            _db = db; _hub = hub; _http = http; _config = config; _logger = logger; _queries = queries;
        }

        private static long Now() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        public static string Normalize(string? waId) => new string((waId ?? "").Where(char.IsDigit).ToArray());

        public static WhatsAppMessageDto ToDto(WhatsAppMessage m) =>
            new(m.Id, m.ConversationId, m.WaMessageId, m.Direction.ToString().ToLowerInvariant(), m.Sender.ToString().ToLowerInvariant(), m.Body, m.Status.ToString().ToLowerInvariant(), m.ErrorText, m.StaffUserId, m.SentAt);

        public static WhatsAppConversationDto ToDto(WhatsAppConversation c)
        {
            var now = Now();
            var online = c.Channel != WhatsAppChannel.WhatsApp;
            return new(c.Id, c.WaId, c.ProfileName, c.Channel switch { WhatsAppChannel.Web => "web", WhatsAppChannel.Ai => "ai", _ => "whatsapp" }, c.VisitorPhone, c.LastMessageAt, c.LastInboundAt, c.LastMessagePreview, c.UnreadCount,
                c.Channel != WhatsAppChannel.Web && c.BotPausedUntil.HasValue && c.BotPausedUntil.Value > now,
                online || (c.LastInboundAt.HasValue && now - c.LastInboundAt.Value < ReplyWindowMs)); // the website chat has no 24-hour window
        }

        private static string Preview(string body) => body.Length <= 280 ? body : body[..280];

        private async Task<WhatsAppConversation> GetOrCreateAsync(string waId, string? profileName)
        {
            var conv = await _db.WhatsAppConversations.FirstOrDefaultAsync(c => c.WaId == waId);
            if (conv == null)
            {
                conv = new WhatsAppConversation { WaId = waId, ProfileName = profileName, LastMessageAt = Now() };
                _db.WhatsAppConversations.Add(conv);
            }
            else if (!string.IsNullOrWhiteSpace(profileName) && conv.ProfileName != profileName)
            {
                conv.ProfileName = profileName;
            }
            return conv;
        }

        private async Task BroadcastAsync(WhatsAppConversation conv, WhatsAppMessage msg)
        {
            try
            {
                await _hub.Clients.All.SendAsync("whatsappinbox:message", new { conversation = ToDto(conv), message = ToDto(msg) });
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "WhatsApp inbox broadcast failed.");
            }
        }

        /// <summary>Customer message from n8n. Idempotent on the Meta message id.</summary>
        public async Task<WhatsAppMessageDto?> IngestInboundAsync(string waId, string? name, string text, string? waMessageId, long? timestampMs)
        {
            waId = Normalize(waId);
            if (waId.Length == 0 || string.IsNullOrWhiteSpace(text)) return null;
            if (!string.IsNullOrEmpty(waMessageId) && await _db.WhatsAppMessages.AnyAsync(m => m.WaMessageId == waMessageId)) return null;

            var at = timestampMs is > 0 ? timestampMs.Value : Now();
            var conv = await GetOrCreateAsync(waId, name);
            conv.LastMessageAt = Math.Max(conv.LastMessageAt, at);
            conv.LastInboundAt = Math.Max(conv.LastInboundAt ?? 0, at);
            conv.LastMessagePreview = Preview(text);
            conv.UnreadCount++;

            var msg = new WhatsAppMessage
            {
                Conversation = conv, WaMessageId = string.IsNullOrEmpty(waMessageId) ? null : waMessageId,
                Direction = WhatsAppDirection.Inbound, Sender = WhatsAppSender.Customer, Body = text,
                Status = WhatsAppMessageStatus.Received, SentAt = at,
            };
            _db.WhatsAppMessages.Add(msg);
            await _db.SaveChangesAsync();
            await BroadcastAsync(conv, msg);

            // First message from this number -> a Form Query for the call center to follow up (best effort, never blocks the chat).
            if (conv.Channel == WhatsAppChannel.WhatsApp)
            {
                try { await _queries.CreateFromWhatsAppAsync(new WhatsAppChatLeadInput(waId, conv.ProfileName, text, at)); }
                catch (Exception ex) { _logger.LogError(ex, "Creating a Form Query for WhatsApp {WaId} failed.", waId); }
            }
            return ToDto(msg);
        }

        /// <summary>Reply the n8n bot already sent.</summary>
        public async Task<WhatsAppMessageDto?> RecordBotReplyAsync(string waId, string text, string? waMessageId)
        {
            waId = Normalize(waId);
            if (waId.Length == 0 || string.IsNullOrWhiteSpace(text)) return null;
            if (!string.IsNullOrEmpty(waMessageId) && await _db.WhatsAppMessages.AnyAsync(m => m.WaMessageId == waMessageId)) return null;

            var at = Now();
            var conv = await GetOrCreateAsync(waId, null);
            conv.LastMessageAt = Math.Max(conv.LastMessageAt, at);
            conv.LastMessagePreview = Preview(text);

            var msg = new WhatsAppMessage
            {
                Conversation = conv, WaMessageId = string.IsNullOrEmpty(waMessageId) ? null : waMessageId,
                Direction = WhatsAppDirection.Outbound, Sender = WhatsAppSender.Bot, Body = text,
                Status = WhatsAppMessageStatus.Sent, SentAt = at,
            };
            _db.WhatsAppMessages.Add(msg);
            await _db.SaveChangesAsync();
            await BroadcastAsync(conv, msg);
            return ToDto(msg);
        }

        public async Task<bool> IsBotActiveAsync(string waId)
        {
            waId = Normalize(waId);
            var until = await _db.WhatsAppConversations.AsNoTracking().Where(c => c.WaId == waId).Select(c => c.BotPausedUntil).FirstOrDefaultAsync();
            return !(until.HasValue && until.Value > Now());
        }

        /// <summary>Staff reply: sent through the Cloud API, stored, bot paused for BotPauseMs.</summary>
        public async Task<WhatsAppMessageDto> SendStaffReplyAsync(int conversationId, string text, int staffUserId)
        {
            text = (text ?? "").Trim();
            if (text.Length == 0) throw new WhatsAppSendException("Message is empty.");
            if (text.Length > 4096) throw new WhatsAppSendException("Message is too long (max 4096 characters).");

            var conv = await _db.WhatsAppConversations.FirstOrDefaultAsync(c => c.Id == conversationId)
                       ?? throw new WhatsAppSendException("Conversation not found.");
            var now = Now();
            if (conv.Channel != WhatsAppChannel.WhatsApp) return await StoreWebStaffReplyAsync(conv, text, staffUserId, now);
            if (!conv.LastInboundAt.HasValue || now - conv.LastInboundAt.Value >= ReplyWindowMs)
                throw new WhatsAppSendException("The 24-hour WhatsApp reply window has closed. Wait for the customer to message again.");

            var token = _config["WhatsAppCloud:AccessToken"];
            var phoneId = _config["WhatsAppCloud:PhoneNumberId"];
            if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(phoneId))
                throw new WhatsAppSendException("WhatsApp sending is not configured on the server (WhatsAppCloud:AccessToken / PhoneNumberId).");

            var version = _config["WhatsAppCloud:ApiVersion"] ?? "v25.0";
            using var req = new HttpRequestMessage(HttpMethod.Post, $"https://graph.facebook.com/{version}/{phoneId}/messages");
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            req.Content = new StringContent(JsonSerializer.Serialize(new
            {
                messaging_product = "whatsapp", to = conv.WaId, type = "text", text = new { body = text },
            }), Encoding.UTF8, "application/json");

            string? waMessageId = null;
            string? error = null;
            try
            {
                var client = _http.CreateClient();
                client.Timeout = TimeSpan.FromSeconds(20);
                using var resp = await client.SendAsync(req);
                var json = await resp.Content.ReadAsStringAsync();
                if (resp.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(json);
                    if (doc.RootElement.TryGetProperty("messages", out var arr) && arr.GetArrayLength() > 0 && arr[0].TryGetProperty("id", out var id))
                        waMessageId = id.GetString();
                }
                else
                {
                    error = "WhatsApp rejected the message.";
                    try
                    {
                        using var doc = JsonDocument.Parse(json);
                        if (doc.RootElement.TryGetProperty("error", out var e) && e.TryGetProperty("message", out var m)) error = m.GetString();
                    }
                    catch (JsonException) { }
                    _logger.LogWarning("WhatsApp send failed ({Status}) for conversation {Id}: {Error}", (int)resp.StatusCode, conv.Id, error);
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                error = "Could not reach WhatsApp. Try again.";
                _logger.LogWarning(ex, "WhatsApp send request failed for conversation {Id}.", conv.Id);
            }

            var msg = new WhatsAppMessage
            {
                Conversation = conv, WaMessageId = waMessageId, Direction = WhatsAppDirection.Outbound, Sender = WhatsAppSender.Staff,
                Body = text, Status = error == null ? WhatsAppMessageStatus.Sent : WhatsAppMessageStatus.Failed,
                ErrorText = error is { Length: > 500 } ? error[..500] : error, StaffUserId = staffUserId, SentAt = now,
            };
            _db.WhatsAppMessages.Add(msg);
            if (error == null)
            {
                conv.LastMessageAt = Math.Max(conv.LastMessageAt, now);
                conv.LastMessagePreview = Preview(text);
                conv.BotPausedUntil = now + BotPauseMs;
                conv.UnreadCount = 0;
            }
            await _db.SaveChangesAsync();
            await BroadcastAsync(conv, msg);
            return ToDto(msg);
        }

        // ---------- website live chat ----------

        public const int WebMessageMaxLength = 1000;
        private const int WebMessagesPerDay = 300;

        private static string HashToken(string token) => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();

        private static WebChatMessageDto ToWebDto(WhatsAppMessage m) => new(m.Id, m.Direction == WhatsAppDirection.Inbound ? "visitor" : "staff", m.Body, m.SentAt);

        private async Task<WhatsAppConversation?> FindWebConversationAsync(string? token)
        {
            if (string.IsNullOrWhiteSpace(token) || token.Length > 128) return null;
            var hash = HashToken(token);
            return await _db.WhatsAppConversations.FirstOrDefaultAsync(c => c.VisitorTokenHash == hash && c.Channel == WhatsAppChannel.Web);
        }

        private async Task<WhatsAppMessage> AddWebVisitorMessageAsync(WhatsAppConversation conv, string text)
        {
            var at = Now();
            conv.LastMessageAt = at;
            conv.LastInboundAt = at;
            conv.LastMessagePreview = Preview(text);
            conv.UnreadCount++;
            var msg = new WhatsAppMessage
            {
                Conversation = conv, Direction = WhatsAppDirection.Inbound, Sender = WhatsAppSender.Customer, Body = text,
                Status = WhatsAppMessageStatus.Received, SentAt = at,
            };
            _db.WhatsAppMessages.Add(msg);
            await _db.SaveChangesAsync();
            await BroadcastAsync(conv, msg);
            return msg;
        }

        /// <summary>A visitor opens a chat on the website: creates the conversation and stores the first message. The returned token is the visitor's session.</summary>
        public async Task<WebChatStartResult> StartWebChatAsync(string name, string phone, string text)
        {
            name = (name ?? "").Trim();
            text = (text ?? "").Trim();
            var digits = Normalize(phone);
            if (name.Length < 2 || name.Length > 100) throw new WhatsAppSendException("Please enter your name.");
            if (digits.Length < 10 || digits.Length > 15) throw new WhatsAppSendException("Please enter a valid phone number.");
            if (text.Length == 0 || text.Length > WebMessageMaxLength) throw new WhatsAppSendException($"Please write a message (up to {WebMessageMaxLength} characters).");

            var token = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)).Replace('+', '-').Replace('/', '_').TrimEnd('=');
            var conv = new WhatsAppConversation
            {
                WaId = "web-" + Guid.NewGuid().ToString("N")[..12], ProfileName = name, Channel = WhatsAppChannel.Web,
                VisitorTokenHash = HashToken(token), VisitorPhone = digits, LastMessageAt = Now(),
            };
            _db.WhatsAppConversations.Add(conv);
            var msg = await AddWebVisitorMessageAsync(conv, text);
            return new WebChatStartResult(token, new[] { ToWebDto(msg) });
        }

        public async Task<WebChatMessageDto> PostWebMessageAsync(string? token, string text)
        {
            text = (text ?? "").Trim();
            if (text.Length == 0 || text.Length > WebMessageMaxLength) throw new WhatsAppSendException($"Please write a message (up to {WebMessageMaxLength} characters).");
            var conv = await FindWebConversationAsync(token) ?? throw new WhatsAppSendException("Chat not found.");
            var since = Now() - 24L * 60 * 60 * 1000;
            if (await _db.WhatsAppMessages.CountAsync(m => m.ConversationId == conv.Id && m.Direction == WhatsAppDirection.Inbound && m.SentAt > since) >= WebMessagesPerDay)
                throw new WhatsAppSendException("Too many messages today. Please call us instead.");
            return ToWebDto(await AddWebVisitorMessageAsync(conv, text));
        }

        /// <summary>Messages newer than afterId (0 = all, newest 100). Null when the token is unknown.</summary>
        public async Task<IReadOnlyList<WebChatMessageDto>?> GetWebMessagesAsync(string? token, int afterId)
        {
            var conv = await FindWebConversationAsync(token);
            if (conv == null) return null;
            var rows = await _db.WhatsAppMessages.AsNoTracking()
                .Where(m => m.ConversationId == conv.Id && m.Id > afterId && m.Status != WhatsAppMessageStatus.Failed)
                .OrderByDescending(m => m.Id).Take(100).ToListAsync();
            rows.Reverse();
            return rows.Select(ToWebDto).ToList();
        }

        private async Task<WhatsAppMessageDto> StoreWebStaffReplyAsync(WhatsAppConversation conv, string text, int staffUserId, long now)
        {
            var msg = new WhatsAppMessage
            {
                Conversation = conv, Direction = WhatsAppDirection.Outbound, Sender = WhatsAppSender.Staff, Body = text,
                Status = WhatsAppMessageStatus.Sent, StaffUserId = staffUserId, SentAt = now,
            };
            _db.WhatsAppMessages.Add(msg);
            conv.LastMessageAt = Math.Max(conv.LastMessageAt, now);
            conv.LastMessagePreview = Preview(text);
            conv.UnreadCount = 0;
            // a person took over an AI chat: the assistant stays quiet for this visitor until staff resume it
            if (conv.Channel == WhatsAppChannel.Ai) conv.BotPausedUntil = now + BotPauseMs;
            await _db.SaveChangesAsync();
            await BroadcastAsync(conv, msg);
            return ToDto(msg);
        }

        /// <summary>Adds a message to an online (website) conversation, updates its list fields, saves and pushes it to the staff inbox.</summary>
        public async Task<WhatsAppMessage> AppendAsync(WhatsAppConversation conv, WhatsAppDirection direction, WhatsAppSender sender, string body, string? payload = null)
        {
            var at = Now();
            conv.LastMessageAt = Math.Max(conv.LastMessageAt, at);
            conv.LastMessagePreview = Preview(body);
            if (direction == WhatsAppDirection.Inbound)
            {
                conv.LastInboundAt = at;
                conv.UnreadCount++;
            }
            var msg = new WhatsAppMessage
            {
                Conversation = conv, Direction = direction, Sender = sender, Body = body, Payload = payload,
                Status = direction == WhatsAppDirection.Inbound ? WhatsAppMessageStatus.Received : WhatsAppMessageStatus.Sent, SentAt = at,
            };
            _db.WhatsAppMessages.Add(msg);
            await _db.SaveChangesAsync();
            await BroadcastAsync(conv, msg);
            return msg;
        }

        public async Task<WhatsAppConversationDto?> SetBotPausedAsync(int conversationId, bool paused)
        {
            var conv = await _db.WhatsAppConversations.FirstOrDefaultAsync(c => c.Id == conversationId);
            if (conv == null) return null;
            conv.BotPausedUntil = paused ? Now() + BotPauseMs : null;
            await _db.SaveChangesAsync();
            var dto = ToDto(conv);
            await _hub.Clients.All.SendAsync("whatsappinbox:conversation", dto);
            return dto;
        }

        public async Task<WhatsAppConversationDto?> MarkReadAsync(int conversationId)
        {
            var conv = await _db.WhatsAppConversations.FirstOrDefaultAsync(c => c.Id == conversationId);
            if (conv == null) return null;
            if (conv.UnreadCount != 0)
            {
                conv.UnreadCount = 0;
                await _db.SaveChangesAsync();
            }
            var dto = ToDto(conv);
            await _hub.Clients.All.SendAsync("whatsappinbox:conversation", dto);
            return dto;
        }
    }
}
