using Microsoft.EntityFrameworkCore;
using ProBix.Entity.Auth;
using ProBix.Service.Media;

namespace ProBix.Data.Seeders
{
    /// ONE-TIME: adds the "Media & Marketing" sidebar group (shoot requests → shoot schedule → PI code →
    /// photo/video editing → ad campaigns → calendar) and grants each workflow actor's role its default access.
    /// Gated on the group key "media_marketing": once it exists nothing here runs again, so later changes made in
    /// Role Permission are never overwritten. Ids come from IDENTITY (other seeders allocate menu ids dynamically).
    ///
    /// Who acts in the workflow is decided by these permissions (MediaActorResolver), never by hard-coded user ids.
    public class MediaMenuSeeder
    {
        public const string GroupKey = "media_marketing";

        private static readonly int[] AdminRoleIds = { 1, 2, 3, 30 }; // Super Admin, Managing Director, Head of Operation, Software Developer
        private static readonly int[] ProductRoleIds = { 8, 9, 10 };  // Product Advisor, Product Manager, Head of Product
        private const int QcRoleId = 11;                              // QC Supervisor
        private const int MarketingManagerRoleId = 14;
        private const int CreativeDesignerRoleId = 16;                // Senior Creative Designer
        private const int VisualDesignerRoleId = 17;
        private const int SeoRoleId = 19;                             // SEO Expert
        private const int ShooterRoleId = 20;                         // Marketing & Communication (Tanvir)

        private record MenuDef(string Key, string Name, string Icon, string Route, int Serial, int[] WriteRoles, int[] ReadRoles);

        private static readonly int[] AllActors = ProductRoleIds.Concat(new[] { QcRoleId, MarketingManagerRoleId, CreativeDesignerRoleId, VisualDesignerRoleId, SeoRoleId, ShooterRoleId }).ToArray();

        private static readonly MenuDef[] Defs =
        {
            new(MediaContentKeys.Request,        "Shoot Requests", "pi pi-camera",        "media/requests",           1, ProductRoleIds,                       new[] { QcRoleId, MarketingManagerRoleId, ShooterRoleId }),
            new(MediaContentKeys.ShootApproval,  "Shoot Schedule", "pi pi-calendar-plus", "media/shoots",             2, new[] { ShooterRoleId },              new[] { MarketingManagerRoleId }),
            new(MediaContentKeys.PiCode,         "PI Code Queue",  "pi pi-qrcode",        "media/pi-code",            3, new[] { QcRoleId },                   Array.Empty<int>()),
            new(MediaContentKeys.EditPhoto,      "Photo Editing",  "pi pi-image",         "media/editing/photo",      4, new[] { CreativeDesignerRoleId },     new[] { MarketingManagerRoleId }),
            new(MediaContentKeys.EditVideo,      "Video Editing",  "pi pi-video",         "media/editing/video",      5, new[] { VisualDesignerRoleId },       new[] { MarketingManagerRoleId }),
            new(MediaContentKeys.AdCampaign,     "Ad Campaigns",   "pi pi-megaphone",     "media/campaigns",          6, new[] { SeoRoleId },                  new[] { MarketingManagerRoleId }),
            new(MediaContentKeys.Calendar,       "Media Calendar", "pi pi-calendar",      "media/calendar",           7, Array.Empty<int>(),                   AllActors),
        };

        private readonly AppDbContext _db;
        private bool _ran;

        public MediaMenuSeeder(AppDbContext db) => _db = db;

        public async Task MigrateAsync()
        {
            if (await _db.MenuGroups.AnyAsync(g => g.ContentKey == GroupKey)) return;

            var keys = Defs.Select(d => d.Key).ToArray();
            if (await _db.Menus.AnyAsync(m => keys.Contains(m.ContentKey))) return; // created by hand in Menu Management

            await using var tx = await _db.Database.BeginTransactionAsync();

            var serial = (await _db.MenuGroups.MaxAsync(g => (int?)g.SerialNo) ?? 0) + 1;
            var group = new MenuGroup { Name = "Media & Marketing", ContentKey = GroupKey, Icon = "pi pi-camera", SerialNo = serial };
            _db.MenuGroups.Add(group);
            await _db.SaveChangesAsync();

            foreach (var d in Defs)
            {
                _db.Menus.Add(new Menu
                {
                    Name = d.Name,
                    ContentKey = d.Key,
                    Icon = d.Icon,
                    Route = d.Route,
                    SerialNo = d.Serial,
                    IsMenu = true,
                    IsParent = true,
                    GroupId = group.Id,
                });
            }

            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            _ran = true;
        }

        /// Default access per actor role. Call after MenuPermissionSeeder (which back-fills all-false rows).
        public async Task GrantAsync()
        {
            if (!_ran) return;

            var keys = Defs.Select(d => d.Key).ToArray();
            var menus = await _db.Menus.Where(m => keys.Contains(m.ContentKey)).ToListAsync();
            var roleNames = await _db.Roles.ToDictionaryAsync(r => r.Id, r => r.Name);
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

            foreach (var d in Defs)
            {
                var menu = menus.First(m => m.ContentKey == d.Key);
                // Admin roles only read: Write is what makes someone an actor (assignee / notified),
                // and super users pass every permission check anyway.
                var writers = d.WriteRoles.ToHashSet();
                var readers = d.ReadRoles.Concat(AdminRoleIds).ToHashSet();

                foreach (var roleId in writers.Concat(readers).Distinct())
                {
                    if (!roleNames.TryGetValue(roleId, out var roleName)) continue;

                    var p = await _db.MenuPermissions.FirstOrDefaultAsync(x => x.MenuId == menu.Id && x.RoleId == roleId);
                    if (p == null)
                    {
                        p = new MenuPermission { MenuId = menu.Id, RoleId = roleId, Name = $"{menu.Name} - {roleName}" };
                        _db.MenuPermissions.Add(p);
                    }

                    var canWrite = writers.Contains(roleId);
                    p.IsRead = true;
                    p.IsWrite = canWrite;
                    p.IsDelete = false;
                    p.IsPrint = true;
                    p.UpdatedAt = now;
                }
            }

            await _db.SaveChangesAsync();
        }
    }
}
