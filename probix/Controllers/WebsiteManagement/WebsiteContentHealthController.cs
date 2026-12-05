using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Service;
using ProBix.Service.Access;

namespace ProBix.Controllers.WebsiteManagement
{
    /// Read-only health check of the website content: rows the public site can no longer show (keys that are not in
    /// PublicContentRegistry), rows that collide with each other, singleton tables that grew a second row, and content
    /// that exists in one language only. It never changes or deletes anything: it only tells staff what to fix by hand.
    [ApiController]
    [Authorize]
    [Route("api/website-content-health")]
    public sealed class WebsiteContentHealthController : ControllerBase
    {
        /// The screen is reachable from any Website Management menu, so any of those keys grants a read.
        private static readonly string[] Keys = { "site_sections", "site_blocks", "page_meta", "website_texts", "page_banners", "site_settings" };

        private readonly AppDbContext _db;
        private readonly IMenuPermissionChecker _permissions;

        public WebsiteContentHealthController(AppDbContext db, IMenuPermissionChecker permissions)
        {
            _db = db;
            _permissions = permissions;
        }

        private sealed record Issue(string Severity, string Area, string What, string Fix);

        /// GET api/website-content-health
        [HttpGet]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Get()
        {
            var allowed = false;
            foreach (var key in Keys) if (await _permissions.HasAsync(User, key, EPermissionType.Read)) { allowed = true; break; }
            if (!allowed) return StatusCode(403, new { success = false, message = "You don't have permission to view this." });

            var issues = new List<Issue>();

            // ── Page sections ──────────────────────────────────────────────────────────────────────────────────────
            var sections = await _db.SiteSections.AsNoTracking()
                .Select(x => new { x.Id, x.PageKey, x.SectionKey, x.SerialNo, x.TitleEn, x.TitleBn }).ToListAsync();

            foreach (var s in sections)
            {
                var where = $"{s.PageKey}/{s.SectionKey}";
                if (!PublicContentRegistry.IsPage(s.PageKey))
                    issues.Add(new Issue("error", "Page sections", $"\"{where}\" is on a page the website does not have.", "Delete this row, or move it to one of the listed pages."));
                else if (!PublicContentRegistry.IsSection(s.PageKey, s.SectionKey))
                    issues.Add(new Issue("error", "Page sections", $"\"{where}\" is not a section the website reads, so nothing you type here is shown.", "Change Section to one of the choices in the dropdown, or delete the row."));
                if (string.IsNullOrWhiteSpace(s.TitleEn) != string.IsNullOrWhiteSpace(s.TitleBn))
                    issues.Add(new Issue("warning", "Page sections", $"\"{where}\" has a heading in one language only.", "Fill in both English and Bengali, or clear both to use the built-in heading."));
            }

            foreach (var g in sections.GroupBy(x => $"{x.PageKey}/{x.SectionKey}").Where(g => g.Count() > 1))
                issues.Add(new Issue("error", "Page sections", $"\"{g.Key}\" exists {g.Count()} times (rows {string.Join(", ", g.Select(x => x.Id))}).", "Keep one row and delete the others: the website uses only one of them."));

            // ── Content blocks ─────────────────────────────────────────────────────────────────────────────────────
            var blocks = await _db.SiteBlocks.AsNoTracking()
                .Select(x => new { x.Id, x.PageKey, x.SectionKey, x.SerialNo, x.TitleEn, x.TitleBn }).ToListAsync();

            foreach (var b in blocks)
            {
                var where = $"{b.PageKey}/{b.SectionKey}";
                if (!PublicContentRegistry.IsPage(b.PageKey) || !PublicContentRegistry.IsBlockSection(b.PageKey, b.SectionKey))
                    issues.Add(new Issue("error", "Content blocks", $"Block {b.Id} is in \"{where}\", which the website does not show.", "Move it to a section offered in the dropdown, or delete it."));
                if (string.IsNullOrWhiteSpace(b.TitleEn) != string.IsNullOrWhiteSpace(b.TitleBn))
                    issues.Add(new Issue("warning", "Content blocks", $"Block {b.Id} in \"{where}\" has a title in one language only.", "Fill in both English and Bengali."));
            }

            foreach (var g in blocks.GroupBy(x => $"{x.PageKey}/{x.SectionKey}#{x.SerialNo}").Where(g => g.Count() > 1))
                issues.Add(new Issue("warning", "Content blocks", $"Order number is used {g.Count()} times in the same section (rows {string.Join(", ", g.Select(x => x.Id))}).", "Give each block its own order number so the website order is predictable."));

            // ── Page texts (SEO) ───────────────────────────────────────────────────────────────────────────────────
            var metas = await _db.PageMetas.AsNoTracking().Select(x => new { x.Id, x.PageKey }).ToListAsync();
            foreach (var m in metas.Where(m => !PublicContentRegistry.IsPage(m.PageKey)))
                issues.Add(new Issue("warning", "Page texts", $"\"{m.PageKey}\" is not a page of the website.", "Delete this row: no page reads it."));
            foreach (var g in metas.GroupBy(x => x.PageKey).Where(g => g.Count() > 1))
                issues.Add(new Issue("error", "Page texts", $"\"{g.Key}\" exists {g.Count()} times (rows {string.Join(", ", g.Select(x => x.Id))}).", "Keep one row and delete the others."));

            // ── Single-record screens ──────────────────────────────────────────────────────────────────────────────
            var settingsCount = await _db.SiteSettings.CountAsync();
            if (settingsCount > 1) issues.Add(new Issue("error", "Site settings", $"There are {settingsCount} site-settings rows.", "Only the first row is used; ask a developer to remove the extras."));
            var careerCount = await _db.CareerPages.CountAsync();
            if (careerCount > 1) issues.Add(new Issue("error", "Career intro", $"There are {careerCount} career-intro rows.", "Only the first row is used; keep one and delete the others."));
            var heroCount = await _db.HeroSettings.CountAsync(x => x.PageKey == "home");
            if (heroCount > 1) issues.Add(new Issue("error", "Page banners", $"The home banner is saved {heroCount} times.", "Keep one row and delete the others."));

            // ── Banners ────────────────────────────────────────────────────────────────────────────────────────────
            foreach (var g in (await _db.HeroSettings.AsNoTracking().Select(x => new { x.Id, x.PageKey }).ToListAsync())
                     .GroupBy(x => x.PageKey).Where(g => g.Count() > 1 && g.Key != "home"))
                issues.Add(new Issue("error", "Page banners", $"The \"{g.Key}\" banner is saved {g.Count()} times (rows {string.Join(", ", g.Select(x => x.Id))}).", "Keep one row and delete the others."));

            // ── Website texts ──────────────────────────────────────────────────────────────────────────────────────
            foreach (var o in await _db.TextOverrides.AsNoTracking()
                         .Where(x => (x.ValueEn == null || x.ValueEn == "") != (x.ValueBn == null || x.ValueBn == ""))
                         .Select(x => new { x.Namespace, x.TextKey }).Take(50).ToListAsync())
                issues.Add(new Issue("warning", "Website texts", $"\"{o.Namespace}.{o.TextKey}\" is replaced in one language only.", "Type the other language too, or clear both to go back to the built-in text."));

            var summary = new
            {
                errors = issues.Count(x => x.Severity == "error"),
                warnings = issues.Count(x => x.Severity == "warning"),
                sections = sections.Count,
                blocks = blocks.Count,
                pages = PublicContentRegistry.All.Count
            };
            return Ok(new { success = true, data = new { summary, issues } });
        }
    }
}
