using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ProBix.Entity.Website;

namespace ProBix.Data.Seeders
{
    /// Starting values for Site settings, Navigation and Page texts, taken from what the website showed before these became editable
    /// (SeedFiles/site-defaults.json, built by tools/site-defaults/export.mjs). Idempotent: settings and each menu are seeded only while
    /// their table / menu is empty, a page row only while that page has none; it never overwrites staff edits.
    public class SiteDefaultsSeeder
    {
        private readonly AppDbContext _db;
        public SiteDefaultsSeeder(AppDbContext db) => _db = db;

        private static string? FilePath()
        {
            foreach (var dir in new[] { Path.Combine(AppContext.BaseDirectory, "Data", "Seeders", "SeedFiles"), Path.Combine(Directory.GetCurrentDirectory(), "Data", "Seeders", "SeedFiles") })
            {
                var p = Path.Combine(dir, "site-defaults.json");
                if (File.Exists(p)) return p;
            }
            return null;
        }

        private static string? Str(JsonElement e, string name) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
        private static string? Nz(string? s) => string.IsNullOrWhiteSpace(s) ? null : s;
        private static string? En(JsonElement e, string name) => e.TryGetProperty(name, out var p) ? Nz(Str(p, "en")) : null;
        private static string? Bn(JsonElement e, string name) => e.TryGetProperty(name, out var p) ? Nz(Str(p, "bn")) : null;

        public async Task SeedAsync()
        {
            var path = FilePath();
            if (path == null) return;
            using var doc = JsonDocument.Parse(await File.ReadAllTextAsync(path));
            var root = doc.RootElement;
            var by = await _db.Users.AsNoTracking().Where(u => u.IsSuper == true).Select(u => u.Id).FirstOrDefaultAsync();

            if (!await _db.SiteSettings.AnyAsync() && root.TryGetProperty("settings", out var s))
            {
                _db.SiteSettings.Add(new SiteSettings
                {
                    CreatedBy = by,
                    CompanyNameEn = En(s, "company_name"), CompanyNameBn = Bn(s, "company_name"),
                    FooterAboutEn = En(s, "footer_about"), FooterAboutBn = Bn(s, "footer_about"),
                    FooterTaglineEn = En(s, "footer_tagline"), FooterTaglineBn = Bn(s, "footer_tagline"),
                    AddressEn = En(s, "address"), AddressBn = Bn(s, "address"),
                    AdvisorPhone = Str(s, "advisor_phone"),
                    PhonesJson = s.TryGetProperty("phones", out var ph) ? ph.GetRawText() : null,
                    SocialsJson = s.TryGetProperty("socials", out var so) ? so.GetRawText() : null,
                });
            }

            foreach (var (loc, prop) in new[] { (NavItem.Header, "header"), (NavItem.Footer, "footer") })
            {
                if (await _db.NavItems.AnyAsync(x => x.Location == loc) || !root.TryGetProperty(prop, out var items)) continue;
                var serial = 0;
                foreach (var top in items.EnumerateArray()) await AddNavAsync(by, loc, null, top, ++serial);
            }

            if (root.TryGetProperty("pages", out var pages))
            {
                var have = (await _db.PageMetas.AsNoTracking().Select(x => x.PageKey).ToListAsync()).ToHashSet();
                foreach (var p in pages.EnumerateArray())
                {
                    var key = Str(p, "page_key");
                    if (key == null || have.Contains(key)) continue;
                    _db.PageMetas.Add(new PageMeta
                    {
                        CreatedBy = by, PageKey = key,
                        SeoTitleEn = En(p, "seo_title"), SeoTitleBn = Bn(p, "seo_title"),
                        SeoDescriptionEn = En(p, "seo_description"), SeoDescriptionBn = Bn(p, "seo_description"),
                        EyebrowEn = En(p, "eyebrow"), EyebrowBn = Bn(p, "eyebrow"),
                        TitleEn = En(p, "title"), TitleBn = Bn(p, "title"),
                        SubtitleEn = En(p, "subtitle"), SubtitleBn = Bn(p, "subtitle"),
                    });
                }
            }
            if (root.TryGetProperty("add_property_how", out var how) && !await _db.SiteSections.AnyAsync(x => x.PageKey == "add-property" && x.SectionKey == "how"))
            {
                _db.SiteSections.Add(new SiteSection { CreatedBy = by, PageKey = "add-property", SectionKey = "how", SerialNo = 10, Enabled = true, TitleEn = En(how, "title"), TitleBn = Bn(how, "title") });
                var n = 0;
                foreach (var step in how.GetProperty("steps").EnumerateArray())
                    _db.SiteBlocks.Add(new SiteBlock { CreatedBy = by, PageKey = "add-property", SectionKey = "how", SerialNo = ++n, Status = true, TitleEn = Nz(Str(step, "en")), TitleBn = Nz(Str(step, "bn")) });
            }
            await _db.SaveChangesAsync();
        }

        private async Task AddNavAsync(int by, string location, int? parentId, JsonElement node, int serial)
        {
            var item = new NavItem
            {
                CreatedBy = by, Location = location, ParentId = parentId, SerialNo = serial, Status = true,
                LabelEn = En(node, "label") ?? "", LabelBn = Bn(node, "label"),
                DescriptionEn = En(node, "description"), DescriptionBn = Bn(node, "description"),
                Href = Nz(Str(node, "href")), Icon = Nz(Str(node, "icon")),
            };
            _db.NavItems.Add(item);
            await _db.SaveChangesAsync(); // the id is needed for the children
            if (!node.TryGetProperty("children", out var kids)) return;
            var n = 0;
            foreach (var k in kids.EnumerateArray()) await AddNavAsync(by, location, item.Id, k, ++n);
        }
    }
}
