using Microsoft.EntityFrameworkCore;
using ProBix.Entity.Auth;

namespace ProBix.Data.Seeders
{
    /// <summary>
    /// ONE-TIME: the Website sidebar becomes ONE group "Website" with three levels, so the long flat list is easy to scan:
    ///   Website  >  the six header menus (+ Home &amp; Setup)  >  content groups (Area Guides, Interior, About Us ...)  >  screens.
    /// The levels are "folder" menu rows (content key folder_*, no route, no permissions of their own; shown when a child is) that the sidebar nests
    /// by <c>parent_id</c>. Also adds one "Banners" screen per menu, hides the three dead Employee Management links (Menu Management, Menu Group
    /// Management, Role Management: their screens never existed) and points "Role Permission" at the new screen.
    /// Gated on the folder "folder_website_home"; backups in bak4_*_20261021; rollback: probix/scripts/rollback-website-tree-20261021.sql.
    /// </summary>
    public class WebsiteTreeSeeder
    {
        private const string Marker = "folder_website_home";
        private static readonly string[] AdminRoleNames = { "Super Admin", "Admin", "Managing Director", "Software Developer", "SEO Expert" };
        private static readonly string[] OldGroupKeys = { "website_properties", "website_projects", "website_guides", "website_guides_services", "website_blog", "website_company", "website_site" };

        private readonly AppDbContext _db;
        private bool _ran;
        public WebsiteTreeSeeder(AppDbContext db) => _db = db;

        private sealed record Folder(int Id, string Name, string Key, string Icon, int Parent, int Serial);
        /// <param name="Rename">new menu name (names are unique, so a leaf cannot share the name of its folder)</param>
        private sealed record Leaf(int Id, int Parent, int Serial, string? Rename = null, string? Route = null, string? NewName = null, string? Icon = null, string? Key = null);

        private static readonly Folder[] Folders =
        {
            new(260, "Home & Setup", "folder_website_home", "pi pi-sliders-h", 0, 1),
            new(261, "Properties", "folder_website_properties", "pi pi-building", 0, 2),
            new(262, "Projects", "folder_website_projects", "pi pi-objects-column", 0, 3),
            new(263, "Guides", "folder_website_guides", "pi pi-book", 0, 4),
            new(264, "Services", "folder_website_services", "pi pi-briefcase", 0, 5),
            new(265, "Blog", "folder_website_blog", "pi pi-file", 0, 6),
            new(266, "Company", "folder_website_company", "pi pi-users", 0, 7),
            new(267, "Home page", "folder_website_home_page", "pi pi-home", 260, 1),
            new(268, "Whole site", "folder_website_whole_site", "pi pi-globe", 260, 2),
            new(269, "Area Guides", "folder_website_area_guides", "pi pi-map-marker", 263, 1),
            new(275, "Property Guides", "folder_website_property_guides", "pi pi-book", 263, 2),
            new(276, "Interior", "folder_website_interior", "pi pi-home", 264, 1),
            new(277, "About Us", "folder_website_about", "pi pi-info-circle", 266, 1),
            new(278, "Career & Contact", "folder_website_career_contact", "pi pi-envelope", 266, 2),
        };

