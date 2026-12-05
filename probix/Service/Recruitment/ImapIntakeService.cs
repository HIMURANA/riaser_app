using MailKit;
using MailKit.Net.Imap;
using MailKit.Search;
using MailKit.Security;
using Microsoft.EntityFrameworkCore;
using MimeKit;
using ProBix.Data;
using ProBix.Entity.Recruitment;
using System.Text.RegularExpressions;

namespace ProBix.Service.Recruitment
{
    /// Scanned = every email found in the look-back window; Examined = only those that quoted a job circular code.
    public record ImapRunSummary(int Examined, int Imported, int Duplicates, int Skipped, int Failed, string? Error, int Scanned = 0);

    public class ImapIntakeState
    {
        public bool Enabled { get; set; }
        public bool Configured { get; set; }
        public bool IsRunning { get; set; }
        public long? LastRunAt { get; set; }
        /// When the most recent check began — mail logged at or after this moment belongs to that check.
        public long? LastRunStartedAt { get; set; }
        public int LookbackDays { get; set; } = 3;
        public long? LastSuccessAt { get; set; }
        public string? LastError { get; set; }
        public ImapRunSummary? LastRun { get; set; }
        public string? Mailbox { get; set; }
    }

    public interface IImapIntakeRunner
    {
        ImapIntakeState State { get; }

        /// Reads the mailbox once. Safe to call while the background poller is idle; returns immediately if a run is already in progress.
        Task<ImapRunSummary> RunOnceAsync(CancellationToken ct = default);
    }

    /// Reads application emails straight from the HR mailbox over IMAP (built for Zoho Mail, works with any IMAP server).
    /// Every poll looks at recent mail, ignores anything already recorded in email_intake_log, ignores mail that is clearly
    /// not an application, and turns the rest into candidates via IEmailApplicationService. Mail is opened read-only,
    /// so nothing is marked read, moved or deleted in the mailbox.
    ///
    /// Settings (ImapIntake:*): Enabled, Host, Port, UseSsl, User, Password (falls back to the Smtp login), Folder,
    /// PollSeconds, LookbackDays, MaxPerRun. Keep the password in user-secrets / environment variables.
    public class ImapIntakeService : BackgroundService, IImapIntakeRunner
    {
        private const long MaxBytes = CvStorageService.MaxBytes;

        private readonly IConfiguration _config;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<ImapIntakeService> _logger;
        private readonly SemaphoreSlim _gate = new(1, 1);

        public ImapIntakeState State { get; } = new();

        public ImapIntakeService(IConfiguration config, IServiceScopeFactory scopeFactory, ILogger<ImapIntakeService> logger)
        {
            _config = config;
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        private record Settings(bool Enabled, string Host, int Port, bool UseSsl, string? User, string? Password, string Folder, int PollSeconds, int LookbackDays, int MaxPerRun)
        {
            public bool IsConfigured => !string.IsNullOrWhiteSpace(User) && !string.IsNullOrWhiteSpace(Password) && !string.IsNullOrWhiteSpace(Host);
        }

        private Settings Read()
        {
            int Int(string key, int fallback, int min, int max) => int.TryParse(_config[key], out var v) ? Math.Clamp(v, min, max) : fallback;

            return new Settings(
                Enabled: bool.TryParse(_config["ImapIntake:Enabled"], out var e) && e,
                Host: _config["ImapIntake:Host"] is { Length: > 0 } h ? h : "imap.zoho.com",
                Port: Int("ImapIntake:Port", 993, 1, 65535),
                UseSsl: !bool.TryParse(_config["ImapIntake:UseSsl"], out var ssl) || ssl,
                // Zoho uses the same login for sending and reading, so reuse the Smtp credentials unless overridden.
                User: _config["ImapIntake:User"] is { Length: > 0 } u ? u : _config["Smtp:User"],
                Password: _config["ImapIntake:Password"] is { Length: > 0 } p ? p : _config["Smtp:Password"],
                Folder: _config["ImapIntake:Folder"] is { Length: > 0 } f ? f : "INBOX",
                PollSeconds: Int("ImapIntake:PollSeconds", 120, 60, 3600),
                LookbackDays: Int("ImapIntake:LookbackDays", 3, 1, 30),
                MaxPerRun: Int("ImapIntake:MaxPerRun", 25, 1, 100));
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(20), stoppingToken); // let the app finish starting
                while (!stoppingToken.IsCancellationRequested)
                {
                    var cfg = Read();
                    State.Enabled = cfg.Enabled;
                    State.Configured = cfg.IsConfigured;
                    State.Mailbox = cfg.User;

                    if (cfg.Enabled)
                    {
                        try
                        {
                            await RunOnceAsync(stoppingToken);
                        }
                        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "IMAP intake run crashed");
                        }
                    }

