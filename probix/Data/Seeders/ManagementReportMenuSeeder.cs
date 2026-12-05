using Microsoft.EntityFrameworkCore;
using ProBix.Entity.Auth;

namespace ProBix.Data.Seeders
{
    /// ONE-TIME: the Management Report screen (Reports group). Gated on the menu key "management_report": once it exists nothing
    /// here runs again, so later changes in Role Permission are never overwritten.
    /// Read + Print + Write for the admin / management roles (Super Admin, Managing Director, Head of Operation, Software Developer); QC Supervisor gets Read + Print.
    /// everyone else gets it from Role Permission if management decides so.
    public class ManagementReportMenuSeeder
    {
        private static readonly int[] ManagementRoleIds = { 1, 2, 3, 30 };
        /// <summary>QC Supervisor: may open the report and download the PDF, but not change the WhatsApp schedule.</summary>
        private const int QcSupervisorRoleId = 11;

        private readonly AppDbContext _db;

        public ManagementReportMenuSeeder(AppDbContext db) => _db = db;

        public async Task MigrateAsync()
        {
            if (await _db.Menus.AnyAsync(m => m.ContentKey == "management_report")) return;

            var group = await _db.MenuGroups.FirstOrDefaultAsync(g => g.ContentKey == "reports");
            if (group == null) return;

            var serial = (await _db.Menus.Where(m => m.GroupId == group.Id).MaxAsync(m => (int?)m.SerialNo) ?? 0) + 1;
            var menu = new Menu
            {
                Name = "Management Report", ContentKey = "management_report", Icon = "pi pi-file-pdf", Route = "reports/management",
                SerialNo = serial, IsMenu = true, IsParent = true, GroupId = group.Id,
            };
            _db.Menus.Add(menu);
            await _db.SaveChangesAsync();

            var roleNames = await _db.Roles.AsNoTracking().ToDictionaryAsync(r => r.Id, r => r.Name);
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            foreach (var roleId in ManagementRoleIds.Append(QcSupervisorRoleId))
            {
                if (!roleNames.TryGetValue(roleId, out var roleName)) continue;
                var p = await _db.MenuPermissions.FirstOrDefaultAsync(x => x.MenuId == menu.Id && x.RoleId == roleId);
                if (p == null)
                {
                    p = new MenuPermission { MenuId = menu.Id, RoleId = roleId, Name = $"{menu.Name} - {roleName}" };
                    _db.MenuPermissions.Add(p);
                }
                p.IsRead = true;
                p.IsWrite = roleId != QcSupervisorRoleId; // Write = may change the WhatsApp delivery schedule
                p.IsDelete = false;
                p.IsPrint = true;
                p.UpdatedAt = now;
            }
            await _db.SaveChangesAsync();
        }
    }
}