        private static readonly Leaf[] Leaves =
        {
            // Home & Setup > Home page
            new(219, 267, 1), new(221, 267, 2), new(222, 267, 3), new(225, 267, 4), new(207, 267, 5), new(203, 267, 6),
            // Home & Setup > Whole site
            new(250, 268, 1), new(251, 268, 2), new(252, 268, 3), new(253, 268, 4),
            // Properties
            new(220, 261, 1, NewName: "Property Banners", Route: "website-management/banners/properties", Icon: "pi pi-images"), new(223, 261, 2), new(224, 261, 3), new(254, 261, 4),
            // Projects
            new(226, 262, 1, NewName: "Project List"), new(227, 262, 2),
            new(270, 262, 3, NewName: "Project Banner", Route: "website-management/banners/projects", Icon: "pi pi-images", Key: "page_banners_projects"),
            new(255, 262, 4),
            // Guides
            new(205, 269, 1, NewName: "Area Guide List"), new(230, 269, 2), new(231, 269, 3),
            new(206, 275, 1, NewName: "Property Guide List"), new(232, 275, 2),
            new(208, 263, 3),
            new(271, 263, 4, NewName: "Guide Banners", Route: "website-management/banners/guides", Icon: "pi pi-images", Key: "page_banners_guides"),
            new(256, 263, 5),
            // Services
            new(209, 276, 1), new(233, 276, 2), new(234, 276, 3), new(235, 276, 4),
            new(228, 264, 2),
            new(272, 264, 3, NewName: "Service Banners", Route: "website-management/banners/services", Icon: "pi pi-images", Key: "page_banners_services"),
            new(257, 264, 4),
            // Blog
            new(204, 265, 1), new(236, 265, 2), new(237, 265, 3),
            new(273, 265, 4, NewName: "Blog Banner", Route: "website-management/banners/blog", Icon: "pi pi-images", Key: "page_banners_blog"),
            new(258, 265, 5),
            // Company
            new(210, 277, 1, NewName: "About Us Page"), new(238, 277, 2), new(216, 277, 3), new(211, 277, 4), new(239, 277, 5),
            new(212, 278, 1, NewName: "Career Intro"), new(213, 278, 2), new(214, 278, 3),
            new(217, 266, 3),
            new(274, 266, 4, NewName: "Company Banners", Route: "website-management/banners/company", Icon: "pi pi-images", Key: "page_banners_company"),
            new(259, 266, 5),
        };

