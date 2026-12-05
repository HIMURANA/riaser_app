using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Product;
using ProBix.Service;
using ProBix.Service.Listing;

namespace ProBix.Controllers.Website
{
    /// Public read API for the Guides pages: area guides (list + article), the Property Guide (how to buy / sell / rent) and the loan banks.
    /// Typed bilingual DTOs; admin-written HTML is sanitised here before it leaves the server.
    [ApiController]
    [AllowAnonymous]
    public class PublicGuideController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IConfiguration _config;
        private readonly IPublicListingStore _store;

        public PublicGuideController(AppDbContext db, IConfiguration config, IPublicListingStore store)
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

        private static object? Html(string? en, string? bn)
        {
            var e = HtmlText.Clean(en);
            var b = HtmlText.Clean(bn);
            return e == null && b == null ? null : new { en = e ?? b ?? "", bn = b ?? e ?? "" };
        }

        // ------------------------------------------------------------------ area guides
        /// GET api/public/guides/areas
        [HttpGet("api/public/guides/areas")]
        [EnableRateLimiting("public-read")]
        public async Task<IActionResult> Areas()
        {
            var lists = await _db.AreaGuideLists.AsNoTracking().Where(x => x.Status && x.Slug != null).OrderBy(x => x.SerialNo).ThenBy(x => x.Id).ToListAsync();
            var withContent = (await _db.AreaGuideDetails.AsNoTracking().Where(d => d.Status).Select(d => d.AreaId).Distinct().ToListAsync()).ToHashSet();
            var snapshot = await _store.GetAsync(HttpContext.RequestAborted);

            Response.Headers.CacheControl = "public, max-age=60";
            return Ok(new
            {
                success = true,
                data = new
                {
                    items = lists.Select(a => new
                    {
                        slug = a.Slug,
                        title = Pair(a.TitleEn, a.TitleBn),
                        tagline = Pair(a.TaglineEn, a.TaglineBn),
                        thumbnail = Media(a.Thumbnail),
                        has_guide = withContent.Contains(a.Id),
                        listing_area_id = a.ListingAreaId,
                        properties = a.ListingAreaId == null ? 0 : snapshot.Items.Count(i => i.AreaId == a.ListingAreaId),
                    })
                }
            });
        }

        /// GET api/public/guides/areas/{slug}
        [HttpGet("api/public/guides/areas/{slug}")]
        [EnableRateLimiting("public-read")]
        public async Task<IActionResult> Area(string slug)
        {
            slug = (slug ?? "").Trim().ToLowerInvariant();
            var a = await _db.AreaGuideLists.AsNoTracking().FirstOrDefaultAsync(x => x.Slug == slug && x.Status);
            if (a == null) return NotFound(new { success = false, message = "Area guide not found." });

            var options = await _db.AreaGuideOptions.AsNoTracking().Where(o => o.AreaListId == a.Id && o.Status).OrderBy(o => o.Id).ToListAsync();
            var details = await _db.AreaGuideDetails.AsNoTracking().Where(d => d.AreaId == a.Id && d.Status).ToListAsync();
            var sections = options.Select(o => new { o, d = details.FirstOrDefault(d => d.OptionId == o.Id) })
                .Where(x => x.d != null && (!string.IsNullOrWhiteSpace(x.d!.DescriptionEn) || !string.IsNullOrWhiteSpace(x.d.DescriptionBn) || !string.IsNullOrWhiteSpace(x.d.Image)))
                .Select(x => new { slug = x.o.Slug, title = Pair(x.o.TitleEn, x.o.TitleBn), html = Html(x.d!.DescriptionEn, x.d.DescriptionBn), image = Media(x.d.Image), video = x.d.FirstVideoUrl })
                .ToList();

            var others = await _db.AreaGuideLists.AsNoTracking().Where(x => x.Status && x.Slug != null && x.Id != a.Id).OrderBy(x => x.SerialNo).Take(8).ToListAsync();
            var snapshot = await _store.GetAsync(HttpContext.RequestAborted);
            var items = a.ListingAreaId == null ? new List<ListingItem>() : snapshot.Items.Where(i => i.AreaId == a.ListingAreaId).ToList();

            Response.Headers.CacheControl = "public, max-age=60";
            return Ok(new
            {
                success = true,
                data = new
                {
                    slug = a.Slug,
                    title = Pair(a.TitleEn, a.TitleBn),
                    tagline = Pair(a.TaglineEn, a.TaglineBn),
                    banner = Media(a.Banner),
                    thumbnail = Media(a.Thumbnail),
                    meta_description = a.MetaDescription,
                    listing_area_id = a.ListingAreaId,
                    counts = new { sale = items.Count(i => i.Purpose == PurposeType.Sell && !i.IsLandType), rent = items.Count(i => i.Purpose == PurposeType.Rent), land = items.Count(i => i.IsLandType || i.Purpose == PurposeType.Land) },
                    sections,
                    others = others.Select(o => new { slug = o.Slug, title = Pair(o.TitleEn, o.TitleBn), thumbnail = Media(o.Thumbnail) }),
                }
            });
        }

