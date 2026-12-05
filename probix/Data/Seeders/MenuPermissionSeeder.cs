using Microsoft.EntityFrameworkCore;
using ProBix.Entity.Auth;

namespace ProBix.Data.Seeders
{

    public class MenuPermissionSeeder
    {
        private readonly AppDbContext _db;

        public MenuPermissionSeeder(AppDbContext db)
        {
            _db = db;
        }
        public async Task SeedAsync()
        {
            var menus = await _db.Menus
                .AsNoTracking()
                .ToListAsync();

            var roles = await _db.Roles
                .AsNoTracking()
                .ToListAsync();

            if (!menus.Any() || !roles.Any())
                return;

            // ✅ Use ValueTuple (MenuId, RoleId)
            var existingLookup = (await _db.MenuPermissions.Select(x => new { x.MenuId, x.RoleId }).ToListAsync()).Select(x => (x.MenuId, x.RoleId)).ToHashSet();
            var newPermissions = new List<MenuPermission>();

            foreach (var menu in menus.Where(m => !(m.ContentKey ?? "").StartsWith("folder_")))
            {
                foreach (var role in roles)
                {
                    // SAFETY CHECK (optional but good)
                    if (role == null) continue;

                    // ✅ Correct comparison
                    if (existingLookup.Contains((menu.Id, role.Id)))
                        continue;

                    newPermissions.Add(new MenuPermission
                    {
                        Name = $"{menu.Name} - {role.Name}",
                        MenuId = menu.Id,
                        RoleId = role.Id,
                        IsRead = false,
                        IsWrite = false,
                        IsDelete = false,
                        IsPrint = false,
                        UpdatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
                    });
                }
            }

            if (newPermissions.Any())
            {
                await _db.MenuPermissions.AddRangeAsync(newPermissions);
                await _db.SaveChangesAsync();
            }
        }
    }

}
