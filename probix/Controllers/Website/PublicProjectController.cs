using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Website;
using ProBix.Service.Submission;

namespace ProBix.Controllers.Website
{
    public class PublicProjectInquiryRequest
    {
        [System.Text.Json.Serialization.JsonPropertyName("project")] public string? Project { get; set; }
        public string? Name { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? Message { get; set; }
        /// Honeypot: real visitors never fill this (hidden field).
        public string? Website { get; set; }
    }

    /// Public API for projects: list (filters + paging), one project by slug, and the "book your share" lead form.
    [ApiController]
    [AllowAnonymous]
    public class PublicProjectController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IConfiguration _config;

        public PublicProjectController(AppDbContext db, IConfiguration config)
        {
            _db = db;
            _config = config;
        }

        private string? Media(string? path)
        {
            if (string.IsNullOrWhiteSpace(path)) return null;
            if (path.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return path;
            var rel = path.TrimStart('/');
            var configured = _config["Media:PublicBaseUrl"];
            var local = System.IO.File.Exists(Path.Combine(Directory.GetCurrentDirectory(), "uploads", rel.Replace('/', Path.DirectorySeparatorChar)));
            var origin = !local && !string.IsNullOrWhiteSpace(configured) ? configured.TrimEnd('/') : $"{Request.Scheme}://{Request.Host}";
            return $"{origin}/uploads/{rel}";
        }

        private static object? Pair(string? en, string? bn) => string.IsNullOrWhiteSpace(en) && string.IsNullOrWhiteSpace(bn) ? null : new { en = en ?? "", bn = string.IsNullOrWhiteSpace(bn) ? en ?? "" : bn };

        private static string S(JsonElement e, string name) => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";

        /// Parses one of the JSON lists, shaping every row with `shape`; a bad or empty value gives an empty list.
        private static List<object> Rows(string? json, Func<JsonElement, object?> shape)
        {
            var list = new List<object>();
            if (string.IsNullOrWhiteSpace(json)) return list;
            try
            {
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.ValueKind != JsonValueKind.Array) return list;
                foreach (var el in doc.RootElement.EnumerateArray())
                    if (shape(el) is { } row) list.Add(row);
            }
            catch (JsonException) { /* ignore a malformed list */ }
            return list;
        }

        private object Card(Project p) => new
        {
            slug = p.Slug,
            title = Pair(p.TitleEn, p.TitleBn),
            tagline = Pair(p.TaglineEn, p.TaglineBn),
            status = p.ProjectStatus,
            location = Pair(p.LocationEn, p.LocationBn),
            image = Media(p.HeroImage),
            apartment_size = p.ApartmentSize,
            land_size = p.LandSize,
            building_size = p.BuildingSize,
            bedrooms = p.Bedrooms,
            bathrooms = p.Bathrooms,
            handover = Pair(p.HandoverEn, p.HandoverBn),
            starting_price = p.StartingPrice,
            theme_color = p.ThemeColor,
            featured = p.IsFeatured,
        };

        /// GET api/public/projects?status=&q=&page=&page_size=
        [HttpGet("api/public/projects")]
        [EnableRateLimiting("public-read")]
        public async Task<IActionResult> List([FromQuery] string? status, [FromQuery] string? q, [FromQuery] int page = 1, [FromQuery(Name = "page_size")] int pageSize = 12)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 36);
            var query = _db.Projects.AsNoTracking().Where(p => p.Status);
            var s = (status ?? "").Trim().ToLowerInvariant();
            if (Project.Statuses.Contains(s)) query = query.Where(p => p.ProjectStatus == s);
            if (!string.IsNullOrWhiteSpace(q))
            {
                var t = q.Trim();
                query = query.Where(p => p.TitleEn.Contains(t) || (p.TitleBn != null && p.TitleBn.Contains(t)) || (p.LocationEn != null && p.LocationEn.Contains(t)) || (p.TaglineEn != null && p.TaglineEn.Contains(t)));
            }
            var total = await query.CountAsync();
            var counts = await _db.Projects.AsNoTracking().Where(p => p.Status).GroupBy(p => p.ProjectStatus).Select(g => new { s = g.Key, n = g.Count() }).ToListAsync();
            var rows = await query.OrderByDescending(p => p.IsFeatured).ThenBy(p => p.SerialNo).ThenByDescending(p => p.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

            Response.Headers.CacheControl = "public, max-age=60";
            return Ok(new
            {
                success = true,
                data = new
                {
                    items = rows.Select(Card),
                    total,
                    page,
                    page_size = pageSize,
                    total_pages = (int)Math.Ceiling(total / (double)pageSize),
                    counts = counts.ToDictionary(c => c.s, c => c.n),
                }
            });
        }

