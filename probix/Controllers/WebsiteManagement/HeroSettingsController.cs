using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Website;
using ProBix.Model.Website;
using ProBix.Service;
using ProBix.Service.Access;

namespace ProBix.Controllers.WebsiteManagement
{
    /// Admin API for the public home-page hero (video or image slider + EN/BN texts).
    /// Content key `home_hero`: Read = view, Write = save.
    [Route("api/hero-settings")]
    [ApiController]
    [Authorize]
    [PermissionCheckedInCode("each action checks its content key in the controller / workflow service")]
    public class HeroSettingsController : ControllerBase
    {
        /// Banner permissions follow the same page groups shown in Website Management. A user with a Guides
        /// banner permission must not also be able to edit Company or Services banners.
        private static readonly IReadOnlyDictionary<string, string> PermissionByPage = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [HeroSettings.PageHome] = "home_hero",
            [HeroSettings.PageProperties] = "listing_banner",
            ["add-property"] = "listing_banner",
            ["projects"] = "page_banners_projects",
            ["area-guides"] = "page_banners_guides",
            ["property-guide"] = "page_banners_guides",
            ["loan-calculator"] = "page_banners_guides",
            ["land-calculator"] = "page_banners_services",
            ["home-loan"] = "page_banners_services",
            ["interior"] = "page_banners_services",
            ["blog"] = "page_banners_blog",
            ["about"] = "page_banners_company",
            ["career"] = "page_banners_company",
            ["contact"] = "page_banners_company",
            ["privacy"] = "page_banners_company"
        };

        private Task<bool> Allowed(string page, EPermissionType type) =>
            PermissionByPage.TryGetValue(page, out var key)
                ? _permissions.HasAsync(User, key, type)
                : Task.FromResult(false);
        /// Every supported page banner carries its own localized text.
        private static bool HasTexts(string page) => HeroSettings.Pages.Contains(page, StringComparer.OrdinalIgnoreCase);
        private static string Page(string? page) => page != null && HeroSettings.Pages.Contains(page, StringComparer.OrdinalIgnoreCase)
            ? HeroSettings.Pages.First(x => string.Equals(x, page, StringComparison.OrdinalIgnoreCase))
            : HeroSettings.PageHome;
        private readonly AppDbContext _db;
        private readonly IMenuPermissionChecker _permissions;

        public HeroSettingsController(AppDbContext db, IMenuPermissionChecker permissions)
        {
            _db = db;
            _permissions = permissions;
        }

        private async Task<object?> Audit(int? userId, long? at)
        {
            if (userId == null || userId == 0) return null;
            var name = await _db.Users.AsNoTracking().Where(u => u.Id == userId).Select(u => u.Name).FirstOrDefaultAsync();
            return new { id = userId, name, at };
        }

        [HttpGet]
        public async Task<IActionResult> Get([FromQuery] string? page)
        {
            page = Page(page);
            if (!await Allowed(page, EPermissionType.Read))
                return StatusCode(403, new { success = false, message = "You don't have permission to view this banner." });

            var settings = await _db.HeroSettings.AsNoTracking().Where(x => x.PageKey == page).OrderBy(x => x.Id).FirstOrDefaultAsync();
            var slides = await _db.HeroSlides.AsNoTracking().Where(x => x.PageKey == page).OrderBy(x => x.SerialNo).ThenBy(x => x.Id).ToListAsync();

            return Ok(new
            {
                success = true,
                data = new
                {
                    exists = settings != null,
                    settings = settings == null ? null : new
                    {
                        mode = settings.Mode,
                        video_path = settings.VideoPath,
                        poster_path = settings.PosterPath,
                        slide_interval_seconds = settings.SlideIntervalSeconds,
                        eyebrow_en = settings.EyebrowEn,
                        eyebrow_bn = settings.EyebrowBn,
                        title_en = settings.TitleEn,
                        title_bn = settings.TitleBn,
                        subtitle_en = settings.SubtitleEn,
                        subtitle_bn = settings.SubtitleBn,
                        created = await Audit(settings.CreatedBy, settings.CreatedAt),
                        updated = await Audit(settings.UpdatedBy, settings.UpdatedAt)
                    },
                    slides = slides.Select(s => new { id = s.Id, image_path = s.ImagePath, alt_en = s.AltEn, alt_bn = s.AltBn, status = s.Status, serial_no = s.SerialNo })
                }
            });
        }