        public async Task<List<(int Target, int Source)>> MigrateAsync()
        {
            var plan = new List<(int Target, int Source)>();
            if (await _db.Menus.AnyAsync(m => m.ContentKey == Marker)) return plan;
            if (!await _db.Menus.AnyAsync(m => m.ContentKey == "website_texts")) return plan; // the website menus are not there (yet)

            await using var tx = await _db.Database.BeginTransactionAsync();
            await _db.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID('bak4_menus_20261021') IS NULL SELECT * INTO bak4_menus_20261021 FROM menus;
IF OBJECT_ID('bak4_menu_permission_20261021') IS NULL SELECT * INTO bak4_menu_permission_20261021 FROM menu_permission;
IF OBJECT_ID('bak4_menu_group_20261021') IS NULL SELECT * INTO bak4_menu_group_20261021 FROM menu_group;");

            // one group "Website"
            var group = await _db.MenuGroups.FirstAsync(g => g.ContentKey == "website_management");
            group.Name = "Website";
            group.Icon = "pi pi-globe";

            await _db.Database.ExecuteSqlRawAsync("SET IDENTITY_INSERT dbo.menus ON");
            var menus = await _db.Menus.ToListAsync();
            var names = menus.Select(m => m.Name!).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var keys = menus.Select(m => m.ContentKey!).ToHashSet(StringComparer.OrdinalIgnoreCase);

            // renames first: a screen cannot keep the name its folder needs (menu names are unique)
            foreach (var l in Leaves.Where(l => l.NewName != null))
            {
                var m = menus.FirstOrDefault(x => x.Id == l.Id);
                if (m == null || names.Contains(l.NewName!)) continue;
                names.Remove(m.Name ?? "");
                m.Name = l.NewName;
                names.Add(l.NewName!);
                if (l.Route != null) m.Route = l.Route;
                if (l.Icon != null) m.Icon = l.Icon;
            }
            await _db.SaveChangesAsync();

            foreach (var f in Folders)
            {
                if (names.Contains(f.Name) || keys.Contains(f.Key)) continue;
                var m = new Menu { Id = f.Id, Name = f.Name, ContentKey = f.Key, Icon = f.Icon, Route = null, IsMenu = true, IsParent = true, ParentId = f.Parent, GroupId = group.Id, SerialNo = f.Serial };
                _db.Menus.Add(m);
                menus.Add(m);
                names.Add(f.Name);
                keys.Add(f.Key);
            }
            foreach (var l in Leaves)
            {
                var m = menus.FirstOrDefault(x => x.Id == l.Id);
                if (m == null)
                {
                    if (l.NewName == null || names.Contains(l.NewName) || (l.Key != null && keys.Contains(l.Key))) continue;
                    m = new Menu { Id = l.Id, Name = l.NewName, ContentKey = l.Key, Icon = l.Icon, Route = l.Route, IsMenu = true, IsParent = true };
                    _db.Menus.Add(m);
                    menus.Add(m);
                    names.Add(l.NewName);
                    plan.Add((l.Id, 219));
                }
                m.GroupId = group.Id;
                m.ParentId = l.Parent;
                m.SerialNo = l.Serial;
                m.IsMenu = true;
            }
            await _db.SaveChangesAsync();
            await _db.Database.ExecuteSqlRawAsync("SET IDENTITY_INSERT dbo.menus OFF");

            // the dead Employee Management links; Role Permission opens the new screen
            foreach (var dead in menus.Where(m => m.Id is 121 or 122 or 123)) dead.IsMenu = false;
            var rolePermission = menus.FirstOrDefault(m => m.Id == 120);
            if (rolePermission != null) { rolePermission.Route = "administrator/permission"; rolePermission.Name = "Role Permission"; }
            await _db.SaveChangesAsync();

            // the old website groups are empty now
            foreach (var key in OldGroupKeys)
            {
                var g = await _db.MenuGroups.FirstOrDefaultAsync(x => x.ContentKey == key);
                if (g != null && !await _db.Menus.AnyAsync(m => m.GroupId == g.Id)) _db.MenuGroups.Remove(g);
            }
            await _db.SaveChangesAsync();

            // the groups after the website one keep their order, behind it
            foreach (var g in await _db.MenuGroups.Where(g => g.SerialNo >= 12 && g.ContentKey != "website_management").ToListAsync()) g.SerialNo += 100;
            await _db.SaveChangesAsync();
            var order = 0;
            foreach (var g in await _db.MenuGroups.OrderBy(g => g.SerialNo).ThenBy(g => g.Id).ToListAsync()) g.SerialNo = ++order;
            await _db.SaveChangesAsync();

            await tx.CommitAsync();
            _ran = true;
            return plan;
        }

        /// Full access to the new banner screens for the administrator roles. Call after MenuPermissionSeeder.
        public async Task GrantAsync()
        {
            if (!_ran) return;
            var roles = await _db.Roles.Where(r => AdminRoleNames.Contains(r.Name)).ToListAsync();
            var ids = Leaves.Where(l => l.Key != null).Select(l => l.Id).ToList();
            var menus = await _db.Menus.Where(m => ids.Contains(m.Id)).ToListAsync();
            var perms = await _db.MenuPermissions.Where(p => ids.Contains(p.MenuId)).ToListAsync();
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
            // the roles that run the system manage permissions (the screen did not exist before, nobody could change a role's access without the database)
            var rp = await _db.Menus.FirstOrDefaultAsync(m => m.ContentKey == "role_permission");
            if (rp != null)
                foreach (var role in roles.Where(r => r.Name == "Super Admin" || r.Name == "Software Developer"))
                {
                    var p = await _db.MenuPermissions.FirstOrDefaultAsync(x => x.MenuId == rp.Id && x.RoleId == role.Id);
                    if (p == null) { p = new MenuPermission { MenuId = rp.Id, RoleId = role.Id, Name = $"{rp.Name} - {role.Name}" }; _db.MenuPermissions.Add(p); }
                    p.IsRead = p.IsWrite = true;
                    p.UpdatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                }
            await _db.SaveChangesAsync();
        }
    }
}
