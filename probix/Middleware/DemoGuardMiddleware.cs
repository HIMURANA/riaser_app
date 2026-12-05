using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using ProBix.Data;
using ProBix.Entity.Demo;
using ProBix.Service;
using System.Text;
using System.Text.Json;

namespace ProBix.Middleware
{
    /// Enforces the read-only HR demo for any request carrying a `demo=1` JWT claim:
    ///   - revoked / expired demo access is rejected (checked against the DB, cached briefly),
    ///   - every non-GET request is rejected (hard server-side guarantee: demo can never write),
    ///   - only the GET endpoints the HR screens use are reachable (default deny),
    ///   - JSON responses are masked (names, phones, emails, photos, company info...).
    public class DemoGuardMiddleware
    {
        public const string AccessCachePrefix = "demo-access-";

        // GET endpoints reachable by a demo session (prefix match, case-insensitive).
        private static readonly string[] AllowedGetPrefixes =
        {
            "/api/masterdata/init",
            "/api/masterdata/dashboard",
            "/api/notice/active",
            "/api/timeclock",            // settings, hr-overview, user/{id}, root
            "/api/leave",                // /Leave, /Leave/All, /Leave/PendingReview, /LeaveType, /LeaveBalance
            "/api/holiday",
            "/api/whatsappreport/settings",
            "/api/manualpunchrequest/all-pending",
            "/api/manualpunchrequest/my-pending",
            "/api/attendancereport",
            "/api/notification",
            "/api/resignation/all",
            "/api/auth/menus",
            "/api/auth/roles",
            "/api/user/list",            // employee directory (masked) - names/roles used across the HR screens
            "/api/user/me",
            "/api/demo/live",

            // ── Recruitment (job circulars → candidates → pipeline → offer letters → email applications) ──
            "/api/jobcircular",
            "/api/hiringstep",
            "/api/candidate",
            "/api/pipeline",             // board, candidate steps, schedule (dashboard "Upcoming interviews"), contact log
            "/api/letter",
            "/api/emailintake",          // status + recent applications (POST run/DELETE history are blocked as non-GET)
            "/api/recruitmentwhatsapp",  // WhatsApp template catalogue

            // ── Employee overview, add-employee form and the employee profile tabs ──
            "/api/role",                 // role list used by the add-employee form
            "/api/user/admin/",          // another employee's profile
            "/api/personalinfo",
            "/api/education",
            "/api/jobexperience"
        };

        // Real files (CVs, letter PDFs, employee CV PDFs) can't be masked the way JSON can, so they are never served to a
        // demo session even though their parent path is allowed above.
        private static readonly System.Text.RegularExpressions.Regex BlockedGetPaths = new(
            @"^/api/(candidate/\d+/cv|letter/\d+/pdf|personalinfo/\d+/cv-pdf)/?$",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Compiled);

        // CRM demo (Demo:Product = "crm"): the GET endpoints behind the real-estate / lead / marketing screens. Default deny:
        // anything else (employees, attendance, leave, payroll, recruitment, website management, role permission...) is refused.
        private static readonly string[] CrmAllowedGetPrefixes =
        {
            "/api/masterdata", "/api/area", "/api/branch", "/api/city", "/api/department", "/api/developercompany", "/api/leadsource",
            "/api/measurementunit", "/api/zone", "/api/role",
            "/api/lead",                 // lead, lead-report, lead-sla, leadsource
            "/api/ad-queries", "/api/ad-campaign", "/api/marketing-report", "/api/media-request", "/api/media-work",
            "/api/product",              // product, product-report
            "/api/property-submissions", "/api/property-inquiries",
            "/api/sale",                 // sale, sales-report, salescounttier
            "/api/commissionrule", "/api/landprofitbonustier", "/api/monthlytarget",
            "/api/report", "/api/notice/active", "/api/notification",
            "/api/auth/menus", "/api/auth/roles", "/api/user/list", "/api/user/me"
        };

        // Real documents and photos can't be masked like JSON, so they are never served to a CRM demo session.
        private static readonly System.Text.RegularExpressions.Regex CrmBlockedGetPaths = new(
            @"^/api/(attachment|role-permissions|property-submissions/d+/(photo|photos|download)|leadsource/.*export)",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Compiled);

        private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

        private readonly RequestDelegate _next;
        private readonly IMemoryCache _cache;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly DemoMaskingService _masker;
        private readonly bool _crm;

