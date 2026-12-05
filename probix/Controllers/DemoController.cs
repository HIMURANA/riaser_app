using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using ProBix.Data;
using ProBix.Entity.Demo;
using ProBix.Entity.Leave;
using ProBix.Middleware;
using ProBix.Repository;
using ProBix.Service;
using ProBix.Service.Access;
using ProBix.Entity.TimeClock;
using System.ComponentModel.DataAnnotations;
using System.Net.Mail;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace ProBix.Controllers
{
    /// Public demo-request flow (request -> admin approval -> 3-day access token -> read-only session)
    /// plus the admin endpoints used by the "Demo Requests" screen inside ProBix.
    [Route("api/[controller]")]
    [ApiController]
    public class DemoController : ControllerBase
    {
        public const string DemoUserEmail = "demo.hr@demo.probix.local";
        public const string CrmDemoUserEmail = "demo.crm@demo.probix.local";

        /// Which product this API instance demonstrates: "hr" (default) or "crm" (real-estate CRM). Set with Demo:Product.
        public static bool IsCrm(IConfiguration c) => string.Equals(c["Demo:Product"], "crm", StringComparison.OrdinalIgnoreCase);
        public static string DemoEmail(IConfiguration c) => IsCrm(c) ? CrmDemoUserEmail : DemoUserEmail;
        private string ProductName => _config["Demo:ProductName"] ?? (IsCrm(_config) ? "Leonis CRM" : "Leonis HR");
        public const string GuestEmail = "guest@demo.probix.local";
        private const string PermissionKey = "demo_requests";
        private static readonly TimeSpan MaxSessionLength = TimeSpan.FromHours(12);
        private static readonly Regex PhoneRegex = new(@"^\+?[0-9][0-9\-\s]{6,18}$", RegexOptions.Compiled);

        private readonly AppDbContext _db;
        private readonly IConfiguration _config;
        private readonly KeyManagementService _keys;
        private readonly IUserRepository _userRepository;
        private readonly IMemoryCache _cache;
        private readonly IWhatsAppService _whatsApp;
        private readonly ILogger<DemoController> _logger;

        public DemoController(AppDbContext db, IConfiguration config, KeyManagementService keys, IUserRepository userRepository,
            IMemoryCache cache, IWhatsAppService whatsApp, ILogger<DemoController> logger)
        {
            _db = db;
            _config = config;
            _keys = keys;
            _userRepository = userRepository;
            _cache = cache;
            _whatsApp = whatsApp;
            _logger = logger;
        }

        public class DemoRequestDto
        {
            [Required, MaxLength(100)] public string? Name { get; set; }
            [Required, MaxLength(30)] public string? Phone { get; set; }
            [Required, MaxLength(150)] public string? Email { get; set; }
            [MaxLength(150)] public string? Company { get; set; }
        }

        public class RedeemDto { [Required, MaxLength(200)] public string? Token { get; set; } }
        public class ApproveDto { public int? Days { get; set; } public string? Note { get; set; } }

        // ───────────────────────── public ─────────────────────────

        [HttpPost("request")]
        [AllowAnonymous]
        [EnableRateLimiting("public-submit")]
        public async Task<IActionResult> RequestDemo([FromBody] DemoRequestDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(new { success = false, message = "Please fill in your name, phone and email." });

            var name = dto.Name!.Trim();
            var phone = dto.Phone!.Trim();
            var email = dto.Email!.Trim().ToLowerInvariant();

            if (email == GuestEmail)
                return BadRequest(new { success = false, message = "Please enter a valid name, phone number and email." });

            if (name.Length < 2 || !PhoneRegex.IsMatch(phone) || !IsValidEmail(email))
                return BadRequest(new { success = false, message = "Please enter a valid name, phone number and email." });

            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            var autoApprove = _config.GetValue("Demo:AutoApprove", true);
            var days = Math.Clamp(_config.GetValue("Demo:AccessDays", 3), 1, 30);

            // Same email/phone already has a request: one demo window per prospect.
            var existing = await _db.DemoRequests.Where(d => d.Email == email || d.Phone == phone).OrderByDescending(d => d.CreatedAt).FirstOrDefaultAsync();
            if (existing != null)
            {
                if (existing.Status == EDemoRequestStatus.Pending)
                    return Ok(new { success = true, message = "Your request is already received and awaiting approval. We will contact you shortly." });

                if (existing.Status == EDemoRequestStatus.Approved && existing.ExpiresAt > now)
                {
                    // Still inside the original window: hand back the SAME link (tokens are stateless, so every link
                    // ever issued for this window keeps working) WITHOUT extending the window.
                    var again = MakeToken(existing);
                    return Ok(new { success = true, autoApproved = true, data = new { token = again, expiresAt = existing.ExpiresAt }, message = "Welcome back! Your demo is still active." });
                }

                return Ok(new { success = false, message = "Your demo period has ended. Please contact our team to continue." });
            }

            // Basic abuse protection.
            var dayAgo = now - 24L * 3600 * 1000;
            var hourAgo = now - 3600L * 1000;
            if (await _db.DemoRequests.CountAsync(d => (d.Email == email || d.Phone == phone) && d.CreatedAt > dayAgo) >= 5 ||
                await _db.DemoRequests.CountAsync(d => d.CreatedAt > hourAgo) >= 60)
                return StatusCode(429, new { success = false, message = "Too many requests. Please try again later." });

            var req = new DemoRequest
            {
                Name = name,
                Phone = phone,
                Email = email,
                Company = string.IsNullOrWhiteSpace(dto.Company) ? null : dto.Company.Trim(),
                Status = EDemoRequestStatus.Pending
            };
            _db.DemoRequests.Add(req);

            string? rawToken = null;
            long? expiresAt = null;
            if (autoApprove)
            {
                expiresAt = DateTimeOffset.UtcNow.AddDays(days).ToUnixTimeMilliseconds();
                rawToken = IssueToken(req, expiresAt.Value, now);
            }
            await _db.SaveChangesAsync();

            // Best-effort heads-up to the sales/HR admin (never fails the request).
            var notify = _config["Demo:NotifyPhone"];
            var demoWhatsApp = WhatsAppFeatures.IsEnabled(_config, WhatsAppFeatures.Demo);
            if (demoWhatsApp && !string.IsNullOrWhiteSpace(notify))
            {
                var tail = autoApprove ? "Access was granted automatically." : "Approve it in ProBix > Demo Requests.";
                try { await _whatsApp.SendTextAsync(NormalizePhone(notify), $"New {ProductName} demo request: {name} ({phone}, {email}). {tail}"); }
                catch (Exception ex) { _logger.LogWarning(ex, "Demo request notification failed"); }
            }

            if (rawToken == null)
                return Ok(new { success = true, message = "Thanks! Your request is received. We will approve it and send your demo access link soon." });

            // Backup copy of the link on WhatsApp so the visitor can come back within the window (best effort).
            var link = $"{(_config["Demo:LandingBaseUrl"] ?? string.Empty).TrimEnd('/')}/demo?token={rawToken}";
            if (demoWhatsApp)
            {
                try { await _whatsApp.SendTextAsync(NormalizePhone(phone), $"Hello {name}, your {ProductName} live demo is ready (valid {days} days, read-only):\n{link}"); }
                catch (Exception ex) { _logger.LogWarning(ex, "Demo link WhatsApp send failed"); }
            }

            return Ok(new { success = true, autoApproved = true, data = new { token = rawToken, expiresAt }, message = "Your demo is ready." });
        }

        /// Approves (or re-approves) a request. A new ApprovedAt changes the signature, so re-approving issues a NEW link
        /// and silently retires every older one; the token itself is never stored.
        private string IssueToken(DemoRequest req, long expiresAt, long now)
        {
            req.TokenHash = null;
            req.Status = EDemoRequestStatus.Approved;
            req.ApprovedAt = now;
            req.ExpiresAt = expiresAt;
            _cache.Remove(DemoGuardMiddleware.AccessCachePrefix + req.Id);
            return MakeToken(req);
        }

        private byte[] Sign(DemoRequest req)
        {
            var secret = _config["Demo:TokenSecret"] ?? _config["SignedLinks:Secret"] ?? throw new InvalidOperationException("Demo token secret is not configured.");
            using var h = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
            return h.ComputeHash(Encoding.UTF8.GetBytes($"demo|{req.Id}|{req.ApprovedAt}|{req.ExpiresAt}"));
        }

        /// Stateless access token: "<requestId>.<HMAC>". Valid while the request is Approved and not expired.
        private string MakeToken(DemoRequest req) => $"{req.Id}.{Base64Url(Sign(req))}";

        private bool TokenMatches(DemoRequest req, string sig)
        {
            try
            {
                var given = Convert.FromBase64String(sig.Replace('-', '+').Replace('_', '/').PadRight(sig.Length + (4 - sig.Length % 4) % 4, '='));
                return CryptographicOperations.FixedTimeEquals(given, Sign(req));
            }
            catch (FormatException) { return false; }
        }

        [HttpPost("redeem")]
        [AllowAnonymous]
        [EnableRateLimiting("public-submit")]
        public async Task<IActionResult> Redeem([FromBody] RedeemDto dto)
        {
            const string invalid = "This demo link is invalid or has expired. Please request a new demo.";
            if (!ModelState.IsValid || string.IsNullOrWhiteSpace(dto.Token)) return Unauthorized(new { success = false, message = invalid });

            var parts = dto.Token.Trim().Split('.', 2);
            if (parts.Length != 2 || !int.TryParse(parts[0], out var reqId)) return Unauthorized(new { success = false, message = invalid });

            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var req = await _db.DemoRequests.FirstOrDefaultAsync(d => d.Id == reqId);

            if (req == null || !TokenMatches(req, parts[1]) || req.Status != EDemoRequestStatus.Approved || req.ExpiresAt == null || req.ExpiresAt <= now)
                return Unauthorized(new { success = false, message = invalid });

            var demoUser = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email == DemoEmail(_config) && u.IsActive == true);
            if (demoUser == null)
                return StatusCode(503, new { success = false, message = "The demo environment is not configured yet." });

            var userRole = await _db.UserRoles.AsNoTracking().Where(r => r.UserId == demoUser.Id).OrderBy(r => r.Id).FirstOrDefaultAsync();
            if (userRole == null)
                return StatusCode(503, new { success = false, message = "The demo environment is not configured yet." });

            var isGuest = req.Email == GuestEmail;
            var remaining = TimeSpan.FromMilliseconds(req.ExpiresAt.Value - now);
            var cap = isGuest ? TimeSpan.FromMinutes(Math.Clamp(_config.GetValue("Demo:GuestMinutes", 30), 5, 240)) : MaxSessionLength;
            var lifetime = remaining < cap ? remaining : cap;

            var token = _keys.GenerateDemoJwtToken(demoUser.Id.ToString(), _config["JwtSettings:Audience"]!, _config["JwtSettings:Issuer"]!,
                userRole.Id.ToString(), req.Id, lifetime);

            var menus = await _userRepository.GetMenuByRoleAsync(userRole.RoleId);
            var userRoles = await _userRepository.GetUserRolesByUserIdAsync(demoUser.Id);

            req.LastAccessAt = now;
            req.AccessCount += 1;
            await _db.SaveChangesAsync();

            return Ok(new
            {
                success = true,
                data = new
                {
                    token,
                    menus,
                    userRoles,
                    userId = demoUser.Id,
                    roleId = userRole.RoleId,
                    sessionExpiresAt = now + (long)lifetime.TotalMilliseconds,
                    accessExpiresAt = req.ExpiresAt,
                    guest = isGuest,
                    visitor = new { name = req.Name }
                }
            });
        }

        /// Quick view without any form: a short (Demo:GuestMinutes, default 30) read-only session on the same masked demo.
        [HttpPost("guest")]
        [AllowAnonymous]
        [EnableRateLimiting("public-submit")]
        public async Task<IActionResult> Guest()
        {
            if (!_config.GetValue("Demo:GuestEnabled", true))
                return StatusCode(403, new { success = false, message = "Quick view is not available. Please request demo access." });

            // Crude global throttle (the endpoint is public by design): 120 starts per minute.
            var bucket = "demo-guest-" + DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 60;
            var count = _cache.GetOrCreate(bucket, e => { e.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2); return new int[1]; })!;
            if (Interlocked.Increment(ref count[0]) > 120)
                return StatusCode(429, new { success = false, message = "Too many requests. Please try again in a minute." });

            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var guest = await _db.DemoRequests.FirstOrDefaultAsync(d => d.Email == GuestEmail);
            if (guest == null)
            {
                guest = new DemoRequest { Name = "Guest viewer", Phone = "-", Email = GuestEmail, Company = "Quick view (no sign-up)" };
                IssueToken(guest, now + 365L * 24 * 3600 * 1000, now);
                _db.DemoRequests.Add(guest);
                await _db.SaveChangesAsync();
            }
            else if (guest.Status != EDemoRequestStatus.Approved || guest.ExpiresAt == null || guest.ExpiresAt < now + 30L * 24 * 3600 * 1000)
            {
                // Keep the shared guest window open by rolling it forward (always re-issued here, so the signature change is fine).
                IssueToken(guest, now + 365L * 24 * 3600 * 1000, guest.ApprovedAt ?? now);
                await _db.SaveChangesAsync();
            }

            return Ok(new { success = true, guest = true, data = new { token = MakeToken(guest), minutes = _config.GetValue("Demo:GuestMinutes", 30) } });
        }

        /// Anonymous, aggregate-only snapshot of today's attendance for the landing-page hero. No personal data:
        /// counts plus the latest punches shown under stable pseudonyms. Cached for 60 s.
        [HttpGet("preview")]
        [AllowAnonymous]
        public async Task<IActionResult> Preview()
        {
            var data = await _cache.GetOrCreateAsync("demo-preview", async e =>
            {
                e.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(60);
                return await BuildPreviewAsync();
            });
            return Ok(new { success = true, data });
        }

        private async Task<object> BuildPreviewAsync()
        {
            var tz = TimeZoneInfo.Local;
            var nowLocal = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, tz);
            var dayStartLocal = new DateTimeOffset(nowLocal.Date, nowLocal.Offset);
            var startMs = dayStartLocal.ToUnixTimeMilliseconds();
            var endMs = dayStartLocal.AddDays(1).ToUnixTimeMilliseconds();

            var settings = await _db.TimeClockSettings.AsNoTracking().FirstOrDefaultAsync();
            var officeStartMin = (int)(settings?.OfficeStartTime ?? 0);
            var lateAfterMin = officeStartMin + (settings?.LateGraceTime ?? 0);
            var offDays = settings?.OffDay ?? new[] { 5, 6 };

            // Holiday.Date uses the "UTC midnight == that calendar date" convention.
            var holidays = await _db.Holidays.AsNoTracking().Select(h => new { h.Date, h.IsRecurringYearly }).ToListAsync();
            var today = nowLocal.Date;
            var isHoliday = holidays.Any(h =>
            {
                var d = DateTimeOffset.FromUnixTimeMilliseconds(h.Date).UtcDateTime.Date;
                return h.IsRecurringYearly ? d.Month == today.Month && d.Day == today.Day : d == today;
            });
            var isOffDay = offDays.Contains((int)nowLocal.DayOfWeek) || isHoliday;

            var staff = (await _db.Users.AsNoTracking()
                .Where(u => u.IsActive != false && u.IsSuper != true && u.Email != DemoUserEmail && u.Email != CrmDemoUserEmail && u.Email != GuestEmail)
                .Select(u => u.Id).ToListAsync()).ToHashSet();

            var punches = await _db.TimeClock.AsNoTracking()
                .Where(t => t.ClockStartTime >= startMs && t.ClockStartTime < endMs)
                .Select(t => new { t.UserId, Start = t.ClockStartTime!.Value })
                .ToListAsync();
            var firstPunch = punches.Where(p => staff.Contains(p.UserId)).GroupBy(p => p.UserId).ToDictionary(g => g.Key, g => g.Min(x => x.Start));

            int MinuteOfDay(long ms) { var l = TimeZoneInfo.ConvertTime(DateTimeOffset.FromUnixTimeMilliseconds(ms), tz); return l.Hour * 60 + l.Minute; }

            var late = firstPunch.Values.Count(ms => MinuteOfDay(ms) > lateAfterMin);
            var present = firstPunch.Count;

            var onLeaveUsers = await _db.leaves.AsNoTracking()
                .Where(l => l.Status == ELeaveStatusType.Approved && l.StartDate <= endMs && l.EndDate >= startMs)
                .Select(l => l.UserId).Distinct().ToListAsync();
            var onLeave = onLeaveUsers.Count(u => staff.Contains(u) && !firstPunch.ContainsKey(u));

            var nowMin = nowLocal.Hour * 60 + nowLocal.Minute;
            var absent = isOffDay || nowMin <= lateAfterMin ? 0 : Math.Max(0, staff.Count - present - onLeave);

            var recent = firstPunch.OrderByDescending(kv => kv.Value).Take(5).Select(kv =>
            {
                var local = TimeZoneInfo.ConvertTime(DateTimeOffset.FromUnixTimeMilliseconds(kv.Value), tz);
                return new { name = DemoMaskingService.FakeName(kv.Key), time = local.ToString("hh:mm tt"), late = MinuteOfDay(kv.Value) > lateAfterMin };
            }).ToList();

            return new
            {
                total = staff.Count,
                present,
                onTime = present - late,
                late,
                onLeave,
                absent,
                dayOff = isOffDay,
                recent,
                updatedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            };
        }

        // Poll target for demo sessions (they cannot use the SignalR hub). Same payload as the hub's OnConnected push.
        [HttpGet("live")]
        [Authorize]
        [SelfService("demo sessions only (DemoGuardMiddleware.IsDemo)")]
        public async Task<IActionResult> Live()
        {
            if (!DemoGuardMiddleware.IsDemo(User)) return Forbid();

            var todayStart = new DateTimeOffset(DateTime.UtcNow.Date).ToUnixTimeMilliseconds();
            var todayEnd = new DateTimeOffset(DateTime.UtcNow.Date.AddDays(1)).ToUnixTimeMilliseconds();

            var timeSheet = await _db.TimeClock.AsNoTracking()
                .Include(tc => tc.TimeClockEvents)
                .Where(tc =>
                    (tc.ClockStartTime.HasValue && tc.ClockStartTime >= todayStart && tc.ClockStartTime < todayEnd) ||
                    (tc.PreClockTime.HasValue && tc.PreClockTime >= todayStart && tc.PreClockTime < todayEnd))
                .ToListAsync();

            var requests = await _db.ManualPunchRequests.AsNoTracking()
                .Where(r => r.Status == EPunchRequestStatus.Pending && r.RequestTime >= todayStart && r.RequestTime < todayEnd)
                .ToListAsync();

            return Ok(new { success = true, data = new { timeSheet, requests } });
        }

        // ───────────────────────── admin (ProBix > Demo Requests) ─────────────────────────

        [HttpGet("requests")]
        [Authorize]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> List()
        {
            if (!await HasPermissionAsync(write: false)) return StatusCode(403, new { success = false, message = "Not allowed." });

            var rows = await _db.DemoRequests.AsNoTracking().Where(d => d.Email != GuestEmail).OrderByDescending(d => d.CreatedAt).Take(500)
                .Select(d => new
                {
                    d.Id, d.Name, d.Phone, d.Email, d.Company, status = d.Status.ToString(), d.CreatedAt, d.ApprovedAt, d.ExpiresAt,
                    d.LastAccessAt, d.AccessCount, d.AdminNote
                }).ToListAsync();

            return Ok(new { success = true, data = rows });
        }

        [HttpPost("requests/{id:int}/approve")]
        [Authorize]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Approve(int id, [FromBody] ApproveDto? dto)
        {
            if (!await HasPermissionAsync(write: true)) return StatusCode(403, new { success = false, message = "Not allowed." });

            var req = await _db.DemoRequests.FirstOrDefaultAsync(d => d.Id == id);
            if (req == null) return NotFound(new { success = false, message = "Request not found." });

            var days = Math.Clamp(dto?.Days ?? _config.GetValue("Demo:AccessDays", 3), 1, 30);
            var raw = Base64Url(RandomNumberGenerator.GetBytes(32));
            var now = DateTimeOffset.UtcNow;

            req.TokenHash = HashToken(raw);
            req.Status = EDemoRequestStatus.Approved;
            req.ApprovedBy = CurrentUserId();
            req.ApprovedAt = now.ToUnixTimeMilliseconds();
            req.ExpiresAt = now.AddDays(days).ToUnixTimeMilliseconds();
            req.AdminNote = dto?.Note;
            await _db.SaveChangesAsync();
            _cache.Remove(DemoGuardMiddleware.AccessCachePrefix + req.Id);

            var baseUrl = (_config["Demo:LandingBaseUrl"] ?? string.Empty).TrimEnd('/');
            var link = $"{baseUrl}/demo?token={raw}";

            var sent = false;
            if (WhatsAppFeatures.IsEnabled(_config, WhatsAppFeatures.Demo))
            {
                try
                {
                    sent = await _whatsApp.SendTextAsync(NormalizePhone(req.Phone),
                        $"Hello {req.Name}, your {ProductName} live demo is ready (valid {days} days, read-only):\n{link}");
                }
                catch (Exception ex) { _logger.LogWarning(ex, "Demo link WhatsApp send failed"); }
            }

            // The raw token is returned only here - it cannot be recovered later (re-approve to issue a new one).
            return Ok(new { success = true, data = new { link, expiresAt = req.ExpiresAt, whatsAppSent = sent } });
        }

        [HttpPost("requests/{id:int}/reject")]
        [Authorize]
        [RequirePermission("demo_requests", EPermissionType.Write)]
        public Task<IActionResult> Reject(int id) => SetStatus(id, EDemoRequestStatus.Rejected);

        [HttpPost("requests/{id:int}/revoke")]
        [Authorize]
        [PermissionCheckedInCode("checked in the action")]
        public Task<IActionResult> Revoke(int id) => SetStatus(id, EDemoRequestStatus.Revoked);

        private async Task<IActionResult> SetStatus(int id, EDemoRequestStatus status)
        {
            if (!await HasPermissionAsync(write: true)) return StatusCode(403, new { success = false, message = "Not allowed." });

            var req = await _db.DemoRequests.FirstOrDefaultAsync(d => d.Id == id);
            if (req == null) return NotFound(new { success = false, message = "Request not found." });

            req.Status = status;
            req.TokenHash = null;
            req.ExpiresAt = null;
            await _db.SaveChangesAsync();
            _cache.Remove(DemoGuardMiddleware.AccessCachePrefix + req.Id);
            return Ok(new { success = true });
        }

        // ───────────────────────── helpers ─────────────────────────

        private int CurrentUserId() => int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : 0;

        /// Admin access = a real (non-demo) session whose role has the `demo_requests` menu permission.
        private async Task<bool> HasPermissionAsync(bool write)
        {
            if (DemoGuardMiddleware.IsDemo(User)) return false;
            if (!int.TryParse(User.FindFirst("user_role_id")?.Value, out var userRoleId)) return false;

            var roleId = await _db.UserRoles.AsNoTracking().Where(r => r.Id == userRoleId).Select(r => (int?)r.RoleId).FirstOrDefaultAsync();
            if (roleId == null) return false;

            return await _db.MenuPermissions.AsNoTracking().AnyAsync(p =>
                p.RoleId == roleId && p.Menu!.ContentKey == PermissionKey && p.IsRead && (!write || p.IsWrite));
        }

        private static string HashToken(string raw) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw))).ToLowerInvariant();

        private static string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        private static bool IsValidEmail(string email)
        {
            try { return new MailAddress(email).Address == email; } catch { return false; }
        }

        /// Bangladesh-style numbers -> international digits (01XXXXXXXXX -> 8801XXXXXXXXX).
        private static string NormalizePhone(string phone)
        {
            var digits = new string(phone.Where(char.IsDigit).ToArray());
            if (digits.StartsWith("01")) digits = "88" + digits;
            return digits;
        }
    }
}
