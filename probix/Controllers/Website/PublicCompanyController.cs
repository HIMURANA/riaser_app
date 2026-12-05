using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Website;
using ProBix.Service;
using ProBix.Service.Submission;

namespace ProBix.Controllers.Website
{
    public class PublicContactRequest
    {
        public string? Name { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? Subject { get; set; }
        public string? Message { get; set; }
        /// Honeypot: real visitors never fill this (hidden field).
        public string? Website { get; set; }
    }

    /// Public API for the Company pages: About us, the Career page text and the Contact page, plus the contact form.
    /// Job circulars and applications are served by the recruitment API (api/public/recruitment). Typed bilingual DTOs; admin HTML is sanitised here.
    [ApiController]
    [AllowAnonymous]
    public class PublicCompanyController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IConfiguration _config;

        public PublicCompanyController(AppDbContext db, IConfiguration config)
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
        private static object? Html(string? en, string? bn) { var e = HtmlText.Clean(en); var b = HtmlText.Clean(bn); return e == null && b == null ? null : new { en = e ?? b ?? "", bn = b ?? e ?? "" }; }

        /// The YouTube video id from a pasted iframe, watch link or short link.
        private static string? YouTubeId(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            var m = Regex.Match(text, @"(?:youtube(?:-nocookie)?\.com/(?:embed/|watch\?v=|shorts/)|youtu\.be/)([A-Za-z0-9_-]{11})");
            return m.Success ? m.Groups[1].Value : null;
        }

        // ------------------------------------------------------------------ about
        /// GET api/public/company/about
        [HttpGet("api/public/company/about")]
        [EnableRateLimiting("public-read")]
        public async Task<IActionResult> About()
        {
            var a = await _db.AboutUs.AsNoTracking().Where(x => x.Status).OrderBy(x => x.Id).FirstOrDefaultAsync();
            var why = await _db.WhyUs.AsNoTracking().Where(x => x.Status).OrderBy(x => x.SerialNo).ToListAsync();
            var team = await _db.OurTeams.AsNoTracking().Where(x => x.Status).OrderBy(x => x.SortOrder).ThenBy(x => x.Id).ToListAsync();
            var albums = await _db.GalleryAlbums.AsNoTracking().Where(x => x.Status && x.Homepage).OrderBy(x => x.SerialNo).ToListAsync();
            var albumIds = albums.Select(x => x.Id).ToList();
            var images = await _db.AboutUsGalleries.AsNoTracking().Where(x => albumIds.Contains(x.AlbumId) && x.Status).OrderBy(x => x.SerialNo).ToListAsync();

            object? Leader(string? title, string? nameEn, string? nameBn, string? desEn, string? desBn, string? textEn, string? textBn, string? image) =>
                string.IsNullOrWhiteSpace(nameEn) && string.IsNullOrWhiteSpace(nameBn) ? null : new { title = (object?)null, name = Pair(nameEn, nameBn), designation = Pair(desEn, desBn), text = Html(textEn, textBn), image = Media(image) };

            object? Stat(string? vEn, string? vBn, string? lEn, string? lBn) => string.IsNullOrWhiteSpace(vEn) && string.IsNullOrWhiteSpace(vBn) ? null : new { value = Pair(vEn?.Trim(), vBn?.Trim()), label = Pair(lEn, lBn) };
            object? Block(string? tEn, string? tBn, string? hEn, string? hBn, string? image) => string.IsNullOrWhiteSpace(hEn) && string.IsNullOrWhiteSpace(hBn) ? null : new { title = Pair(tEn, tBn), html = Html(hEn, hBn), image = Media(image) };

            Response.Headers.CacheControl = "public, max-age=60";
            return Ok(new
            {
                success = true,
                data = new
                {
                    page = a == null ? null : new
                    {
                        title = Pair(a.PageTitleEn, a.PageTitleBn),
                        banner = Media(a.PageBannerImage),
                        story = Block(a.OurStoryTitleEn, a.OurStoryTitleBn, a.OurStoryEn, a.OurStoryBn, a.OurStoryImage),
                        mission = Block(a.MissionTitleEn, a.MissionTitleBn, a.MissionEn, a.MissionBn, a.MissionImage),
                        vision = Block(a.VisionTitleEn, a.VisionTitleBn, a.VisionEn, a.VisionBn, a.VisionImage),
                        video_id = YouTubeId(a.VideoLink),
                        stats = new[] { Stat(a.Data1En, a.Data1Bn, a.DataTitle1En, a.DataTitle1Bn), Stat(a.Data2En, a.Data2Bn, a.DataTitle2En, a.DataTitle2Bn), Stat(a.Data3En, a.Data3Bn, a.DataTitle3En, a.DataTitle3Bn), Stat(a.Data4En, a.Data4Bn, a.DataTitle4En, a.DataTitle4Bn) }.Where(x => x != null),
                        leaders = new[]
                        {
                            Leader(a.MasterMindTitleEn, a.MasterMindNameEn, a.MasterMindNameBn, a.MasterMindDesignationEn, a.MasterMindDesignationBn, a.MasterMindTextEn, a.MasterMindTextBn, a.MasterMindImage),
                            Leader(a.SecondMasterMindTitleEn, a.SecondMasterMindNameEn, a.SecondMasterMindNameBn, a.SecondMasterMindDesignationEn, a.SecondMasterMindDesignationBn, a.SecondMasterMindTextEn, a.SecondMasterMindTextBn, a.SecondMasterMindImage),
                        }.Where(x => x != null),
                        why_title = Pair(a.WhyUsTitleEn, a.WhyUsTitleBn),
                        gallery_title = Pair(a.GalleryTitleEn, a.GalleryTitleBn),
                    },
                    why_us = why.Select(w => new { title = Pair(w.TitleEn, w.TitleBn), html = Html(w.DescriptionEn, w.DescriptionBn), image = Media(w.Icon) }),
                    gallery = albums.Select(al => new { name = Pair(al.NameEn, al.NameBn), images = images.Where(i => i.AlbumId == al.Id).Select(i => new { title = Pair(i.TitleEn, i.TitleBn), image = Media(i.ImageUrl) }) }).Where(al => al.images.Any()),
                    team = team.Select(t => new { name = Pair(t.NameEn, t.NameBn), designation = Pair(t.DesignationEn, t.DesignationBn), image = Media(t.ImageUrl) }),
                }
            });
        }

