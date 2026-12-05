using Microsoft.EntityFrameworkCore;
using ProBix.Entity.Auth;

namespace ProBix.Data.Seeders
{
    /// ONE-TIME: the Registered Products screen (Lead Management group). Gated on the menu key "lead_registrations": once it
    /// exists nothing here runs again, so later changes in Role Permission are never overwritten.
    /// Starts with the same access as the To Do List (sellers see and edit their own rows), plus read + write for roles that
    /// manage leads. Anyone else gets it from Role Permission.
    public class LeadRegistrationMenuSeeder
    {
        private readonly AppDbContext _db;

        public LeadRegistrationMenuSeeder(AppDbContext db) => _db = db;

        public async Task MigrateAsync()
        {
            if (await _db.Menus.AnyAsync(m => m.ContentKey == "lead_registrations")) return;

            var group = await _db.MenuGroups.FirstOrDefaultAsync(g => g.ContentKey == "lead_management");
            if (group == null) return;

            var serial = (await _db.Menus.Where(m => m.GroupId == group.Id).MaxAsync(m => (int?)m.SerialNo) ?? 0) + 1;
            var menu = new Menu
            {
                Name = "Registered Products", ContentKey = "lead_registrations", Icon = "pi pi-verified", Route = "lead/registrations",
                SerialNo = serial, IsMenu = true, IsParent = true, GroupId = group.Id,
            };
            _db.Menus.Add(menu);
            await _db.SaveChangesAsync();

            var roleNames = await _db.Roles.AsNoTracking().ToDictionaryAsync(r => r.Id, r => r.Name);
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

            var todoKeys = new[] { "lead_follow_up", "lead_manage" };
            var source = await _db.MenuPermissions.AsNoTracking()
                .Where(p => p.IsRead && p.Menu != null && todoKeys.Contains(p.Menu.ContentKey))
                .Select(p => new { p.RoleId, Key = p.Menu!.ContentKey })
                .ToListAsync();

            foreach (var roleId in source.Select(s => s.RoleId).Distinct())
            {
                if (!roleNames.TryGetValue(roleId, out var roleName)) continue;
                var p = await _db.MenuPermissions.FirstOrDefaultAsync(x => x.MenuId == menu.Id && x.RoleId == roleId);
                if (p == null)
                {
                    p = new MenuPermission { MenuId = menu.Id, RoleId = roleId, Name = $"{menu.Name} - {roleName}" };
                    _db.MenuPermissions.Add(p);
                }
                p.IsRead = true;
                p.IsWrite = true; // Write = may edit a registration
                p.IsDelete = false;
                p.IsPrint = false;
                p.UpdatedAt = now;
            }
            await _db.SaveChangesAsync();
        }
    }
}
