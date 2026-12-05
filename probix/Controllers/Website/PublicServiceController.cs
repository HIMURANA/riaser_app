using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Website;
using ProBix.Service;
using ProBix.Service.Listing;
using ProBix.Service.Submission;

namespace ProBix.Controllers.Website
{
    public class PublicServiceRequest
    {
        public string? Kind { get; set; }
        public string? Name { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? Message { get; set; }
        [System.Text.Json.Serialization.JsonPropertyName("preferred_time")] public string? PreferredTime { get; set; }
        // home loan
        [System.Text.Json.Serialization.JsonPropertyName("property_id")] public string? PropertyId { get; set; }
        [System.Text.Json.Serialization.JsonPropertyName("bank_id")] public int? BankId { get; set; }
        [System.Text.Json.Serialization.JsonPropertyName("loan_amount")] public decimal? LoanAmount { get; set; }
        [System.Text.Json.Serialization.JsonPropertyName("monthly_income")] public decimal? MonthlyIncome { get; set; }
        public string? Profession { get; set; }
        // interior
        [System.Text.Json.Serialization.JsonPropertyName("interior")] public string? Interior { get; set; }
        [System.Text.Json.Serialization.JsonPropertyName("space_type")] public string? SpaceType { get; set; }
        public string? Location { get; set; }
        [System.Text.Json.Serialization.JsonPropertyName("size_sqft")] public decimal? SizeSqft { get; set; }
        public string? Budget { get; set; }
        public string? Source { get; set; }
        /// Honeypot: real visitors never fill this (hidden field).
        public string? Website { get; set; }
    }

    /// Public API for the Services pages: interior services (list + one by slug) and the lead form shared by Home loan and Interior.
    [ApiController]
    [AllowAnonymous]
    public class PublicServiceController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IConfiguration _config;
        private readonly IPublicListingStore _store;

