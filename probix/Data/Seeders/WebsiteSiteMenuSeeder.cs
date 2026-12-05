using Microsoft.EntityFrameworkCore;
using ProBix.Entity.Auth;

namespace ProBix.Data.Seeders
{
    /// <summary>
    /// ONE-TIME follow-up of <see cref="WebsiteMenuSeeder"/> (gated on the group "website_site"; never runs twice, never overwrites later admin changes):
    ///   1. adds the group "Website: Site Setup" with the three screens that make the shared parts of the public site editable:
    ///      Site Settings (footer, phones, social links, advisor line), Navigation (header + footer menus), Page Texts (SEO + banner text per page);
    ///   2. removes the "Old Site (legacy)" group and its 15 screens (banners, how-it-works, loan pages, old forms, old jobs, CV bank, SMS). The public site
    ///      stopped reading them, their tables are empty, and newer screens replace them (Recruitment, Service Requests, Public Submissions, Home hero / Content blocks);
    ///   3. gives the sidebar groups a unique order (several groups shared the same serial number, so their order was arbitrary).
    /// A copy of the touched menu rows is kept in bak2_menus_20261019 / bak2_menu_permission_20261019 / bak2_menu_group_20261019.
    /// </summary>
    public class WebsiteSiteMenuSeeder
    {
        private const string MarkerGroupKey = "website_site";
        private static readonly int[] LegacyMenuIds = { 200, 201, 202, 215, 218, 240, 241, 242, 243, 244, 245, 246, 247, 248, 249 };

        private readonly AppDbContext _db;
        public WebsiteSiteMenuSeeder(AppDbContext db) => _db = db;

        private sealed record Spec(int Id, int Serial, string Name, string Icon, string Route, string Key);

        private static readonly Spec[] Specs =
        {
            new(250, 1, "Site Settings", "pi pi-cog", "website-management/site-settings", "site_settings"),
            new(251, 2, "Navigation", "pi pi-sitemap", "website-management/navigation", "navigation"),
            new(252, 3, "Page Texts", "pi pi-file-edit", "website-management/page-texts", "page_meta"),
        };

        public async Task<List<(int Target, int Source)>> MigrateAsync()
        {
            var plan = new List<(int Target, int Source)>();
            if (await _db.MenuGroups.AnyAsync(g => g.ContentKey == MarkerGroupKey) || await _db.Menus.AnyAsync(m => m.ContentKey == "site_settings")) return plan;
            // needs the Home Hero row of the first re-organisation (permissions are copied from it)
            if (!await _db.Menus.AnyAsync(m => m.Id == 219)) return plan;

            await using var tx = await _db.Database.BeginTransactionAsync();

            // backup (only once)
            await _db.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID('bak2_menus_20261019') IS NULL SELECT * INTO bak2_menus_20261019 FROM menus;
IF OBJECT_ID('bak2_menu_permission_20261019') IS NULL SELECT * INTO bak2_menu_permission_20261019 FROM menu_permission;
IF OBJECT_ID('bak2_menu_group_20261019') IS NULL SELECT * INTO bak2_menu_group_20261019 FROM menu_group;");

            // 2. legacy group out
            var legacyIds = string.Join(",", LegacyMenuIds);
            await _db.Database.ExecuteSqlRawAsync($"DELETE FROM menu_permission WHERE menu_id IN ({legacyIds}); DELETE FROM menus WHERE Id IN ({legacyIds});");
            var legacyGroup = await _db.MenuGroups.FirstOrDefaultAsync(g => g.ContentKey == "website_legacy");
            if (legacyGroup != null && !await _db.Menus.AnyAsync(m => m.GroupId == legacyGroup.Id))
            {
                _db.MenuGroups.Remove(legacyGroup);
                await _db.SaveChangesAsync();
            }

            // 1. new group + screens
            await _db.Database.ExecuteSqlRawAsync("SET IDENTITY_INSERT dbo.menu_group ON");
            var group = new MenuGroup { Id = (await _db.MenuGroups.MaxAsync(g => (int?)g.Id) ?? 0) + 1, Name = "Website: Site Setup", Icon = "pi pi-sliders-h", ContentKey = MarkerGroupKey, SerialNo = 11 };
            _db.MenuGroups.Add(group);
            await _db.SaveChangesAsync();
            await _db.Database.ExecuteSqlRawAsync("SET IDENTITY_INSERT dbo.menu_group OFF");

            await _db.Database.ExecuteSqlRawAsync("SET IDENTITY_INSERT dbo.menus ON");
            var names = (await _db.Menus.Select(m => m.Name!).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var keys = (await _db.Menus.Select(m => m.ContentKey!).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var used = (await _db.Menus.Select(m => m.Id).ToListAsync()).ToHashSet();
            foreach (var s in Specs)
            {
                if (keys.Contains(s.Key) || names.Contains(s.Name)) continue; // already created by hand
                var id = s.Id; while (used.Contains(id)) id++;
                used.Add(id);
                _db.Menus.Add(new Menu { Id = id, Name = s.Name, ContentKey = s.Key, Route = s.Route, Icon = s.Icon, SerialNo = s.Serial, GroupId = group.Id, IsMenu = true, IsParent = true, ParentId = 0 });
                plan.Add((id, 219));
            }
            await _db.SaveChangesAsync();
            await _db.Database.ExecuteSqlRawAsync("SET IDENTITY_INSERT dbo.menus OFF");

            // 3. unique group order (keeps the current order; ties broken by id)
            var order = 0;
            foreach (var g in await _db.MenuGroups.OrderBy(g => g.SerialNo).ThenBy(g => g.Id).ToListAsync())
                g.SerialNo = ++order;
            await _db.SaveChangesAsync();

            await tx.CommitAsync();
            return plan;
        }
    }
}