        // ------------------------------------------------------------------ career page text
        /// GET api/public/company/career
        [HttpGet("api/public/company/career")]
        [EnableRateLimiting("public-read")]
        public async Task<IActionResult> Career()
        {
            var p = await _db.CareerPages.AsNoTracking().Where(x => x.Status).OrderBy(x => x.Id).FirstOrDefaultAsync();
            var values = await _db.SiteBlocks.AsNoTracking().Where(b => b.PageKey == "career" && b.SectionKey == "core_values" && b.Status).OrderBy(b => b.SerialNo).ToListAsync();
            Response.Headers.CacheControl = "public, max-age=60";
            return Ok(new
            {
                success = true,
                data = new
                {
                    page = p == null ? null : new { title = Pair(p.TitleEn, p.TitleBn), description = Pair(p.DescriptionEn, p.DescriptionBn), banner = Media(p.BannerImage) },
                    values = values.Select(v => new { title = Pair(v.TitleEn, v.TitleBn), html = Html(v.BodyEn, v.BodyBn), image = Media(v.Image) }),
                }
            });
        }

        /// GET api/public/company/privacy
        [HttpGet("api/public/company/privacy")]
        [EnableRateLimiting("public-read")]
        public async Task<IActionResult> Privacy()
        {
            var p = await _db.PrivacyPolicies.AsNoTracking().Where(x => x.Status).OrderBy(x => x.Id).FirstOrDefaultAsync();
            Response.Headers.CacheControl = "public, max-age=60";
            return Ok(new { success = true, data = new { html = p == null ? null : Html(p.PolicyEn, p.PolicyBn), updated_at = p == null ? (long?)null : (p.UpdatedAt ?? p.CreatedAt) } });
        }

        // ------------------------------------------------------------------ contact
        /// GET api/public/company/contact
        [HttpGet("api/public/company/contact")]
        [EnableRateLimiting("public-read")]
        public async Task<IActionResult> Contact()
        {
            var p = await _db.ContactPages.AsNoTracking().Where(x => x.Status).OrderBy(x => x.Id).FirstOrDefaultAsync();
            var hours = await _db.SiteBlocks.AsNoTracking().Where(b => b.PageKey == "contact" && b.SectionKey == "hours" && b.Status).OrderBy(b => b.SerialNo).ToListAsync();
            Response.Headers.CacheControl = "public, max-age=60";
            return Ok(new
            {
                success = true,
                data = new
                {
                    page = p == null ? null : new
                    {
                        title = Pair(p.TitleEn, p.TitleBn),
                        address = Html(p.AddressEn, p.AddressBn),
                        phone = p.Phone,
                        email = p.Email,
                        map_url = p.MapUrl,
                    },
                    hours = hours.Select(h => new { label = Pair(h.TitleEn, h.TitleBn), value = Pair(h.BodyEn, h.BodyBn) }),
                }
            });
        }

        /// POST api/public/contact — the contact form; staff read it in Website management > Contact forms.
        [HttpPost("api/public/contact")]
        [EnableRateLimiting("public-submit")]
        [RequestSizeLimit(16 * 1024)]
        public async Task<IActionResult> Submit([FromBody] PublicContactRequest r)
        {
            if (!string.IsNullOrWhiteSpace(r.Website)) return Ok(new { success = true }); // bots fill the hidden field

            static string? Clip(string? s, int max) { s = s?.Trim(); return string.IsNullOrEmpty(s) ? null : (s.Length > max ? s[..max] : s); }
            var name = Clip(r.Name, 120);
            var phone = string.IsNullOrWhiteSpace(r.Phone) ? null : SubmissionText.NormalizeBdPhone(r.Phone);
            var email = Clip(r.Email, 200);
            var message = Clip(r.Message, 2000);
            if (name == null || name.Length < 2) return BadRequest(new { success = false, field = "name", message = "Please enter your name." });
            if (!string.IsNullOrWhiteSpace(r.Phone) && phone == null) return BadRequest(new { success = false, field = "phone", message = "Please enter a valid Bangladeshi mobile number." });
            if (email != null && !Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$")) return BadRequest(new { success = false, field = "email", message = "Please check the email address." });
            if (phone == null && email == null) return BadRequest(new { success = false, field = "phone", message = "Please give a phone number or an email so we can reply." });
            if (message == null || message.Length < 5) return BadRequest(new { success = false, field = "message", message = "Please write your message." });

            var since = DateTimeOffset.UtcNow.AddMinutes(-10).ToUnixTimeMilliseconds();
            if (await _db.ContactForms.AsNoTracking().AnyAsync(c => c.Name == name && c.Message == message && c.CreatedAt >= since)) return Ok(new { success = true });

            _db.ContactForms.Add(new ContactForm { Name = name, Phone = phone, Email = email, Subject = Clip(r.Subject, 200), Message = message, Status = true });
            await _db.SaveChangesAsync();
            return Ok(new { success = true });
        }
    }
}