                    await Task.Delay(TimeSpan.FromSeconds(cfg.PollSeconds), stoppingToken);
                }
            }
            catch (OperationCanceledException) { /* shutting down */ }
        }

        public async Task<ImapRunSummary> RunOnceAsync(CancellationToken ct = default)
        {
            if (!await _gate.WaitAsync(0, ct))
                return new ImapRunSummary(0, 0, 0, 0, 0, "A mailbox check is already running.");

            try
            {
                State.IsRunning = true;
                var cfg = Read();
                State.Enabled = cfg.Enabled;
                State.Configured = cfg.IsConfigured;
                State.Mailbox = cfg.User;
                State.LookbackDays = cfg.LookbackDays;
                State.LastRunStartedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

                ImapRunSummary summary;
                if (!cfg.IsConfigured)
                    summary = new ImapRunSummary(0, 0, 0, 0, 0, "Mailbox login is not configured (ImapIntake:User / Password, or the Smtp login).");
                else
                    summary = await PollAsync(cfg, ct);

                var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                State.LastRun = summary;
                State.LastRunAt = now;
                State.LastError = summary.Error;
                if (summary.Error == null) State.LastSuccessAt = now;
                return summary;
            }
            finally
            {
                State.IsRunning = false;
                _gate.Release();
            }
        }

        private async Task<ImapRunSummary> PollAsync(Settings cfg, CancellationToken ct)
        {
            int examined = 0, imported = 0, duplicates = 0, skipped = 0, failed = 0;

            try
            {
                using var client = new ImapClient { Timeout = 60_000 };
                await client.ConnectAsync(cfg.Host, cfg.Port, cfg.UseSsl ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTlsWhenAvailable, ct);
                await client.AuthenticateAsync(cfg.User!, cfg.Password!, ct);

                var folder = cfg.Folder.Equals("INBOX", StringComparison.OrdinalIgnoreCase) ? client.Inbox : await client.GetFolderAsync(cfg.Folder, ct);
                await folder.OpenAsync(FolderAccess.ReadOnly, ct); // read-only: nothing is marked as read

                var since = DateTime.UtcNow.Date.AddDays(-cfg.LookbackDays);
                var uids = await folder.SearchAsync(SearchQuery.DeliveredAfter(since), ct);
                if (uids.Count == 0)
                {
                    await client.DisconnectAsync(true, ct);
                    return new ImapRunSummary(0, 0, 0, 0, 0, null);
                }

                var summaries = await folder.FetchAsync(uids, MessageSummaryItems.UniqueId | MessageSummaryItems.Envelope | MessageSummaryItems.BodyStructure, ct);

                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var applications = scope.ServiceProvider.GetRequiredService<IEmailApplicationService>();

                string KeyOf(IMessageSummary s) =>
                    s.Envelope?.MessageId is { Length: > 0 } id ? (id.Length > 300 ? id[..300] : id) : $"imap:{folder.UidValidity}:{s.UniqueId.Id}";

                var all = summaries.OrderBy(s => s.UniqueId.Id).ToList();
                var known = await KnownKeysAsync(db, all.Select(KeyOf).ToList(), ct);
                var own = new[] { cfg.User, _config["Smtp:FromEmail"] }.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x!.ToLowerInvariant()).ToHashSet();

                string ToListOf(IMessageSummary s) => string.Join(", ", s.Envelope?.To.Mailboxes.Select(m => m.Address) ?? Enumerable.Empty<string>());

                // Only mail whose subject (or plus-addressed recipient) quotes a job circular code can be an application.
                // Everything else is ignored silently: not downloaded, not logged, not counted and not shown — re-checking it
                // on the next poll costs only the message headers already fetched above.
                bool QuotesCircularCode(IMessageSummary s) =>
                    EmailApplicationService.CircularCode.IsMatch(s.Envelope?.Subject ?? "") || EmailApplicationService.CircularCode.IsMatch(ToListOf(s));

                bool SentByUs(IMessageSummary s)
                {
                    var from = s.Envelope?.From.Mailboxes.FirstOrDefault()?.Address;
                    return from != null && own.Contains(from.ToLowerInvariant());
                }

                var fresh = all.Where(s => !known.Contains(KeyOf(s)) && QuotesCircularCode(s) && !SentByUs(s)).Take(cfg.MaxPerRun).ToList();

                foreach (var s in fresh)
                {
                    ct.ThrowIfCancellationRequested();
                    examined++;
                    var key = KeyOf(s);
                    var env = s.Envelope;
                    var from = env?.From.Mailboxes.FirstOrDefault();
                    var fromEmail = from?.Address;
                    var subject = env?.Subject;

                    async Task Record(EEmailIntakeOutcome outcome, string? detail, int? candidateId = null)
                    {
                        db.EmailIntakeLogs.Add(new EmailIntakeLog
                        {
                            MessageId = key,
                            FromEmail = fromEmail is { Length: > 255 } ? fromEmail[..255] : fromEmail,
                            Subject = subject is { Length: > 500 } ? subject[..500] : subject,
                            Outcome = outcome,
                            Detail = detail is { Length: > 1000 } ? detail[..1000] : detail,
                            CandidateId = candidateId
                        });
                        try
                        {
                            await db.SaveChangesAsync(ct);
                        }
                        catch (DbUpdateException ex)
                        {
                            _logger.LogWarning(ex, "Could not write intake log for {Key}", key);
                        }
                        db.ChangeTracker.Clear();
                    }

                    try
                    {
                        var toList = ToListOf(s);

                        var message = await folder.GetMessageAsync(s.UniqueId, ct); // network errors here are retried next poll
                        var input = await BuildInputAsync(message, key, fromEmail, from?.Name, toList, subject, ct);

                        try
                        {
                            var circularId = await applications.MatchCircularAsync(input, subjectAndRecipientOnly: true);
                            var reason = await applications.SkipReasonAsync(input, circularId);
                            if (reason != null)
                            {
                                skipped++;
                                await Record(EEmailIntakeOutcome.Skipped, reason);
                                continue;
                            }

                            var result = await applications.ProcessAsync(input);
                            db.ChangeTracker.Clear();
                            switch (result.Outcome)
                            {
                                case EEmailIntakeOutcome.Imported: imported++; break;
                                case EEmailIntakeOutcome.Duplicate: duplicates++; break;
                                default: failed++; break;
                            }
                            // Someone who already applied is not imported and is not listed on the page. It is still remembered
                            // (as a hidden "Skipped" entry) so the same email is never examined again.
                            var logged = result.Outcome == EEmailIntakeOutcome.Duplicate ? EEmailIntakeOutcome.Skipped : result.Outcome;
                            await Record(logged, result.Outcome == EEmailIntakeOutcome.Duplicate ? "already applied" : result.Message ?? "matched a job circular", result.CandidateId);
                        }
                        catch (Exception ex) when (ex is not OperationCanceledException)
                        {
                            // A processing error is recorded so one bad message can't be retried (and re-sent to AI) forever.
                            _logger.LogWarning(ex, "Processing application email failed ({Key})", key);
                            failed++;
                            db.ChangeTracker.Clear();
                            await Record(EEmailIntakeOutcome.Failed, "Error: " + ex.Message);
                        }
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        // Reading the message failed (connection hiccup): leave it unrecorded so the next poll retries it.
                        _logger.LogWarning(ex, "Reading mailbox message failed ({Key})", key);
                        failed++;
                    }
                }

                await client.DisconnectAsync(true, ct);
                _logger.LogInformation("IMAP intake: {Examined} examined, {Imported} imported, {Dup} duplicates, {Skipped} skipped, {Failed} failed", examined, imported, duplicates, skipped, failed);
                return new ImapRunSummary(examined, imported, duplicates, skipped, failed, null, all.Count);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (AuthenticationException ex)
            {
                _logger.LogWarning(ex, "IMAP login failed");
                return new ImapRunSummary(examined, imported, duplicates, skipped, failed,
                    "Mailbox login was rejected. Check the user and password (use a Zoho app password if two-step verification is on) and that IMAP access is enabled in Zoho Mail.");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "IMAP intake failed");
                return new ImapRunSummary(examined, imported, duplicates, skipped, failed, "Could not read the mailbox: " + ex.Message);
            }
        }

        /// Message ids already decided: recorded in the log, or already stored on a candidate (webhook imports, older data).
        private static async Task<HashSet<string>> KnownKeysAsync(AppDbContext db, List<string> keys, CancellationToken ct)
        {
            var known = new HashSet<string>();
            foreach (var chunk in keys.Chunk(200))
            {
                var part = chunk.ToList();
                known.UnionWith(await db.EmailIntakeLogs.AsNoTracking().Where(l => part.Contains(l.MessageId)).Select(l => l.MessageId).ToListAsync(ct));
                known.UnionWith(await db.Candidates.AsNoTracking().Where(c => c.SourceMessageId != null && part.Contains(c.SourceMessageId)).Select(c => c.SourceMessageId!).ToListAsync(ct));
            }
            return known;
        }

        private static async Task<EmailApplicationInput> BuildInputAsync(MimeMessage message, string key, string? fromEmail, string? fromName, string to, string? subject, CancellationToken ct)
        {
            var text = message.TextBody;
            if (string.IsNullOrWhiteSpace(text) && !string.IsNullOrWhiteSpace(message.HtmlBody))
            {
                text = Regex.Replace(message.HtmlBody, @"<(script|style)[^>]*>.*?</\1>", " ", RegexOptions.Singleline | RegexOptions.IgnoreCase);
                text = Regex.Replace(text, @"<[^>]+>", " ");
                text = System.Net.WebUtility.HtmlDecode(Regex.Replace(text, @"\s+", " ")).Trim();
            }

            var input = new EmailApplicationInput
            {
                MessageId = key,
                FromEmail = fromEmail,
                FromName = fromName,
                To = to,
                Subject = subject,
                Text = text
            };

            foreach (var part in message.Attachments.OfType<MimePart>())
            {
                var name = part.FileName;
                if (string.IsNullOrWhiteSpace(name)) continue;
                if (!EmailApplicationService.CvExtensions.Contains(Path.GetExtension(name).ToLowerInvariant())) continue;

                using var ms = new MemoryStream();
                await part.Content.DecodeToAsync(ms, ct);
                if (ms.Length is > 0 and <= MaxBytes) input.Attachments.Add((name, ms.ToArray()));
            }

            return input;
        }
    }
}