        public DemoGuardMiddleware(RequestDelegate next, IMemoryCache cache, IServiceScopeFactory scopeFactory, DemoMaskingService masker, IConfiguration config)
        {
            _next = next;
            _cache = cache;
            _scopeFactory = scopeFactory;
            _masker = masker;
            _crm = ProBix.Controllers.DemoController.IsCrm(config);
        }

        public static bool IsDemo(System.Security.Claims.ClaimsPrincipal? user) =>
            user?.Identity?.IsAuthenticated == true && user.FindFirst("demo")?.Value == "1";

        public async Task InvokeAsync(HttpContext ctx)
        {
            if (!IsDemo(ctx.User))
            {
                await _next(ctx);
                return;
            }

            var method = ctx.Request.Method;
            var path = ctx.Request.Path.Value ?? string.Empty;

            // Public token-issuing endpoints stay reachable even if the browser still sends an old (possibly expired or
            // revoked) demo token, e.g. a returning visitor starting a new session. They are anonymous, hand out only demo
            // tokens and write nothing a visitor controls, so they bypass the demo guard entirely.
            if (path.StartsWith("/api/demo/redeem", StringComparison.OrdinalIgnoreCase) || path.StartsWith("/api/demo/guest", StringComparison.OrdinalIgnoreCase) || path.StartsWith("/api/demo/request", StringComparison.OrdinalIgnoreCase))
            {
                await _next(ctx);
                return;
            }

            if (!int.TryParse(ctx.User.FindFirst("demo_req")?.Value, out var demoReqId) || !await IsAccessValidAsync(demoReqId))
            {
                await Reject(ctx, StatusCodes.Status401Unauthorized, "Your demo access has expired or was revoked.");
                return;
            }

            if (!HttpMethods.IsGet(method) && !HttpMethods.IsHead(method) && !HttpMethods.IsOptions(method))
            {
                await Reject(ctx, StatusCodes.Status403Forbidden, "Demo mode is read-only. This action is disabled.");
                return;
            }

            // The SignalR hub broadcasts raw, unmasked entities (IPs, GPS, user data) - demo sessions poll /api/demo/live instead.
            if (path.StartsWith("/api/timeclockhub", StringComparison.OrdinalIgnoreCase) ||
                (_crm ? CrmBlockedGetPaths : BlockedGetPaths).IsMatch(path) ||
                !(_crm ? CrmAllowedGetPrefixes : AllowedGetPrefixes).Any(p => path.StartsWith(p, StringComparison.OrdinalIgnoreCase)))
            {
                await Reject(ctx, StatusCodes.Status403Forbidden, (_crm ? CrmBlockedGetPaths : BlockedGetPaths).IsMatch(path)
                    ? "Downloading files is disabled in the demo."
                    : "This area is not available in the demo.");
                return;
            }

            var original = ctx.Response.Body;
            await using var buffer = new MemoryStream();
            ctx.Response.Body = buffer;
            try
            {
                await _next(ctx);
            }
            finally
            {
                ctx.Response.Body = original;
            }

            buffer.Position = 0;
            var isJson = ctx.Response.ContentType?.Contains("json", StringComparison.OrdinalIgnoreCase) == true;
            if (isJson && ctx.Response.StatusCode is >= 200 and < 300 && buffer.Length > 0)
            {
                var json = Encoding.UTF8.GetString(buffer.ToArray());
                var masked = await _masker.MaskJsonAsync(json, path);
                var bytes = Encoding.UTF8.GetBytes(masked);
                ctx.Response.ContentLength = bytes.Length;
                await original.WriteAsync(bytes);
            }
            else
            {
                if (buffer.Length > 0) ctx.Response.ContentLength = buffer.Length;
                await buffer.CopyToAsync(original);
            }
        }

        private async Task<bool> IsAccessValidAsync(int demoReqId)
        {
            var key = AccessCachePrefix + demoReqId;
            if (_cache.TryGetValue(key, out bool ok)) return ok;

            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            ok = await db.DemoRequests.AsNoTracking()
                .AnyAsync(d => d.Id == demoReqId && d.Status == EDemoRequestStatus.Approved && d.ExpiresAt > now);

            _cache.Set(key, ok, TimeSpan.FromSeconds(30));
            return ok;
        }

        private static async Task Reject(HttpContext ctx, int status, string message)
        {
            ctx.Response.StatusCode = status;
            ctx.Response.ContentType = "application/json";
            await ctx.Response.WriteAsync(JsonSerializer.Serialize(new { success = false, demo = true, message }, JsonOpts));
        }
    }
}
