using Microsoft.EntityFrameworkCore;
using ProBix.Entity.Auth;
using ProBix.Service.Media;

namespace ProBix.Data.Seeders
{
    /// ONE-TIME: the Marketing Report screen (Reports group), and the team calendar for everybody in marketing.
    /// Gated on the menu key "marketing_report": once it exists nothing here runs again, so later changes in Role
    /// Permission are never overwritten.
    ///  - Marketing Report: SEO Expert, QC Supervisor and the admin roles, each seeing the whole team.
    ///  - Media Calendar: every marketing role gets Write, so each member plans their own daily work on it.
    public class MarketingReportSeeder
    {
        private const int MarketingDepartmentId = 4;
        private static readonly int[] AdminRoleIds = { 1, 2, 3, 30 };
        /// The report is for the people who run marketing day to day: SEO and QC (plus the admin roles).
        private static readonly string[] ReportRoleNames = { "QC Supervisor", "SEO Expert" };

        private readonly AppDbContext _db;

        public MarketingReportSeeder(AppDbContext db) => _db = db;

        public async Task MigrateAsync()
        {
            if (await _db.Menus.AnyAsync(m => m.ContentKey == "marketing_report")) return;

            var group = await _db.MenuGroups.FirstOrDefaultAsync(g => g.ContentKey == "reports");
            if (group == null) return;

            var serial = (await _db.Menus.Where(m => m.GroupId == group.Id).MaxAsync(m => (int?)m.SerialNo) ?? 0) + 1;
            var menu = new Menu
            {
                Name = "Marketing Report", ContentKey = "marketing_report", Icon = "pi pi-megaphone", Route = "reports/marketing",
                SerialNo = serial, IsMenu = true, IsParent = true, GroupId = group.Id,
            };
            _db.Menus.Add(menu);
            await _db.SaveChangesAsync();

            var roles = await _db.Roles.AsNoTracking().Select(r => new { r.Id, r.Name, r.DepartmentId }).ToListAsync();
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

            async Task GrantAsync(Menu m, int roleId, string roleName, bool read, bool write)
            {
                var p = await _db.MenuPermissions.FirstOrDefaultAsync(x => x.MenuId == m.Id && x.RoleId == roleId);
                if (p == null)
                {
                    p = new MenuPermission { MenuId = m.Id, RoleId = roleId, Name = $"{m.Name} - {roleName}" };
                    _db.MenuPermissions.Add(p);
                }
                p.IsRead = p.IsRead || read;
                p.IsWrite = p.IsWrite || write;
                p.IsPrint = true;
                p.UpdatedAt = now;
            }

            foreach (var r in roles)
            {
                var admin = AdminRoleIds.Contains(r.Id);
                if (!admin && !ReportRoleNames.Contains(r.Name)) continue;
                await GrantAsync(menu, r.Id, r.Name, true, true);
            }

            // The team calendar: every marketing role plans its own work on it.
            var calendar = await _db.Menus.FirstOrDefaultAsync(m => m.ContentKey == MediaContentKeys.Calendar);
            if (calendar != null)
                foreach (var r in roles.Where(r => r.DepartmentId == MarketingDepartmentId || AdminRoleIds.Contains(r.Id)))
                    await GrantAsync(calendar, r.Id, r.Name, true, true);

            await _db.SaveChangesAsync();
        }
    }
}
