using Microsoft.EntityFrameworkCore;
using ProBix.Entity.Auth;

namespace ProBix.Data.Seeders
{
    /// ONE-TIME: the Junk Requests panel (Customer Care group), where the call center approves a seller's junk request or
    /// reassigns the lead. Gated on the menu key "junk_request": once it exists nothing here runs again, so later changes in
    /// Role Permission are never overwritten.
    /// Read + write for the roles that assign leads today (assign_lead write: Customer Care, QC Supervisor, sales and
    /// marketing managers…) and for the admin / management roles. Anyone else gets it from Role Permission.
    public class LeadJunkRequestMenuSeeder
    {
        public const string MenuKey = "junk_request";
        private static readonly int[] ManagementRoleIds = { 1, 2, 3, 30 };

        private readonly AppDbContext _db;

        public LeadJunkRequestMenuSeeder(AppDbContext db) => _db = db;

        public async Task MigrateAsync()
        {
            if (await _db.Menus.AnyAsync(m => m.ContentKey == MenuKey)) return;

            var careGroup = await _db.MenuGroups.FirstOrDefaultAsync(g => g.ContentKey == "customer_care");
            if (careGroup == null) return;

            var serial = (await _db.Menus.Where(m => m.GroupId == careGroup.Id).MaxAsync(m => (int?)m.SerialNo) ?? 0) + 1;
            var menu = new Menu
            {
                Name = "Junk Requests", ContentKey = MenuKey, Icon = "pi pi-trash", Route = "lead/junk-requests",
                SerialNo = serial, IsMenu = true, IsParent = true, GroupId = careGroup.Id,
            };
            _db.Menus.Add(menu);
            await _db.SaveChangesAsync();

            var assignRoleIds = await _db.MenuPermissions.AsNoTracking()
                .Where(p => p.IsWrite && p.Menu != null && p.Menu.ContentKey == "assign_lead")
                .Select(p => p.RoleId)
                .ToListAsync();

            var roleNames = await _db.Roles.AsNoTracking().ToDictionaryAsync(r => r.Id, r => r.Name);
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            foreach (var roleId in assignRoleIds.Concat(ManagementRoleIds).Distinct())
            {
                if (!roleNames.TryGetValue(roleId, out var roleName)) continue;
                var p = await _db.MenuPermissions.FirstOrDefaultAsync(x => x.MenuId == menu.Id && x.RoleId == roleId);
                if (p == null)
                {
                    p = new MenuPermission { MenuId = menu.Id, RoleId = roleId, Name = $"{menu.Name} - {roleName}" };
                    _db.MenuPermissions.Add(p);
                }
                p.IsRead = true;
                p.IsWrite = true; // Write = may approve the junk or reassign the lead
                p.IsDelete = false;
                p.IsPrint = false;
                p.UpdatedAt = now;
            }
            await _db.SaveChangesAsync();
        }
    }
}
