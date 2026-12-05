using Microsoft.EntityFrameworkCore;
using ProBix.Entity.Auth;

namespace ProBix.Data.Seeders
{
    /// ONE-TIME: adds the "Content Health" screen (read-only report of stale, duplicate and one-language website rows) under
    /// Website > Home & Setup, and gives the administrator roles read access to it. Gated on the menu key "website_content_health".
    public class WebsiteHealthMenuSeeder
    {
        private const string MenuKey = "website_content_health";
        private static readonly string[] AdminRoleNames = { "Super Admin", "Admin", "Managing Director", "Software Developer", "SEO Expert" };
        private readonly AppDbContext _db;
        private bool _ran;
        public WebsiteHealthMenuSeeder(AppDbContext db) => _db = db;

        public async Task MigrateAsync()
        {
            if (await _db.Menus.AnyAsync(m => m.ContentKey == MenuKey)) return;
            var folder = await _db.Menus.FirstOrDefaultAsync(m => m.ContentKey == "folder_website_home");
            if (folder == null) return; // the Website tree is not there yet

            await using var tx = await _db.Database.BeginTransactionAsync(); // IDENTITY_INSERT is per connection: keep one
            await _db.Database.ExecuteSqlRawAsync("SET IDENTITY_INSERT dbo.menus ON");
            var id = (await _db.Menus.MaxAsync(m => (int?)m.Id) ?? 0) + 1;
            _db.Menus.Add(new Menu
            {
                Id = id,
                Name = "Content Health",
                ContentKey = MenuKey,
                Icon = "pi pi-heart",
                Route = "website-management/content-health",
                IsMenu = true,
                IsParent = true,
                ParentId = folder.Id,
                GroupId = folder.GroupId,
                SerialNo = 9
            });
            await _db.SaveChangesAsync();
            await _db.Database.ExecuteSqlRawAsync("SET IDENTITY_INSERT dbo.menus OFF");
            await tx.CommitAsync();
            _ran = true;
        }

        /// Read access for the administrator roles. Call after MenuPermissionSeeder.
        public async Task GrantAsync()
        {
            if (!_ran) return;
            var menu = await _db.Menus.FirstAsync(m => m.ContentKey == MenuKey);
            foreach (var role in await _db.Roles.Where(r => AdminRoleNames.Contains(r.Name)).ToListAsync())
            {
                var p = await _db.MenuPermissions.FirstOrDefaultAsync(x => x.MenuId == menu.Id && x.RoleId == role.Id);
                if (p == null) { p = new MenuPermission { MenuId = menu.Id, RoleId = role.Id, Name = $"{menu.Name} - {role.Name}" }; _db.MenuPermissions.Add(p); }
                p.IsRead = true;
                p.UpdatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            }
            await _db.SaveChangesAsync();
        }
    }
}
