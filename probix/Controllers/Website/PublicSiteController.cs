using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;

namespace ProBix.Controllers.Website
{
    /// Public read API for the editable parts of the website pages (section settings, content blocks, testimonials, partners).
    /// Typed bilingual DTOs ({ en, bn } pairs, absolute media URLs); never returns entities. Admin side: `site_sections`, `site_blocks`,
    /// `testimonials`, `partners` in Website management.
    [Route("api/public/site")]
    [ApiController]
    [AllowAnonymous]
    public class PublicSiteController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IConfiguration _config;

        public PublicSiteController(AppDbContext db, IConfiguration config)
        {
            _db = db;
            _config = config;
        }

        /// Absolute URLs stay as they are (content imported from the old site); file names become /uploads links (this server if the file is here, else Media:PublicBaseUrl).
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

        private static object? Json(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;
            try { return JsonSerializer.Deserialize<JsonElement>(raw); } catch { return null; }
        }

        /// GET api/public/site/page/{page} — every section row of a page (enabled flag included, so the website can hide a switched-off section
        /// and keep its built-in copy for a section that has no row yet) and the active blocks grouped by section.
        [HttpGet("page/{page}")]
        [EnableRateLimiting("public-read")]
        public async Task<IActionResult> Page(string page)
        {
            page = (page ?? "").Trim().ToLowerInvariant();
            var sections = await _db.SiteSections.AsNoTracking().Where(x => x.PageKey == page).OrderBy(x => x.SerialNo).ToListAsync();
            var blocks = await _db.SiteBlocks.AsNoTracking().Where(x => x.PageKey == page && x.Status).OrderBy(x => x.SerialNo).ThenBy(x => x.Id).ToListAsync();

            Response.Headers.CacheControl = "public, max-age=60";
            return Ok(new
            {
                success = true,
                data = new
                {
                    sections = sections.Select(s => new
                    {
                        key = s.SectionKey,
                        enabled = s.Enabled,
                        serial_no = s.SerialNo,
                        eyebrow = Pair(s.EyebrowEn, s.EyebrowBn),
                        title = Pair(s.TitleEn, s.TitleBn),
                        subtitle = Pair(s.SubtitleEn, s.SubtitleBn),
                        cta = s.CtaUrl == null && s.CtaLabelEn == null ? null : new { label = Pair(s.CtaLabelEn, s.CtaLabelBn), url = s.CtaUrl },
                    }),
                    blocks = blocks.GroupBy(b => b.SectionKey).ToDictionary(g => g.Key, g => g.Select(b => new
                    {
                        id = b.Id,
                        title = Pair(b.TitleEn, b.TitleBn),
                        subtitle = Pair(b.SubtitleEn, b.SubtitleBn),
                        body = Pair(b.BodyEn, b.BodyBn),
                        icon = b.Icon,
                        image = Media(b.Image),
                        link = b.LinkUrl,
                        cta = Pair(b.CtaEn, b.CtaBn),
                        value = b.Value,
                        extra = Json(b.ExtraJson),
                    }).ToList()),
                }
            });
        }

        /// GET api/public/site/settings — company details for the footer, advisor line and social links. Every field may be null: the website then keeps its built-in value.
        [HttpGet("settings")]
        [EnableRateLimiting("public-read")]
        public async Task<IActionResult> Settings()
        {
            var s = await _db.SiteSettings.AsNoTracking().OrderBy(x => x.Id).FirstOrDefaultAsync();
            Response.Headers.CacheControl = "public, max-age=60";
            if (s == null) return Ok(new { success = true, data = (object?)null });
            return Ok(new
            {
                success = true,
                data = new
                {
                    company_name = Pair(s.CompanyNameEn, s.CompanyNameBn),
                    footer_about = Pair(s.FooterAboutEn, s.FooterAboutBn),
                    footer_tagline = Pair(s.FooterTaglineEn, s.FooterTaglineBn),
                    address = Pair(s.AddressEn, s.AddressBn),
                    email = string.IsNullOrWhiteSpace(s.Email) ? null : s.Email,
                    advisor_phone = s.AdvisorPhone,
                    whatsapp_number = s.WhatsappNumber,
                    map_url = string.IsNullOrWhiteSpace(s.MapUrl) ? null : s.MapUrl,
                    logo = Media(s.Logo),
                    default_og_image = Media(s.DefaultOgImage),
                    phones = Json(s.PhonesJson),
                    socials = Json(s.SocialsJson),
                    hours = Json(s.HoursJson),
                }
            });
        }