        // ------------------------------------------------------------------ property guide (buy / sell / rent)
        /// GET api/public/guides/property — every active guide with its steps.
        [HttpGet("api/public/guides/property")]
        [EnableRateLimiting("public-read")]
        public async Task<IActionResult> PropertyGuides()
        {
            var lists = await _db.GuideLists.AsNoTracking().Where(g => g.Status).OrderBy(g => g.Id).ToListAsync();
            var ids = lists.Select(g => g.Id).ToList();
            var steps = await _db.GuideDetails.AsNoTracking().Where(d => d.Status && ids.Contains(d.GuideId)).OrderBy(d => d.Id).ToListAsync();

            Response.Headers.CacheControl = "public, max-age=60";
            return Ok(new
            {
                success = true,
                data = new
                {
                    guides = lists.Select(g => new
                    {
                        slug = g.Slug,
                        title = Pair(g.TitleEn, g.TitleBn),
                        intro = Pair(g.IntroEn, g.IntroBn),
                        thumbnail = Media(g.Thumbnail),
                        steps = steps.Where(s => s.GuideId == g.Id).Select(s => new { title = Pair(s.TitleEn, s.TitleBn), html = Html(s.DescriptionEn, s.DescriptionBn), image = Media(s.Image), video = s.VideoUrl }),
                    })
                }
            });
        }

        // ------------------------------------------------------------------ loan banks
        /// GET api/public/loans/banks — the banks shown beside the loan calculator. Rates are only shown when staff (or the rates feed) set them.
        [HttpGet("api/public/loans/banks")]
        [EnableRateLimiting("public-read")]
        public async Task<IActionResult> Banks()
        {
            var banks = await _db.LoanBanks.AsNoTracking().Where(b => b.Status).OrderBy(b => b.SerialNo).ThenBy(b => b.Id).ToListAsync();
            Response.Headers.CacheControl = "public, max-age=60";
            return Ok(new
            {
                success = true,
                data = new
                {
                    banks = banks.Select(b => new
                    {
                        id = b.Id,
                        name = b.BankName,
                        logo = Media(b.Logo),
                        url = b.WebsiteUrl,
                        rate_min = b.RateMin,
                        rate_max = b.RateMax,
                        rate_text = b.InterestRate,
                        max_ltv_percent = b.MaxLtvPercent,
                        max_amount = b.MaxLoanAmount,
                        max_tenure = b.MaxTenure,
                        tenure_years = b.TenureYears,
                        fee = b.ProcessingFee,
                        updated_at = b.RatesUpdatedAt,
                        source = b.Source,
                    }),
                    rates_updated_at = banks.Max(b => b.RatesUpdatedAt),
                }
            });
        }
    }
}
