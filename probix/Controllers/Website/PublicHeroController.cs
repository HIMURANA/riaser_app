using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Website;

namespace ProBix.Controllers.Website
{
    /// Public, read-only hero configuration for the website. Returns only what the page needs
    /// (no audit/staff fields). Media are absolute URLs so the website needs no knowledge of storage layout.
    [Route("api/public/hero")]
    [ApiController]
    [AllowAnonymous]
    public class PublicHeroController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IConfiguration _config;

        public PublicHeroController(AppDbContext db, IConfiguration config)
        {
            _db = db;
            _config = config;
        }

        /// A file that exists in THIS server's uploads folder is served from this server; anything else comes from `Media:PublicBaseUrl`
        /// (local development against the live database, where photos live on the live server but new website uploads are local).
        private string MediaUrl(string? path)
        {
            if (string.IsNullOrWhiteSpace(path)) return "";
            var rel = path.TrimStart('/');
            var configured = _config["Media:PublicBaseUrl"];
            var local = System.IO.File.Exists(Path.Combine(Directory.GetCurrentDirectory(), "uploads", rel.Replace('/', Path.DirectorySeparatorChar)));
            var origin = !local && !string.IsNullOrWhiteSpace(configured) ? configured.TrimEnd('/') : $"{Request.Scheme}://{Request.Host}";
            return $"{origin}/uploads/{rel}";
        }

        [HttpGet]
        public async Task<IActionResult> Get([FromQuery] string? page)
        {
            page = page != null && HeroSettings.Pages.Contains(page, StringComparer.OrdinalIgnoreCase)
                ? HeroSettings.Pages.First(x => string.Equals(x, page, StringComparison.OrdinalIgnoreCase))
                : HeroSettings.PageHome;
            var s = await _db.HeroSettings.AsNoTracking().Where(x => x.PageKey == page).OrderBy(x => x.Id).FirstOrDefaultAsync();
            if (s == null) return Ok(new { success = true, data = (object?)null });

            string? Url(string? p) => string.IsNullOrWhiteSpace(p) ? null : MediaUrl(p);

            var slides = s.Mode == HeroSettings.ModeSlider
                ? await _db.HeroSlides.AsNoTracking().Where(x => x.PageKey == page && x.Status).OrderBy(x => x.SerialNo).ThenBy(x => x.Id).ToListAsync()
                : new List<HeroSlide>();

            Response.Headers.CacheControl = "public, max-age=60";
            return Ok(new
            {
                success = true,
                data = new
                {
                    mode = s.Mode,
                    video_url = s.Mode == HeroSettings.ModeVideo ? Url(s.VideoPath) : null,
                    poster_url = Url(s.PosterPath),
                    slide_interval_seconds = s.SlideIntervalSeconds,
                    eyebrow = new { en = s.EyebrowEn, bn = s.EyebrowBn },
                    title = new { en = s.TitleEn, bn = s.TitleBn },
                    subtitle = new { en = s.SubtitleEn, bn = s.SubtitleBn },
                    slides = slides.Select(x => new { url = Url(x.ImagePath), alt = new { en = x.AltEn, bn = x.AltBn } })
                }
            });
        }
    }
}
