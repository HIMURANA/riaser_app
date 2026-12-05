using Microsoft.EntityFrameworkCore;
using ProBix.Entity.Auth;

namespace ProBix.Data.Seeders
{
    /// <summary>
    /// ONE-TIME regrouping of the Website sidebar so it matches the six menus of the public site header
    /// (Properties, Projects, Guides, Services, Blog, Company) plus one shared group "Home &amp; Setup".
    /// Gated on the group "website_projects" (never runs twice, never overwrites later admin changes), one transaction.
    ///   - moves every existing website screen into the group of the header menu it belongs to (rows are kept, so role permissions stay);
    ///   - adds one "... Texts" screen per group (Website Texts: every sentence of that group's pages) and one for the shared pages;
    ///   - removes the temporary group "Site Setup" (its screens move into "Home &amp; Setup");
    ///   - afterwards <see cref="GrantAsync"/> gives the administrator roles full access to all website screens, because only SEO Expert / QC Supervisor /
    ///     a few others could see them before (so the add / edit / delete buttons were missing for everybody else).
    /// A copy of the touched tables is kept in bak3_menus_20261020 / bak3_menu_permission_20261020 / bak3_menu_group_20261020.
    /// </summary>
    public class WebsiteGroupsSeeder
    {
        private const string MarkerGroupKey = "website_projects";

        private readonly AppDbContext _db;
        public WebsiteGroupsSeeder(AppDbContext db) => _db = db;

        private sealed record Grp(string Key, string Name, string Icon, int Serial);
        private sealed record Item(int Id, string Group, int Serial, string? Name = null, string? Icon = null, string? Route = null, string? Key = null);

        private static readonly Grp[] Groups =
        {
            new("website_management", "Website: Home & Setup", "pi pi-sliders-h", 12), // existing group 12
            new("website_properties", "Website: Properties", "pi pi-building", 13),
            new("website_projects", "Website: Projects", "pi pi-objects-column", 14),
            new("website_guides", "Website: Guides", "pi pi-book", 15),
            new("website_guides_services", "Website: Services", "pi pi-briefcase", 16), // existing key, renamed
            new("website_blog", "Website: Blog", "pi pi-file", 17),
            new("website_company", "Website: Company", "pi pi-users", 18),
        };

        private static readonly Item[] Items =
        {
            // Home & Setup (shared by every page)
            new(219, "website_management", 1), new(221, "website_management", 2), new(222, "website_management", 3), new(225, "website_management", 4),
            new(207, "website_management", 5), new(203, "website_management", 6), new(250, "website_management", 7), new(251, "website_management", 8), new(252, "website_management", 9),
            new(253, "website_management", 10, "Website Texts", "pi pi-language", "website-management/texts/all", "website_texts"),
            // Properties
            new(220, "website_properties", 1), new(223, "website_properties", 2), new(224, "website_properties", 3),
            new(254, "website_properties", 4, "Property Texts", "pi pi-language", "website-management/texts/properties", "website_texts_properties"),
            // Projects
            new(226, "website_projects", 1), new(227, "website_projects", 2),
            new(255, "website_projects", 3, "Project Texts", "pi pi-language", "website-management/texts/projects", "website_texts_projects"),
            // Guides
            new(205, "website_guides", 1), new(230, "website_guides", 2), new(231, "website_guides", 3), new(206, "website_guides", 4), new(232, "website_guides", 5), new(208, "website_guides", 6),
            new(256, "website_guides", 7, "Guide Texts", "pi pi-language", "website-management/texts/guides", "website_texts_guides"),
            // Services
            new(209, "website_guides_services", 1), new(233, "website_guides_services", 2), new(234, "website_guides_services", 3), new(235, "website_guides_services", 4), new(228, "website_guides_services", 5),
            new(257, "website_guides_services", 6, "Service Texts", "pi pi-language", "website-management/texts/services", "website_texts_services"),
            // Blog
            new(204, "website_blog", 1), new(236, "website_blog", 2), new(237, "website_blog", 3),
            new(258, "website_blog", 4, "Blog Texts", "pi pi-language", "website-management/texts/blog", "website_texts_blog"),
            // Company
            new(210, "website_company", 1), new(238, "website_company", 2), new(216, "website_company", 3), new(211, "website_company", 4), new(239, "website_company", 5),
            new(212, "website_company", 6), new(213, "website_company", 7), new(214, "website_company", 8), new(217, "website_company", 9),
            new(259, "website_company", 10, "Company Texts", "pi pi-language", "website-management/texts/company", "website_texts_company"),
        };

        /// Roles that run the website and get every website screen with read / write / delete / print.
        private static readonly string[] AdminRoleNames = { "Super Admin", "Admin", "Managing Director", "Software Developer", "SEO Expert" };