        /// GET api/public/site/navigation — header and footer menus as trees (active items only, in order).
        [HttpGet("navigation")]
        [EnableRateLimiting("public-read")]
        public async Task<IActionResult> Navigation()
        {
            var all = await _db.NavItems.AsNoTracking().Where(x => x.Status).OrderBy(x => x.SerialNo).ThenBy(x => x.Id).ToListAsync();
            object Node(ProBix.Entity.Website.NavItem n) => new
            {
                id = n.Id,
                label = Pair(n.LabelEn, n.LabelBn),
                description = Pair(n.DescriptionEn, n.DescriptionBn),
                href = n.Href,
                icon = n.Icon,
                new_tab = n.NewTab,
                children = all.Where(c => c.ParentId == n.Id && c.Location == n.Location).Select(Node).ToList(),
            };
            List<object> Tree(string location) => all.Where(x => x.Location == location && x.ParentId == null).Select(Node).ToList();
            Response.Headers.CacheControl = "public, max-age=60";
            return Ok(new { success = true, data = new { header = Tree(ProBix.Entity.Website.NavItem.Header), footer = Tree(ProBix.Entity.Website.NavItem.Footer) } });
        }

        /// GET api/public/site/pages — SEO and banner texts for every page that has an override (empty fields are null = keep the built-in text).
        [HttpGet("pages")]
        [EnableRateLimiting("public-read")]
        public async Task<IActionResult> Pages()
        {
            var rows = await _db.PageMetas.AsNoTracking().ToListAsync();
            Response.Headers.CacheControl = "public, max-age=60";
            return Ok(new
            {
                success = true,
                data = rows.ToDictionary(r => r.PageKey, r => new
                {
                    seo_title = Pair(r.SeoTitleEn, r.SeoTitleBn),
                    seo_description = Pair(r.SeoDescriptionEn, r.SeoDescriptionBn),
                    og_image = Media(r.OgImage),
                    eyebrow = Pair(r.EyebrowEn, r.EyebrowBn),
                    title = Pair(r.TitleEn, r.TitleBn),
                    subtitle = Pair(r.SubtitleEn, r.SubtitleBn),
                    intro = Pair(ProBix.Service.HtmlText.Clean(r.IntroEn), ProBix.Service.HtmlText.Clean(r.IntroBn)),
                })
            });
        }

        /// GET api/public/site/texts — the staff's replacements of website texts: { namespace: { key: { en, bn } } } (only known keys).
        [HttpGet("texts")]
        [EnableRateLimiting("public-read")]
        public async Task<IActionResult> Texts()
        {
            var rows = await _db.TextOverrides.AsNoTracking().ToListAsync();
            Response.Headers.CacheControl = "public, max-age=60";
            var data = rows.Where(r => ProBix.Controllers.WebsiteManagement.WebsiteTextsController.KnownText(r.Namespace, r.TextKey))
                .GroupBy(r => r.Namespace)
                .ToDictionary(g => g.Key, g => g.ToDictionary(r => r.TextKey, r => new { en = r.ValueEn, bn = r.ValueBn }));
            return Ok(new { success = true, data });
        }

        /// GET api/public/site/testimonials
        [HttpGet("testimonials")]
        [EnableRateLimiting("public-read")]
        public async Task<IActionResult> Testimonials()
        {
            var items = await _db.Testimonials.AsNoTracking().Where(x => x.Status).OrderBy(x => x.SerialNo).ThenBy(x => x.Id).ToListAsync();
            Response.Headers.CacheControl = "public, max-age=60";
            return Ok(new
            {
                success = true,
                data = new
                {
                    items = items.Select(t => new
                    {
                        id = t.Id,
                        name = t.Name,
                        role = Pair(t.RoleEn, t.RoleBn),
                        avatar = Media(t.Avatar),
                        quote = Pair(t.QuoteEn, t.QuoteBn),
                        rating = t.Rating,
                        source = t.Source,
                    })
                }
            });
        }

        /// GET api/public/site/partners — logos for the "Reliable partners" marquee.
        [HttpGet("partners")]
        [EnableRateLimiting("public-read")]
        public async Task<IActionResult> Partners()
        {
            var items = await _db.Partners.AsNoTracking().Where(x => x.Status).OrderBy(x => x.SerialNo).ToListAsync();
            Response.Headers.CacheControl = "public, max-age=60";
            return Ok(new { success = true, data = new { items = items.Select(p => new { id = p.Id, name = p.Name, logo = Media(p.Logo), url = p.WebsiteUrl }) } });
        }
    }
}
