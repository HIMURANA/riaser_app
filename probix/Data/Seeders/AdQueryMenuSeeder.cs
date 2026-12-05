using Microsoft.EntityFrameworkCore;
using ProBix.Entity.Auth;
using ProBix.Service;

namespace ProBix.Data.Seeders
{
    /// ONE-TIME: adds the lead-form query screens to the Customer Care group and gives them to the roles that already
    /// assign leads (Customer Care) - they are the call center. Gated on the menu key "ad_query": once it exists nothing
    /// here runs again, so later changes in Role Permission are never overwritten. Admin roles get read access.
    public class AdQueryMenuSeeder
    {
        private static readonly int[] AdminRoleIds = { 1, 2, 3, 30 };

        private record Def(string Key, string Name, string Icon, string? Route, int Serial, bool IsMenu);

        private static readonly Def[] Defs =
        {
            new(AdQueryKeys.Work,    "Form Queries",          "pi pi-inbox",    "lead/queries", 20, true),
            new(AdQueryKeys.Assign,  "Assign Form Queries",    "pi pi-user-edit", null,         21, false),
            new(AdQueryKeys.Convert, "Make Lead from Query", "pi pi-user-plus", null,         22, false),
        };

        private readonly AppDbContext _db;

        public AdQueryMenuSeeder(AppDbContext db) => _db = db;

        public async Task MigrateAsync()
        {
            await MoveToCustomerCareAsync();
            await RenameAsync();
            if (await _db.Menus.AnyAsync(m => m.ContentKey == AdQueryKeys.Work)) { await AddReceiveKeyAsync(); await AddViewAllKeyAsync(); return; }

            var group = await _db.MenuGroups.FirstOrDefaultAsync(g => g.ContentKey == "customer_care");
            if (group == null) return;

            foreach (var d in Defs)
            {
                _db.Menus.Add(new Menu
                {
                    Name = d.Name, ContentKey = d.Key, Icon = d.Icon, Route = d.Route ?? "", SerialNo = d.Serial,
                    IsMenu = d.IsMenu, IsParent = d.IsMenu, GroupId = group.Id,
                });
            }
            await _db.SaveChangesAsync();

            // Who works queries = everybody who may assign leads today.
            var assigners = await (from p in _db.MenuPermissions
                                   where p.Menu!.ContentKey == "assign_lead" && p.IsWrite
                                   select p.RoleId).Distinct().ToListAsync();
            var roleNames = await _db.Roles.ToDictionaryAsync(r => r.Id, r => r.Name);
            var menus = await _db.Menus.Where(m => Defs.Select(d => d.Key).Contains(m.ContentKey)).ToListAsync();
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

            foreach (var menu in menus)
            {
                foreach (var roleId in assigners.Concat(AdminRoleIds).Distinct())
                {
                    if (!roleNames.TryGetValue(roleId, out var roleName)) continue;
                    var p = await _db.MenuPermissions.FirstOrDefaultAsync(x => x.MenuId == menu.Id && x.RoleId == roleId);
                    if (p == null)
                    {
                        p = new MenuPermission { MenuId = menu.Id, RoleId = roleId, Name = $"{menu.Name} - {roleName}" };
                        _db.MenuPermissions.Add(p);
                    }
                    p.IsRead = true;
                    p.IsWrite = assigners.Contains(roleId);
                    p.IsDelete = false;
                    p.IsPrint = true;
                    p.UpdatedAt = now;
                }
            }
            await _db.SaveChangesAsync();
            await AddReceiveKeyAsync();
            await AddViewAllKeyAsync();
        }

