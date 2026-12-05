using Microsoft.EntityFrameworkCore;
using ProBix.Entity.Auth;

namespace ProBix.Data.Seeders
{
    /// ONE-TIME: the WhatsApp Inbox screen (Customer Care group). Gated on the menu key "whatsapp_inbox": once it exists and
    /// sits in Customer Care nothing here runs again, so later changes in Role Permission are never overwritten.
    /// Read + write (reply) for the admin / management roles, for SEO Expert, Customer Care Executive and QC Supervisor, and
    /// for every role that already manages leads. Anyone else gets it from Role Permission.
    /// A first version put the menu under Lead Management: that copy is moved to Customer Care once (see MoveFromLeadManagement).
    public class WhatsAppInboxMenuSeeder
    {
        private static readonly int[] ManagementRoleIds = { 1, 2, 3, 30 };
        /// <summary>SEO Expert, Customer Care Executive, QC Supervisor.</summary>
        private static readonly int[] SupportRoleIds = { 19, 12, 11 };

        private readonly AppDbContext _db;

        public WhatsAppInboxMenuSeeder(AppDbContext db) => _db = db;

        public async Task MigrateAsync()
        {
            var careGroup = await _db.MenuGroups.FirstOrDefaultAsync(g => g.ContentKey == "customer_care");
            if (careGroup == null) return;

            var menu = await _db.Menus.FirstOrDefaultAsync(m => m.ContentKey == "whatsapp_inbox");
            if (menu != null)
            {
                await MoveFromLeadManagement(menu, careGroup);
                return;
            }

            var serial = (await _db.Menus.Where(m => m.GroupId == careGroup.Id).MaxAsync(m => (int?)m.SerialNo) ?? 0) + 1;
            menu = new Menu
            {
                Name = "WhatsApp Inbox", ContentKey = "whatsapp_inbox", Icon = "pi pi-whatsapp", Route = "lead/whatsapp-inbox",
                SerialNo = serial, IsMenu = true, IsParent = true, GroupId = careGroup.Id,
            };
            _db.Menus.Add(menu);
            await _db.SaveChangesAsync();

            var leadRoleIds = await _db.MenuPermissions.AsNoTracking()
                .Where(p => p.IsRead && p.Menu != null && p.Menu.ContentKey == "lead_manage")
                .Select(p => p.RoleId)
                .ToListAsync();
            await GrantWriteAsync(menu, leadRoleIds.Concat(ManagementRoleIds).Concat(SupportRoleIds));
        }

        /// <summary>The first version lived under Lead Management; move it to Customer Care once and open it to the support roles.</summary>
        private async Task MoveFromLeadManagement(Menu menu, MenuGroup careGroup)
        {
            var leadGroupId = await _db.MenuGroups.Where(g => g.ContentKey == "lead_management").Select(g => (int?)g.Id).FirstOrDefaultAsync();
            if (leadGroupId == null || menu.GroupId != leadGroupId) return;

            menu.GroupId = careGroup.Id;
            menu.SerialNo = (await _db.Menus.Where(m => m.GroupId == careGroup.Id).MaxAsync(m => (int?)m.SerialNo) ?? 0) + 1;
            await _db.SaveChangesAsync();
            await GrantWriteAsync(menu, SupportRoleIds);
        }

        private async Task GrantWriteAsync(Menu menu, IEnumerable<int> roleIds)
        {
            var roleNames = await _db.Roles.AsNoTracking().ToDictionaryAsync(r => r.Id, r => r.Name);
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            foreach (var roleId in roleIds.Distinct())
            {
                if (!roleNames.TryGetValue(roleId, out var roleName)) continue;
                var p = await _db.MenuPermissions.FirstOrDefaultAsync(x => x.MenuId == menu.Id && x.RoleId == roleId);
                if (p == null)
                {
                    p = new MenuPermission { MenuId = menu.Id, RoleId = roleId, Name = $"{menu.Name} - {roleName}" };
                    _db.MenuPermissions.Add(p);
                }
                p.IsRead = true;
                p.IsWrite = true; // Write = may reply and pause / resume the bot
                p.IsDelete = false;
                p.IsPrint = false;
                p.UpdatedAt = now;
            }
            await _db.SaveChangesAsync();
        }
    }
}