        public PublicServiceController(AppDbContext db, IConfiguration config, IPublicListingStore store)
        {
            _db = db;
            _config = config;
            _store = store;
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

        // ------------------------------------------------------------------ interior
        /// GET api/public/services/interior
        [HttpGet("api/public/services/interior")]
        [EnableRateLimiting("public-read")]
        public async Task<IActionResult> InteriorList()
        {
            var items = await _db.Interiors.AsNoTracking().Where(x => x.Status && x.Slug != null).OrderBy(x => x.Id).ToListAsync();
            Response.Headers.CacheControl = "public, max-age=60";
            return Ok(new { success = true, data = new { items = items.Select(i => new { slug = i.Slug, title = Pair(i.TitleEn, i.TitleBn), subtitle = Pair(i.SubtitleEn, i.SubtitleBn), image = Media(i.BannerImage) }) } });
        }

        /// GET api/public/services/interior/{slug} — the service with its information blocks, gallery and FAQs (empty lists when staff have not added any).
        [HttpGet("api/public/services/interior/{slug}")]
        [EnableRateLimiting("public-read")]
        public async Task<IActionResult> InteriorDetail(string slug)
        {
            slug = (slug ?? "").Trim().ToLowerInvariant();
            var i = await _db.Interiors.AsNoTracking().FirstOrDefaultAsync(x => x.Slug == slug && x.Status);
            if (i == null) return NotFound(new { success = false, message = "Service not found." });

            var info = await _db.InteriorInfos.AsNoTracking().Where(x => x.InteriorId == i.Id && x.Status).OrderBy(x => x.SerialNo).ThenBy(x => x.Id).ToListAsync();
            var gallery = await _db.InteriorGalleries.AsNoTracking().Where(x => x.InteriorId == i.Id && x.Status).OrderBy(x => x.Id).ToListAsync();
            var faqs = await _db.InteriorFaqs.AsNoTracking().Where(x => x.InteriorId == i.Id && x.Status).OrderBy(x => x.Id).ToListAsync();
            var others = await _db.Interiors.AsNoTracking().Where(x => x.Status && x.Slug != null && x.Id != i.Id).OrderBy(x => x.Id).ToListAsync();

            Response.Headers.CacheControl = "public, max-age=60";
            return Ok(new
            {
                success = true,
                data = new
                {
                    slug = i.Slug,
                    title = Pair(i.TitleEn, i.TitleBn),
                    subtitle = Pair(i.SubtitleEn, i.SubtitleBn),
                    image = Media(i.BannerImage),
                    information = info.Select(x => new { title = Pair(x.TitleEn, x.TitleBn), html = Pair(HtmlText.Clean(x.DescriptionEn), HtmlText.Clean(x.DescriptionBn)), image = Media(x.Image) }),
                    gallery = gallery.Select(g => Media(g.ImageUrl)).Where(u => u != null),
                    faqs = faqs.Select(f => new { question = Pair(f.QuestionEn, f.QuestionBn), answer = Pair(f.AnswerEn, f.AnswerBn) }),
                    others = others.Select(o => new { slug = o.Slug, title = Pair(o.TitleEn, o.TitleBn), image = Media(o.BannerImage) }),
                }
            });
        }

        // ------------------------------------------------------------------ lead form
        /// POST api/public/service-requests — home loan application or interior request.
        [HttpPost("api/public/service-requests")]
        [EnableRateLimiting("public-submit")]
        [RequestSizeLimit(16 * 1024)]
        public async Task<IActionResult> Submit([FromBody] PublicServiceRequest r)
        {
            if (!string.IsNullOrWhiteSpace(r.Website)) return Ok(new { success = true }); // bots fill the hidden field

            var kind = (r.Kind ?? "").Trim().ToLowerInvariant();
            if (!ServiceRequest.Kinds.Contains(kind)) return BadRequest(new { success = false, message = "Unknown request type." });
            var name = (r.Name ?? "").Trim();
            var phone = SubmissionText.NormalizeBdPhone(r.Phone);
            if (name.Length < 2 || name.Length > 120) return BadRequest(new { success = false, field = "name", message = "Please enter your name." });
            if (phone == null) return BadRequest(new { success = false, field = "phone", message = "Please enter a valid Bangladeshi mobile number." });

            static string? Trim(string? s, int max) { s = s?.Trim(); return string.IsNullOrEmpty(s) ? null : (s.Length > max ? s[..max] : s); }
            var entity = new ServiceRequest
            {
                Kind = kind, Name = name, Phone = phone, Email = Trim(r.Email, 200), PreferredTime = Trim(r.PreferredTime, 60), Message = Trim(r.Message, 1000), Source = Trim(r.Source, 40),
            };

            if (kind == ServiceRequest.HomeLoan)
            {
                if (r.LoanAmount is { } la && (la < 0 || la > 10_000_000_000m)) return BadRequest(new { success = false, field = "loan_amount", message = "Please check the loan amount." });
                if (r.MonthlyIncome is { } mi && (mi < 0 || mi > 1_000_000_000m)) return BadRequest(new { success = false, field = "monthly_income", message = "Please check the monthly income." });
                entity.LoanAmount = r.LoanAmount;
                entity.MonthlyIncome = r.MonthlyIncome;
                entity.Profession = Trim(r.Profession, 100);
                if (r.BankId is { } bankId)
                {
                    var bank = await _db.LoanBanks.AsNoTracking().Where(b => b.Id == bankId && b.Status).Select(b => b.BankName).FirstOrDefaultAsync();
                    if (bank == null) return BadRequest(new { success = false, field = "bank_id", message = "We couldn't find that bank." });
                    entity.BankId = bankId;
                    entity.BankName = bank;
                }
                var pid = Trim(r.PropertyId, 50);
                if (pid != null)
                {
                    var snapshot = await _store.GetAsync(HttpContext.RequestAborted);
                    static string Norm(string s) => new string(s.Where(c => !char.IsWhiteSpace(c)).ToArray());
                    var item = snapshot.Items.FirstOrDefault(i => string.Equals(Norm(i.PropertyId), Norm(pid), StringComparison.OrdinalIgnoreCase));
                    if (item == null) return BadRequest(new { success = false, field = "property_id", message = "We couldn't find that Property ID." });
                    entity.PropertyId = item.PropertyId;
                    entity.PropertyTitle = Trim(item.Title, 300);
                }
            }
            else
            {
                var slug = (r.Interior ?? "").Trim().ToLowerInvariant();
                if (slug.Length > 0)
                {
                    var service = await _db.Interiors.AsNoTracking().Where(x => x.Slug == slug && x.Status).Select(x => x.TitleEn).FirstOrDefaultAsync();
                    if (service == null) return BadRequest(new { success = false, field = "interior", message = "We couldn't find that service." });
                    entity.InteriorSlug = slug;
                    entity.InteriorTitle = Trim(service, 500);
                }
                if (r.SizeSqft is { } sz && (sz < 0 || sz > 10_000_000m)) return BadRequest(new { success = false, field = "size_sqft", message = "Please check the size." });
                entity.SpaceType = Trim(r.SpaceType, 60);
                entity.Location = Trim(r.Location, 200);
                entity.SizeSqft = r.SizeSqft;
                entity.Budget = Trim(r.Budget, 100);
            }

            var since = DateTimeOffset.UtcNow.AddMinutes(-10).ToUnixTimeMilliseconds();
            if (await _db.ServiceRequests.AsNoTracking().AnyAsync(x => x.Kind == kind && x.Phone == phone && x.CreatedAt >= since)) return Ok(new { success = true });

            _db.ServiceRequests.Add(entity);
            await _db.SaveChangesAsync();
            return Ok(new { success = true });
        }
    }
}