        /// ONE-TIME: "see all" for the dashboard Query Follow-up. Everybody who assigns queries today keeps seeing all of
        /// them, except Customer Care Executives, who see only their own. Admins can change this in Role Permission.
        private async Task AddViewAllKeyAsync()
        {
            if (await _db.Menus.AnyAsync(m => m.ContentKey == AdQueryKeys.ViewAll)) return;
            var care = await _db.MenuGroups.FirstOrDefaultAsync(g => g.ContentKey == "customer_care");
            if (care == null) return;

            var menu = new Menu { Name = "See All Query Follow-ups", ContentKey = AdQueryKeys.ViewAll, Icon = "pi pi-eye", Route = "", SerialNo = 24, IsMenu = false, IsParent = false, GroupId = care.Id };
            _db.Menus.Add(menu);
            await _db.SaveChangesAsync();

            var roles = await (from p in _db.MenuPermissions
                               where p.Menu!.ContentKey == AdQueryKeys.Assign && p.IsWrite && p.Role!.Name != "Customer Care Executive"
                               select p.Role!).Distinct().ToListAsync();
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            foreach (var r in roles)
                _db.MenuPermissions.Add(new MenuPermission { MenuId = menu.Id, RoleId = r.Id, Name = $"{menu.Name} - {r.Name}", IsRead = true, IsWrite = true, UpdatedAt = now });
            await _db.SaveChangesAsync();
        }

        /// A query is a form submission; a lead is a client a sales person works after follow-up. The permission rows
        /// say so. Only rows still carrying the first names are renamed.
        private async Task RenameAsync()
        {
            var renames = new Dictionary<string, (string From, string To)>
            {
                [AdQueryKeys.Assign] = ("Query Follow-up Person", "Assign Form Queries"),
                [AdQueryKeys.Convert] = ("Query to Lead", "Make Lead from Query"),
            };
            foreach (var (key, names) in renames)
            {
                var menu = await _db.Menus.FirstOrDefaultAsync(m => m.ContentKey == key && m.Name == names.From);
                if (menu != null && !await _db.Menus.AnyAsync(m => m.Name == names.To)) menu.Name = names.To;
            }
            await _db.SaveChangesAsync();
        }

        /// The query screens first went into Lead Management; they belong to Customer Care. Only rows still in the
        /// old group move, so a later manual move is respected.
        private async Task MoveToCustomerCareAsync()
        {
            var care = await _db.MenuGroups.FirstOrDefaultAsync(g => g.ContentKey == "customer_care");
            var lead = await _db.MenuGroups.FirstOrDefaultAsync(g => g.ContentKey == "lead_management");
            if (care == null || lead == null) return;

            var keys = new[] { AdQueryKeys.Work, AdQueryKeys.Assign, AdQueryKeys.Convert };
            var rows = await _db.Menus.Where(m => keys.Contains(m.ContentKey) && m.GroupId == lead.Id).ToListAsync();
            if (rows.Count == 0) return;
            foreach (var m in rows) m.GroupId = care.Id;
            await _db.SaveChangesAsync();
        }

        /// Queries can only be given to Customer Care and QC. Admins can change this in Role Permission.
        private async Task AddReceiveKeyAsync()
        {
            if (await _db.Menus.AnyAsync(m => m.ContentKey == AdQueryKeys.Receive)) return;
            var care = await _db.MenuGroups.FirstOrDefaultAsync(g => g.ContentKey == "customer_care");
            if (care == null) return;

            var menu = new Menu { Name = "Receives Form Queries", ContentKey = AdQueryKeys.Receive, Icon = "pi pi-users", Route = "", SerialNo = 23, IsMenu = false, IsParent = false, GroupId = care.Id };
            _db.Menus.Add(menu);
            await _db.SaveChangesAsync();

            var roles = await _db.Roles.Where(r => r.Name == "Customer Care Executive" || r.Name == "QC Supervisor").ToListAsync();
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            foreach (var r in roles)
                _db.MenuPermissions.Add(new MenuPermission { MenuId = menu.Id, RoleId = r.Id, Name = $"{menu.Name} - {r.Name}", IsRead = true, IsWrite = true, UpdatedAt = now });
            await _db.SaveChangesAsync();
        }
    }
}
