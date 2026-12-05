using Microsoft.EntityFrameworkCore;
using ProBix.Entity.Auth;
using ProBix.Service.Submission;

namespace ProBix.Data.Seeders
{
    /// ONE-TIME: the Owner Report screen (Reports group). Gated on the menu key "owner_report": once it exists nothing
    /// here runs again, so later changes in Role Permission are never overwritten.
    ///  - Read (sees their own owners): every role that works the Owner Follow-up panel, plus the admin roles.
    ///  - Write (sees everybody's): the admin roles, roles that see all owner follow-ups, and roles that run the Marketing Report.
    public class OwnerReportMenuSeeder
    {
        private static readonly int[] AdminRoleIds = { 1, 2, 3, 30 };

        private readonly AppDbContext _db;

        public OwnerReportMenuSeeder(AppDbContext db) => _db = db;

        public async Task MigrateAsync()
        {
            if (await _db.Menus.AnyAsync(m => m.ContentKey == "owner_report")) return;

            var group = await _db.MenuGroups.FirstOrDefaultAsync(g => g.ContentKey == "reports");
            if (group == null) return;

            var serial = (await _db.Menus.Where(m => m.GroupId == group.Id).MaxAsync(m => (int?)m.SerialNo) ?? 0) + 1;
            var menu = new Menu
            {
                Name = "Owner Report", ContentKey = "owner_report", Icon = "pi pi-home", Route = "reports/owners",
                SerialNo = serial, IsMenu = true, IsParent = true, GroupId = group.Id,
            };
            _db.Menus.Add(menu);
            await _db.SaveChangesAsync();

            async Task<HashSet<int>> RolesAsync(string key, bool write) =>
                (await (from p in _db.MenuPermissions where p.Menu!.ContentKey == key && (write ? p.IsWrite : p.IsRead) select p.RoleId).Distinct().ToListAsync()).ToHashSet();

            var readers = await RolesAsync(SubmissionKeys.FollowUp, write: false);
            var seeAll = (await RolesAsync(SubmissionKeys.ViewAll, write: true)).Union(await RolesAsync("marketing_report", write: true)).ToHashSet();
            foreach (var id in AdminRoleIds) { readers.Add(id); seeAll.Add(id); }

            var roleNames = await _db.Roles.AsNoTracking().ToDictionaryAsync(r => r.Id, r => r.Name);
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            foreach (var roleId in readers.Union(seeAll))
            {
                if (!roleNames.TryGetValue(roleId, out var roleName)) continue;
                var p = await _db.MenuPermissions.FirstOrDefaultAsync(x => x.MenuId == menu.Id && x.RoleId == roleId);
                if (p == null)
                {
                    p = new MenuPermission { MenuId = menu.Id, RoleId = roleId, Name = $"{menu.Name} - {roleName}" };
                    _db.MenuPermissions.Add(p);
                }
                p.IsRead = true;
                p.IsWrite = seeAll.Contains(roleId);
                p.IsDelete = false;
                p.IsPrint = true;
                p.UpdatedAt = now;
            }
            await _db.SaveChangesAsync();
        }
    }
}
