using Microsoft.EntityFrameworkCore;
using ProBix.Entity.Auth;

namespace ProBix.Data.Seeders
{
    /// Ensures the SEO Expert role can manage every currently registered Website Management screen.
    /// This is intentionally idempotent and runs on every startup so newly-added website screens are covered.
    public sealed class WebsitePermissionSeeder
    {
        private readonly AppDbContext _db;
        public WebsitePermissionSeeder(AppDbContext db) => _db = db;

        public async Task GrantSeoExpertAsync()
        {
            var seoRoles = await _db.Roles
                .Where(r => r.Name == "SEO Expert")
                .Select(r => r.Id)
                .ToListAsync();
            if (seoRoles.Count == 0) return;

            var websiteGroupIds = await _db.MenuGroups
                .Where(g => g.ContentKey != null && (g.ContentKey == "website_management" || g.ContentKey.StartsWith("website_")))
                .Select(g => g.Id)
                .ToListAsync();

            var menus = await _db.Menus
                .Where(m => websiteGroupIds.Contains(m.GroupId)
                    || (m.Route != null && m.Route.StartsWith("website-management/"))
                    || (m.ContentKey != null && (m.ContentKey.StartsWith("website_") || m.ContentKey.StartsWith("page_banners") || m.ContentKey == "home_hero" || m.ContentKey == "listing_banner" || m.ContentKey == "site_sections" || m.ContentKey == "site_blocks")))
                .ToListAsync();
            if (menus.Count == 0) return;

            var menuIds = menus.Select(m => m.Id).ToList();
            var permissions = await _db.MenuPermissions
                .Where(p => menuIds.Contains(p.MenuId) && seoRoles.Contains(p.RoleId))
                .ToListAsync();

            foreach (var roleId in seoRoles)
            foreach (var menu in menus)
            {
                var permission = permissions.FirstOrDefault(p => p.MenuId == menu.Id && p.RoleId == roleId);
                if (permission == null)
                {
                    permission = new MenuPermission
                    {
                        MenuId = menu.Id,
                        RoleId = roleId,
                        Name = $"{menu.Name} - SEO Expert"
                    };
                    _db.MenuPermissions.Add(permission);
                    permissions.Add(permission);
                }

                permission.IsRead = true;
                permission.IsWrite = true;
                permission.IsDelete = true;
                permission.IsPrint = true;
                permission.UpdatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            }

            await _db.SaveChangesAsync();
        }
    }
}
