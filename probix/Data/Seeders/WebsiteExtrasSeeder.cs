using Microsoft.EntityFrameworkCore;
using ProBix.Entity.Auth;

namespace ProBix.Data.Seeders
{
    /// ONE-TIME: adds "Onboarded Properties" (PI code, public description, publish / hide and Home-page tags of each onboarded property) under
    /// Website > Properties, and gives the administrator roles full access to it. Gated on the menu key "onboarded_properties".
    public class WebsiteExtrasSeeder
    {
        private static readonly string[] AdminRoleNames = { "Super Admin", "Admin", "Managing Director", "Software Developer", "SEO Expert" };
        private readonly AppDbContext _db;
        private bool _ran;
        public WebsiteExtrasSeeder(AppDbContext db) => _db = db;

        public async Task MigrateAsync()
        {
            if (await _db.Menus.AnyAsync(m => m.ContentKey == "onboarded_properties")) return;
            var folder = await _db.Menus.FirstOrDefaultAsync(m => m.ContentKey == "folder_website_properties");
            if (folder == null || await _db.Menus.AnyAsync(m => m.Name == "Onboarded Properties")) return; // the Website tree is not there

            await using var tx = await _db.Database.BeginTransactionAsync(); // IDENTITY_INSERT is per connection: keep one
            await _db.Database.ExecuteSqlRawAsync("SET IDENTITY_INSERT dbo.menus ON");
            var id = Math.Max(279, (await _db.Menus.MaxAsync(m => (int?)m.Id) ?? 0) + 1);
            if (await _db.Menus.AnyAsync(m => m.Id == 279)) id = (await _db.Menus.MaxAsync(m => m.Id)) + 1; else id = 279;
            _db.Menus.Add(new Menu { Id = id, Name = "Onboarded Properties", ContentKey = "onboarded_properties", Icon = "pi pi-check-square", Route = "website-management/onboarded-properties", IsMenu = true, IsParent = true, ParentId = folder.Id, GroupId = folder.GroupId, SerialNo = 0 });
            await _db.SaveChangesAsync();
            await _db.Database.ExecuteSqlRawAsync("SET IDENTITY_INSERT dbo.menus OFF");
            await tx.CommitAsync();
            _ran = true;
        }

        /// Full access for the administrator roles. Call after MenuPermissionSeeder.
        public async Task GrantAsync()
        {
            if (!_ran) return;
            var menu = await _db.Menus.FirstAsync(m => m.ContentKey == "onboarded_properties");
            foreach (var role in await _db.Roles.Where(r => AdminRoleNames.Contains(r.Name)).ToListAsync())
            {
                var p = await _db.MenuPermissions.FirstOrDefaultAsync(x => x.MenuId == menu.Id && x.RoleId == role.Id);
                if (p == null) { p = new MenuPermission { MenuId = menu.Id, RoleId = role.Id, Name = $"{menu.Name} - {role.Name}" }; _db.MenuPermissions.Add(p); }
                p.IsRead = p.IsWrite = p.IsDelete = p.IsPrint = true;
                p.UpdatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            }
            await _db.SaveChangesAsync();
        }
    }
}