        /// GET api/public/projects/{slug}
        [HttpGet("api/public/projects/{slug}")]
        [EnableRateLimiting("public-read")]
        public async Task<IActionResult> Detail(string slug)
        {
            slug = (slug ?? "").Trim().ToLowerInvariant();
            var p = await _db.Projects.AsNoTracking().FirstOrDefaultAsync(x => x.Slug == slug && x.Status);
            if (p == null) return NotFound(new { success = false, message = "Project not found." });

            var related = await _db.Projects.AsNoTracking().Where(x => x.Status && x.Id != p.Id).OrderByDescending(x => x.IsFeatured).ThenBy(x => x.SerialNo).Take(3).ToListAsync();

            Response.Headers.CacheControl = "public, max-age=60";
            return Ok(new
            {
                success = true,
                data = new
                {
                    id = p.Id,
                    slug = p.Slug,
                    title = Pair(p.TitleEn, p.TitleBn),
                    tagline = Pair(p.TaglineEn, p.TaglineBn),
                    summary = Pair(p.SummaryEn, p.SummaryBn),
                    status = p.ProjectStatus,
                    location = Pair(p.LocationEn, p.LocationBn),
                    address = Pair(p.AddressEn, p.AddressBn),
                    map_url = p.MapUrl,
                    hero_image = Media(p.HeroImage),
                    hero_video = Media(p.HeroVideo),
                    theme_color = p.ThemeColor,
                    land_size = p.LandSize,
                    apartment_size = p.ApartmentSize,
                    building_size = p.BuildingSize,
                    bedrooms = p.Bedrooms,
                    bathrooms = p.Bathrooms,
                    balconies = p.Balconies,
                    has_parking = p.HasParking,
                    handover = Pair(p.HandoverEn, p.HandoverBn),
                    starting_price = p.StartingPrice,
                    price_note = Pair(p.PriceNoteEn, p.PriceNoteBn),
                    brochure_url = Media(p.BrochureUrl),
                    contact_phone = p.ContactPhone,
                    contact_whatsapp = p.ContactWhatsapp,
                    meta_description = p.MetaDescription,
                    specs = Rows(p.SpecsJson, e => new { label = Pair(S(e, "label_en"), S(e, "label_bn")), value = Pair(S(e, "value_en"), S(e, "value_bn")), icon = S(e, "icon") }),
                    distances = Rows(p.DistancesJson, e => new { place = Pair(S(e, "place_en"), S(e, "place_bn")), time = Pair(S(e, "time_en"), S(e, "time_bn")) }),
                    floor_plans = Rows(p.FloorPlansJson, e => S(e, "image").Length == 0 ? null : new { label = Pair(S(e, "label_en"), S(e, "label_bn")), image = Media(S(e, "image")) }),
                    gallery = Rows(p.GalleryJson, e => S(e, "image").Length == 0 ? null : new { image = Media(S(e, "image")), caption = Pair(S(e, "caption_en"), S(e, "caption_bn")) }),
                    highlights = Rows(p.HighlightsJson, e => new { title = Pair(S(e, "title_en"), S(e, "title_bn")), body = Pair(S(e, "body_en"), S(e, "body_bn")), icon = S(e, "icon") }),
                    related = related.Select(Card),
                }
            });
        }

        /// POST api/public/project-inquiries — the lead form of a project page.
        [HttpPost("api/public/project-inquiries")]
        [EnableRateLimiting("public-submit")]
        [RequestSizeLimit(16 * 1024)]
        public async Task<IActionResult> Inquire([FromBody] PublicProjectInquiryRequest r)
        {
            if (!string.IsNullOrWhiteSpace(r.Website)) return Ok(new { success = true }); // bots fill the hidden field

            var name = (r.Name ?? "").Trim();
            var phone = SubmissionText.NormalizeBdPhone(r.Phone);
            if (name.Length < 2 || name.Length > 120) return BadRequest(new { success = false, field = "name", message = "Please enter your name." });
            if (phone == null) return BadRequest(new { success = false, field = "phone", message = "Please enter a valid Bangladeshi mobile number." });

            var slug = (r.Project ?? "").Trim().ToLowerInvariant();
            var project = await _db.Projects.AsNoTracking().Where(x => x.Slug == slug && x.Status).Select(x => new { x.Id, x.TitleEn }).FirstOrDefaultAsync();
            if (project == null) return NotFound(new { success = false, message = "We couldn't find that project." });

            var since = DateTimeOffset.UtcNow.AddMinutes(-10).ToUnixTimeMilliseconds();
            if (await _db.ProjectInquiries.AsNoTracking().AnyAsync(i => i.ProjectId == project.Id && i.Phone == phone && i.CreatedAt >= since)) return Ok(new { success = true });

            var email = r.Email?.Trim();
            var message = r.Message?.Trim();
            _db.ProjectInquiries.Add(new ProjectInquiry
            {
                ProjectId = project.Id,
                ProjectTitle = project.TitleEn.Length > 300 ? project.TitleEn[..300] : project.TitleEn,
                Name = name,
                Phone = phone,
                Email = string.IsNullOrEmpty(email) ? null : (email.Length > 200 ? email[..200] : email),
                Message = string.IsNullOrEmpty(message) ? null : (message.Length > 1000 ? message[..1000] : message),
            });
            await _db.SaveChangesAsync();
            return Ok(new { success = true });
        }
    }
}
