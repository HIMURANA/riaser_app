using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using ProBix.Data;
using ProBix.Entity.Product;
using ProBix.Model.Submission;
using ProBix.Service.Submission;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ProBix.Controllers.Submission
{
    /// Anonymous endpoints used by the public Add Property flow. Rules:
    ///  - only name + a valid phone are required; everything else is optional and sanitised
    ///  - nothing here can read CRM data; responses are public-safe (a random code, never an internal id)
    ///  - every write endpoint is rate limited per client IP (policies in Program.cs)
    [Route("api/public/property-submissions")]
    [ApiController]
    [AllowAnonymous]
    public class PublicPropertySubmissionController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly ISubmissionService _service;
        private readonly IPropertyTextParser _parser;
        private readonly IMemoryCache _cache;
        private readonly IConfiguration _config;
        private readonly ILogger<PublicPropertySubmissionController> _logger;

        public PublicPropertySubmissionController(AppDbContext db, ISubmissionService service, IPropertyTextParser parser, IMemoryCache cache, IConfiguration config, ILogger<PublicPropertySubmissionController> logger)
        {
            _db = db; _service = service; _parser = parser; _cache = cache; _config = config; _logger = logger;
        }

        private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();

        /// Everything the form needs to render, in one cacheable call (no hardcoded lists on the website).
        [HttpGet("options")]
        [EnableRateLimiting("public-read")]
        public async Task<IActionResult> Options()
        {
            var data = await _cache.GetOrCreateAsync("public-submission-options", async e =>
            {
                e.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10);
                var types = await _db.PropertyType.AsNoTracking().OrderBy(t => t.PropertyCategory).ThenBy(t => t.Name)
                    .Select(t => new { id = t.Id, name = t.Name, category = t.PropertyCategory.ToString().ToLower(), is_land = t.IsLand }).ToListAsync();
                var cities = await _db.Cities.AsNoTracking().OrderBy(c => c.Name)
                    .Select(c => new { id = c.Id, name = c.Name, name_bn = c.NameBn }).ToListAsync();
                var areas = await _db.Areas.AsNoTracking().OrderBy(a => a.SerialNo).ThenBy(a => a.Name)
                    .Select(a => new { id = a.Id, city_id = a.CityId, name = a.Name, name_bn = a.NameBn }).ToListAsync();
                var units = await _db.MeasurementUnits.AsNoTracking().OrderBy(u => u.Name)
                    .Select(u => new { id = u.Id, name = u.Name, short_name = u.ShortName, name_bn = u.NameBn, short_name_bn = u.ShortNameBn, for_land = u.ForLand, is_default = u.IsDefault }).ToListAsync();
                return new
                {
                    property_types = types,
                    cities,
                    areas,
                    measurement_units = units,
                    amenities = AmenityCatalog.All.Select(a => new { key = a.Key, group = a.Group, label_en = a.LabelEn, label_bn = a.LabelBn }),
                    facings = new[] { "North", "South", "East", "West", "North-East", "North-West", "South-East", "South-West" },
                    limits = new { max_images = SubmissionImageStorage.MaxFiles, max_image_mb = SubmissionImageStorage.MaxBytes / 1024 / 1024, ai_max_chars = PropertyTextParser.MaxChars },
                    ai_enabled = _parser.IsConfigured
                };
            });
            return Ok(new { success = true, data });
        }

        [HttpPost]
        [Consumes("application/json")]
        [EnableRateLimiting("public-submit")]
        [RequestSizeLimit(64 * 1024)]
        public async Task<IActionResult> SubmitJson([FromBody] PublicSubmissionRequest request)
            => await Handle(request, new List<(byte[], string)>());

        [HttpPost]
        [Consumes("multipart/form-data")]
        [EnableRateLimiting("public-submit")]
        [RequestSizeLimit(SubmissionImageStorage.MaxFiles * SubmissionImageStorage.MaxBytes + 256 * 1024)]
        public async Task<IActionResult> SubmitForm([FromForm] PublicSubmissionForm form)
        {
            PublicSubmissionRequest? request;
            try { request = JsonSerializer.Deserialize<PublicSubmissionRequest>(form.Payload ?? "{}"); }
            catch (JsonException) { return BadRequest(new { success = false, message = "We couldn't read your form. Please try again." }); }
            if (request == null) return BadRequest(new { success = false, message = "We couldn't read your form. Please try again." });

            var images = new List<(byte[], string)>();
            foreach (var f in (form.Images ?? new()).Take(SubmissionImageStorage.MaxFiles + 1))
            {
                if (f.Length == 0) continue;
                if (f.Length > SubmissionImageStorage.MaxBytes) return Ok(new { success = false, message = "Each photo must be 5 MB or smaller." });
                using var ms = new MemoryStream();
                await f.CopyToAsync(ms);
                images.Add((ms.ToArray(), f.FileName));
            }
            return await Handle(request, images);
        }

        private async Task<IActionResult> Handle(PublicSubmissionRequest request, List<(byte[] Bytes, string Name)> images)
        {
            try
            {
                // Bots fill the hidden field. Pretend success so they don't retry or probe.
                if (!string.IsNullOrEmpty(request.Website)) return Ok(new { success = true, message = "Thank you! Our property consultant will contact you soon." });

                var result = await _service.CreateAsync(request, images, ClientIp);
                if (!result.Success) return Ok(new { success = false, message = result.Message });
                // Only the public code goes back: no ids, no scoring, no internal flags (incl. duplicate detection).
                return Ok(new { success = true, message = result.Message, data = new { code = result.Code } });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Public property submission failed");
                return StatusCode(500, new { success = false, message = "Something went wrong. Please try again." });
            }
        }

        /// Natural-language → structured fields. Returns a SUGGESTION only; nothing is stored.
        [HttpPost("ai/parse")]
        [EnableRateLimiting("public-ai")]
        [RequestSizeLimit(16 * 1024)]
        public async Task<IActionResult> AiParse([FromBody] AiParseRequest request, CancellationToken ct)
        {
            if (!string.IsNullOrEmpty(request.Website)) return Ok(new { success = false, message = "We couldn't understand that. Please try rephrasing." });
            if (!_parser.IsConfigured) return Ok(new { success = false, code = "ai_unavailable", message = "AI assist is not available right now. You can fill in the form manually." });
            if (string.IsNullOrWhiteSpace(request.Text)) return Ok(new { success = false, message = "Please describe your property in a sentence or two." });
            if (request.Text.Length > PropertyTextParser.MaxChars) return Ok(new { success = false, message = $"Please keep it under {PropertyTextParser.MaxChars} characters." });

            // Cost control on top of the per-minute limiter: a per-client daily budget.
            var perDay = _config.GetValue("Submissions:AiDailyLimitPerClient", 20);
            var clientKey = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes((ClientIp ?? "?") + DateTime.UtcNow.ToString("yyyyMMdd"))));
            var used = _cache.GetOrCreate("ai-day-" + clientKey, e => { e.AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(1); return new int[1]; })!;
            if (Interlocked.Increment(ref used[0]) > perDay)
                return StatusCode(429, new { success = false, code = "ai_daily_limit", message = "You've reached today's limit for AI assist. You can still fill in the form manually." });

            var (result, error) = await _parser.ParseAsync(request.Text, request.Locale, ct);
            if (result == null) return Ok(new { success = false, message = error });

            return Ok(new
            {
                success = true,
                data = new { fields = result.Fields, unresolved = result.Unresolved, clarifications = result.Clarifications, summary = result.Summary }
            });
        }
    }
}