        /// Create-or-update. Slides arrive in display order and replace the stored set.
        [HttpPut]
        public async Task<IActionResult> Save([FromBody] HeroSettingsRequest request, [FromQuery] string? page)
        {
            page = Page(page);
            if (!await Allowed(page, EPermissionType.Write))
                return StatusCode(403, new { success = false, message = "You don't have permission to edit this banner." });

            var errors = new List<string>();
            if (HasTexts(page) && (string.IsNullOrWhiteSpace(request.TitleEn) || string.IsNullOrWhiteSpace(request.TitleBn))) errors.Add("Main title is required in English and Bangla.");
            if (HasTexts(page) && (string.IsNullOrWhiteSpace(request.SubtitleEn) || string.IsNullOrWhiteSpace(request.SubtitleBn))) errors.Add("Subtitle is required in English and Bangla.");
            if (request.Mode == HeroSettings.ModeVideo && string.IsNullOrWhiteSpace(request.VideoPath)) errors.Add("Upload a video, or switch to slider mode.");
            if (request.Mode == HeroSettings.ModeSlider && !request.Slides.Any(s => s.Status && !string.IsNullOrWhiteSpace(s.ImagePath))) errors.Add("Add at least one active image for the slider.");
            if (errors.Count > 0) return BadRequest(new { success = false, message = string.Join(" ", errors), errors });

            await using var tx = await _db.Database.BeginTransactionAsync();

            var entity = await _db.HeroSettings.Where(x => x.PageKey == page).OrderBy(x => x.Id).FirstOrDefaultAsync();
            var isNew = entity == null;
            entity ??= new HeroSettings { PageKey = page };

            entity.Mode = request.Mode;
            entity.VideoPath = Clean(request.VideoPath);
            entity.PosterPath = Clean(request.PosterPath);
            entity.SlideIntervalSeconds = request.SlideIntervalSeconds;
            entity.EyebrowEn = Clean(request.EyebrowEn);
            entity.EyebrowBn = Clean(request.EyebrowBn);
            entity.TitleEn = (request.TitleEn ?? "").Trim();
            entity.TitleBn = (request.TitleBn ?? "").Trim();
            entity.SubtitleEn = (request.SubtitleEn ?? "").Trim();
            entity.SubtitleBn = (request.SubtitleBn ?? "").Trim();
            if (isNew) _db.HeroSettings.Add(entity);

            // Replace slides, keeping the audit trail of the ones that remain (matched by image path).
            var existing = await _db.HeroSlides.Where(x => x.PageKey == page).ToListAsync();
            var keep = new HashSet<HeroSlide>();
            var order = 1;
            foreach (var s in request.Slides.Where(s => !string.IsNullOrWhiteSpace(s.ImagePath)))
            {
                var path = s.ImagePath.Trim();
                var slide = existing.FirstOrDefault(e => e.ImagePath == path && !keep.Contains(e));
                if (slide == null) { slide = new HeroSlide { ImagePath = path, PageKey = page }; _db.HeroSlides.Add(slide); }
                slide.AltEn = Clean(s.AltEn);
                slide.AltBn = Clean(s.AltBn);
                slide.Status = s.Status;
                slide.SerialNo = order++;
                keep.Add(slide);
            }
            _db.HeroSlides.RemoveRange(existing.Where(e => !keep.Contains(e)));

            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return Ok(new { success = true });
        }

        private static string? Clean(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();
    }
}