        /// <returns>(target, source) menu pairs whose permissions are copied, empty when nothing ran.</returns>
        public async Task<List<(int Target, int Source)>> MigrateAsync()
        {
            var plan = new List<(int Target, int Source)>();
            if (await _db.MenuGroups.AnyAsync(g => g.ContentKey == MarkerGroupKey) || await _db.Menus.AnyAsync(m => m.ContentKey == "website_texts")) return plan;
            if (!await _db.Menus.AnyAsync(m => m.Id == 219)) return plan; // a database without the website menus

            await using var tx = await _db.Database.BeginTransactionAsync();
            await _db.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID('bak3_menus_20261020') IS NULL SELECT * INTO bak3_menus_20261020 FROM menus;
IF OBJECT_ID('bak3_menu_permission_20261020') IS NULL SELECT * INTO bak3_menu_permission_20261020 FROM menu_permission;
IF OBJECT_ID('bak3_menu_group_20261020') IS NULL SELECT * INTO bak3_menu_group_20261020 FROM menu_group;");

            // groups
            await _db.Database.ExecuteSqlRawAsync("SET IDENTITY_INSERT dbo.menu_group ON");
            var groupIds = new Dictionary<string, int>();
            var nextGroupId = (await _db.MenuGroups.MaxAsync(g => (int?)g.Id) ?? 0) + 1;
            foreach (var g in Groups)
            {
                var existing = await _db.MenuGroups.FirstOrDefaultAsync(x => x.ContentKey == g.Key);
                if (existing == null)
                {
                    existing = new MenuGroup { Id = nextGroupId++, Name = g.Name, Icon = g.Icon, ContentKey = g.Key, SerialNo = g.Serial };
                    _db.MenuGroups.Add(existing);
                }
                else
                {
                    if (!await _db.MenuGroups.AnyAsync(x => x.Name == g.Name && x.Id != existing.Id)) existing.Name = g.Name;
                    existing.Icon = g.Icon;
                    existing.SerialNo = g.Serial;
                }
                groupIds[g.Key] = existing.Id;
            }
            await _db.SaveChangesAsync();
            await _db.Database.ExecuteSqlRawAsync("SET IDENTITY_INSERT dbo.menu_group OFF");

            // menus: move the existing ones, create the new "Texts" screens
            await _db.Database.ExecuteSqlRawAsync("SET IDENTITY_INSERT dbo.menus ON");
            var menus = await _db.Menus.ToListAsync();
            var names = menus.Select(m => m.Name!).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var keys = menus.Select(m => m.ContentKey!).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var used = menus.Select(m => m.Id).ToHashSet();
            foreach (var it in Items)
            {
                var menu = menus.FirstOrDefault(m => m.Id == it.Id);
                if (menu == null)
                {
                    if (it.Name == null) continue; // an existing screen this database does not have
                    if (names.Contains(it.Name) || keys.Contains(it.Key!)) continue;
                    var id = it.Id; while (used.Contains(id)) id++;
                    used.Add(id);
                    menu = new Menu { Id = id, Name = it.Name, ContentKey = it.Key, Route = it.Route, Icon = it.Icon, IsMenu = true, IsParent = true, ParentId = 0 };
                    _db.Menus.Add(menu);
                    menus.Add(menu);
                    plan.Add((id, 219));
                }
                menu.GroupId = groupIds[it.Group];
                menu.SerialNo = it.Serial;
            }
            await _db.SaveChangesAsync();
            await _db.Database.ExecuteSqlRawAsync("SET IDENTITY_INSERT dbo.menus OFF");

            // the temporary group of the previous step is empty now
            var site = await _db.MenuGroups.FirstOrDefaultAsync(g => g.ContentKey == "website_site");
            if (site != null && !await _db.Menus.AnyAsync(m => m.GroupId == site.Id))
            {
                _db.MenuGroups.Remove(site);
                await _db.SaveChangesAsync();
            }

            // the groups after the website ones (Payroll, Sales, Recruitment) keep their order, behind the seven website groups
            var websiteKeys = Groups.Select(g => g.Key).ToHashSet();
            foreach (var g in await _db.MenuGroups.Where(g => g.SerialNo >= 12 && !websiteKeys.Contains(g.ContentKey!)).ToListAsync()) g.SerialNo += 100;
            await _db.SaveChangesAsync();

            // unique group order, current order kept
            var order = 0;
            foreach (var g in await _db.MenuGroups.OrderBy(g => g.SerialNo).ThenBy(g => g.Id).ToListAsync()) g.SerialNo = ++order;
            await _db.SaveChangesAsync();

            await tx.CommitAsync();
            _ran = true;
            return plan;
        }

        private bool _ran;

        /// Full access to every website screen for the administrator roles (only raises access, never lowers it). Call after MenuPermissionSeeder.
        public async Task GrantAsync()
        {
            if (!_ran) return;
            var roles = await _db.Roles.Where(r => AdminRoleNames.Contains(r.Name)).ToListAsync();
            var menuIds = Items.Select(i => i.Id).ToList();
            var menus = await _db.Menus.Where(m => menuIds.Contains(m.Id) || m.ContentKey!.StartsWith("website_texts")).ToListAsync();
            var perms = await _db.MenuPermissions.Where(p => menus.Select(m => m.Id).Contains(p.MenuId) && roles.Select(r => r.Id).Contains(p.RoleId)).ToListAsync();
            foreach (var role in roles)
                foreach (var menu in menus)
                {
                    var p = perms.FirstOrDefault(x => x.MenuId == menu.Id && x.RoleId == role.Id);
                    if (p == null)
                    {
                        p = new MenuPermission { MenuId = menu.Id, RoleId = role.Id, Name = $"{menu.Name} - {role.Name}" };
                        _db.MenuPermissions.Add(p);
                        perms.Add(p);
                    }
                    p.IsRead = p.IsWrite = p.IsDelete = p.IsPrint = true;
                    p.UpdatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                }
            await _db.SaveChangesAsync();
        }
    }
}
