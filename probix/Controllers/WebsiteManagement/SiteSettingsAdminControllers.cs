using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Website;
using ProBix.Service;

namespace ProBix.Controllers.WebsiteManagement
{
    /// Company details, navigation and per-page SEO / banner texts of the public website (admin side; the public read API is PublicSiteController).
    [Microsoft.AspNetCore.Mvc.Route("api/site-settings")]
    public class SiteSettingsAdminController : CmsCrudController<SiteSettings>
    {
        public SiteSettingsAdminController(AppDbContext db, IMenuPermissionChecker p) : base(db, p) { }
        protected override string ContentKey => "site_settings";
        protected override bool Singleton => true;

        protected override Task<string?> BeforeSaveAsync(SiteSettings e, bool isNew)
        {
            e.AdvisorPhone = Digits(e.AdvisorPhone);
            e.WhatsappNumber = Digits(e.WhatsappNumber);
            foreach (var (name, raw) in new[] { ("Phone numbers", e.PhonesJson), ("Social links", e.SocialsJson), ("Opening hours", e.HoursJson) })
                if (!string.IsNullOrWhiteSpace(raw))
                {
                    try { System.Text.Json.JsonDocument.Parse(raw); } catch { return Task.FromResult<string?>($"{name} list is not valid."); }
                }
            return Task.FromResult<string?>(null);
        }

        private static string? Digits(string? v) { var d = new string((v ?? "").Where(char.IsDigit).ToArray()); return d.Length == 0 ? null : d; }
    }

    [Microsoft.AspNetCore.Mvc.Route("api/nav-items")]
    public class NavItemAdminController : CmsCrudController<NavItem>
    {
        private readonly AppDbContext _db;
        public NavItemAdminController(AppDbContext db, IMenuPermissionChecker p) : base(db, p) { _db = db; }
        protected override string ContentKey => "navigation";
        protected override IQueryable<NavItem> Order(IQueryable<NavItem> q) => q.OrderBy(x => x.Location).ThenBy(x => x.ParentId).ThenBy(x => x.SerialNo).ThenBy(x => x.Id);

        protected override async Task<string?> BeforeSaveAsync(NavItem e, bool isNew)
        {
            e.Location = (e.Location ?? "").Trim().ToLowerInvariant();
            if (e.Location != NavItem.Header && e.Location != NavItem.Footer) return "Menu must be header or footer.";
            if (string.IsNullOrWhiteSpace(e.LabelEn)) return "English label is required.";
            e.Href = string.IsNullOrWhiteSpace(e.Href) ? null : e.Href.Trim();
            if (e.Href != null && !(e.Href.StartsWith('/') || e.Href.StartsWith("https://") || e.Href.StartsWith("http://") || e.Href.StartsWith("tel:") || e.Href.StartsWith("mailto:")))
                return "A link must start with / or https://";
            if (e.ParentId is int pid)
            {
                if (e.Id != 0 && pid == e.Id) return "An item cannot be its own parent.";
                var parent = await _db.NavItems.AsNoTracking().FirstOrDefaultAsync(x => x.Id == pid);
                if (parent == null) return "Parent item not found.";
                if (parent.Location != e.Location) return "The parent is in the other menu.";
                int depth = 1; var cur = parent;
                while (cur.ParentId is int up)
                {
                    if (up == e.Id) return "That would make a loop.";
                    depth++;
                    cur = await _db.NavItems.AsNoTracking().FirstAsync(x => x.Id == up);
                }
                if (depth >= 3) return "A menu can have at most three levels.";
            }
            return null;
        }

        protected override async Task<string?> BeforeDeleteAsync(NavItem e)
        {
            // remove the whole branch below the item
            var all = await _db.NavItems.Where(x => x.Location == e.Location).ToListAsync();
            var frontier = new List<int> { e.Id };
            while (frontier.Count > 0)
            {
                var kids = all.Where(x => x.ParentId != null && frontier.Contains(x.ParentId.Value)).ToList();
                _db.NavItems.RemoveRange(kids);
                frontier = kids.Select(k => k.Id).ToList();
            }
            return null;
        }
    }

    [Microsoft.AspNetCore.Mvc.Route("api/page-meta")]
    public class PageMetaAdminController : CmsCrudController<PageMeta>
    {
        private readonly AppDbContext _db;
        public PageMetaAdminController(AppDbContext db, IMenuPermissionChecker p) : base(db, p) { _db = db; }
        protected override string ContentKey => "page_meta";
        protected override IQueryable<PageMeta> Order(IQueryable<PageMeta> q) => q.OrderBy(x => x.Id);
        protected override async Task<string?> BeforeSaveAsync(PageMeta e, bool isNew)
        {
            e.PageKey = (e.PageKey ?? "").Trim().ToLowerInvariant();
            if (e.PageKey.Length == 0) return "Page is required.";
            if (await _db.PageMetas.AnyAsync(x => x.PageKey == e.PageKey && x.Id != e.Id)) return "This page already has its texts: edit that row instead.";
            return null;
        }
    }
}
