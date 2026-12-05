using Microsoft.EntityFrameworkCore;
using ProBix.Entity.Auth;
using ProBix.Service.Access;

namespace ProBix.Data.Seeders
{
    /// <summary>
    /// Creates the permission-only keys of <see cref="AccessKeys.PermissionOnly"/> (menu rows with IsMenu = false under the
    /// "Access Rules" group, so they appear in the Role Permission screen but not in the sidebar) and gives every role a
    /// permission row for them. Idempotent; run after MenuPermissionSeeder.
    ///
    /// ONE-TIME BACKFILL. Access used to be decided in code by department id, access level and role id. So that nobody
    /// gains or loses access when that code is removed, each key is granted, the moment it is created, to exactly the roles
    /// the old rule let through, and the old own/branch/all rules become data scopes. This is the only place where the old
    /// ids still appear; they are evaluated once against the roles that exist at that moment. Afterwards everything is
    /// managed in the Role Permission screen and this backfill never runs again for that key.
    /// </summary>
    public class AccessKeySeeder
    {
        private const string GroupKey = "access_rules";
        private readonly AppDbContext _db;
        private readonly ILogger _log;

        public AccessKeySeeder(AppDbContext db, ILogger log)
        {
            _db = db;
            _log = log;
        }

        private sealed record RoleFacts(int Id, string Name, int? Dept, int Level);
        private sealed record Grant(bool Read, bool Write, bool Delete, bool Print);

        private static readonly Grant Full = new(true, true, true, true);
        private static readonly Grant ReadWrite = new(true, true, false, false);
        private static readonly Grant ReadOnly = new(true, false, false, false);

        // ── the old hard-coded rules (legacy department ids: 1..4 lead departments, 2 Sales, 3 Product, 4 Marketing / Customer care, 6 HR;
        //    legacy role ids: 11 QC Supervisor, 12 Customer Care) ──
        private static bool Hr(RoleFacts r) => r.Dept == 6 && r.Level > 0;
        private static bool SalesAdvisor(RoleFacts r) => r.Dept == 2 && r.Level == 1;
        private static bool CareExec(RoleFacts r) => r.Dept == 4 && r.Level == 1;

        private static Grant? LegacyGrant(string key, RoleFacts r, ISet<int> roleManagers, ISet<int> productWriters) => key switch
        {
            // Master data used to be writable by anyone. Admins keep full control; roles that enter properties keep adding
            // developer companies / areas from the property form (no delete).
            AccessKeys.MasterData => roleManagers.Contains(r.Id) ? new Grant(true, true, true, false)
                : productWriters.Contains(r.Id) ? ReadWrite : null,
            AccessKeys.LeadAccess => r.Dept is 1 or 2 or 3 or 4 ? ReadOnly : null,
            AccessKeys.LeadSupervise => r.Level >= 2 ? ReadWrite : null,
            AccessKeys.HrEmployeeRecords or AccessKeys.HrNoticeManage or AccessKeys.HrResignationManage or AccessKeys.HrPayrollManage => Hr(r) ? Full : null,
            AccessKeys.PasswordResetOthers => r.Dept == 6 && r.Level == 1 ? ReadWrite : null,
            AccessKeys.CommissionManage or AccessKeys.SaleManage => r.Level > 0 ? Full : null,
            AccessKeys.ProductOnboardApprove => r.Dept == 4 && r.Level >= 3 ? ReadWrite : null,
            AccessKeys.PoolSalesAdvisor => SalesAdvisor(r) ? ReadOnly : null,
            AccessKeys.PoolCustomerCare => CareExec(r) || r.Id == 12 ? ReadOnly : null,
            AccessKeys.PoolQcSupervisor => r.Id == 11 ? ReadOnly : null,
            AccessKeys.PoolDataCollector => r.Dept == 3 && r.Level == 1 ? ReadOnly : null,
            AccessKeys.PoolProductAdvisor => r.Dept == 3 && r.Level == 2 ? ReadOnly : null,
            AccessKeys.PoolProductTeam => r.Dept == 3 ? ReadOnly : null,
            AccessKeys.PoolMarketing => r.Dept == 4 ? ReadOnly : null,
            AccessKeys.PoolHr => Hr(r) ? ReadOnly : null,
            _ => null
        };

        /// What each role holds right now (content key -> read / write), for <see cref="DerivedGrant"/>.
        private sealed class Held
        {
            private readonly Dictionary<int, Dictionary<string, (bool Read, bool Write)>> _byRole = new();
            public Held(IEnumerable<(int RoleId, string Key, bool Read, bool Write)> rows)
            {
                foreach (var r in rows)
                {
                    if (!_byRole.TryGetValue(r.RoleId, out var keys)) _byRole[r.RoleId] = keys = new(StringComparer.OrdinalIgnoreCase);
                    keys[r.Key] = (r.Read, r.Write);
                }
            }
            /// Records a grant made earlier in the same run, so keys created later in that run can build on it.
            public void Add(int roleId, string key, bool read, bool write)
            {
                if (!_byRole.TryGetValue(roleId, out var keys)) _byRole[roleId] = keys = new(StringComparer.OrdinalIgnoreCase);
                keys[key] = (read, write);
            }
            public bool Reads(int roleId, params string[] keys) => _byRole.TryGetValue(roleId, out var k) && keys.Any(x => k.TryGetValue(x, out var f) && f.Read);
            public bool Writes(int roleId, params string[] keys) => _byRole.TryGetValue(roleId, out var k) && keys.Any(x => k.TryGetValue(x, out var f) && f.Write);
        }

        private static readonly string[] WebsiteScreens =
        {
            "home_hero", "site_sections", "site_blocks", "faq", "blog_management", "area_guides", "buy_sell_guides", "partners",
            "loan_management", "interior_management", "about_why_us", "gallery_albums", "career_jobs", "contact_page",
            "form_submissions", "listing_banner", "our_team", "privacy_policy", "projects", "testimonials", "property_tags",
            "area_highlights", "onboarded_properties"
        };

        /// Backfill of keys added for "every endpoint and every workflow step has a permission". These endpoints used to be
        /// open to any signed-in user, so each key goes to the roles that could use the feature before, judged only by the
        /// permissions they already hold (no ids). Runs once, when the key is created.
        private static Grant? DerivedGrant(string key, RoleFacts r, Held held, ISet<int> productWriters)
        {
            var onboardApprover = held.Writes(r.Id, AccessKeys.ProductOnboardApprove);
            var leadUser = held.Reads(r.Id, AccessKeys.LeadAccess);
            if (AccessKeys.PurposeKeys.ContainsKey(key)) return ReadOnly;           // every existing role keeps every business line
            if (key == AccessKeys.ProductAccess) return ReadOnly;                    // product lists / pickers were open to everyone
            if (key == AccessKeys.ProductEdit) return productWriters.Contains(r.Id) ? ReadWrite : null;
            if (key == AccessKeys.ProductFollowUp)
                return productWriters.Contains(r.Id) || held.Reads(r.Id, "follow_up", "upcoming_product_follow_up") ? ReadWrite : null;
            if (key == AccessKeys.WebsiteUpload) return held.Writes(r.Id, WebsiteScreens) ? ReadWrite : null;
            if (key == AccessKeys.LeadStageKey(LeadActivityStatus.Junk))
                return leadUser && !held.Reads(r.Id, AccessKeys.PoolSalesAdvisor) ? ReadWrite : null; // advisors send a junk request
            if (key.StartsWith(AccessKeys.LeadStagePrefix)) return leadUser ? ReadWrite : null;
            if (key == AccessKeys.ProductStepKey(ProductOnboardStatus.ApproveOnboard)) return onboardApprover ? ReadWrite : null;
            if (key.StartsWith(AccessKeys.ProductStepPrefix)) return productWriters.Contains(r.Id) || onboardApprover ? ReadWrite : null;
            return null;
        }

        /// Old own / branch / all rules of existing screens. A non-null result also grants read (the old code let these roles in
        /// whatever their menu permission said, e.g. a sales advisor always saw their own SLA numbers).
        private static EDataScope? LegacyScope(string key, RoleFacts r) => key switch
        {
            AccessKeys.LeadReport =>
                r.Level >= 100 || (r.Dept == 2 && r.Level >= 3) || r.Id == 11 ? EDataScope.All
                : (r.Dept == 2 || r.Dept == 4) && r.Level >= 2 ? EDataScope.Branch
                : SalesAdvisor(r) || CareExec(r) ? EDataScope.Own
                : null,
            AccessKeys.SalesReport =>
                r.Level >= 100 || (r.Dept == 2 && r.Level >= 3) || r.Id == 11 ? EDataScope.All
                : r.Dept == 2 && r.Level == 2 ? EDataScope.Branch
                : SalesAdvisor(r) ? EDataScope.Own
                : null,
            AccessKeys.ProductReport =>
                r.Level >= 100 || (r.Dept == 3 && r.Level >= 3) || r.Id == 11 || (r.Dept == 4 && r.Level >= 3) ? EDataScope.All
                : r.Dept == 3 && r.Level is 1 or 2 ? EDataScope.Own
                : null,
            AccessKeys.LeadFollowUpSla or AccessKeys.LeadFollowUpSpeed =>
                r.Level >= 100 || (r.Dept == 2 && r.Level >= 2) || r.Id == 11 ? EDataScope.All
                : SalesAdvisor(r) ? EDataScope.Own
                : null,
            _ => null
        };

        /// Old scopes of features gated by another key: only the scope is set, the read flag is left as it is.
        private static EDataScope? LegacyScopeOnly(string key, RoleFacts r) => key switch
        {
            AccessKeys.LeadManage => SalesAdvisor(r) || CareExec(r) ? EDataScope.Own : null,
            AccessKeys.ManageProduct => r.Dept == 3 ? r.Level switch { 1 or 2 => EDataScope.Own, 3 => EDataScope.Branch, _ => null } : null,
            _ => null
        };

        public async Task<bool> SeedAsync()
        {
            var roles = await _db.Roles.AsNoTracking()
                .Select(r => new RoleFacts(r.Id, r.Name ?? "", r.DepartmentId, r.AccessLevel))
                .ToListAsync();
            if (roles.Count == 0) return false; // nothing to grant yet (an empty database)

            await using var tx = await _db.Database.BeginTransactionAsync();

            var group = await _db.MenuGroups.FirstOrDefaultAsync(g => g.ContentKey == GroupKey);
            var firstRun = group == null;
            if (group == null)
            {
                group = new MenuGroup
                {
                    Name = "Access Rules",
                    ContentKey = GroupKey,
                    Icon = "pi pi-shield",
                    SerialNo = (await _db.MenuGroups.MaxAsync(g => (int?)g.SerialNo) ?? 0) + 1
                };
                _db.MenuGroups.Add(group);
                await _db.SaveChangesAsync();
            }

            var roleManagers = (await _db.MenuPermissions.AsNoTracking()
                .Where(p => p.IsRead && p.Menu!.ContentKey == AccessKeys.RoleManagement)
                .Select(p => p.RoleId).ToListAsync()).ToHashSet();
            var productScreens = new[] { AccessKeys.ManageProduct, "dc_form", "onboard", "product_management", "data_collector" };
            var productWriters = (await _db.MenuPermissions.AsNoTracking()
                .Where(p => p.IsWrite && productScreens.Contains(p.Menu!.ContentKey!))
                .Select(p => p.RoleId).ToListAsync()).ToHashSet();

            var held = new Held((await _db.MenuPermissions.AsNoTracking()
                .Where(p => p.Menu!.ContentKey != null && (p.IsRead || p.IsWrite))
                .Select(p => new { p.RoleId, Key = p.Menu!.ContentKey!, p.IsRead, p.IsWrite })
                .ToListAsync()).Select(p => (p.RoleId, p.Key, p.IsRead, p.IsWrite)));

            var existingKeys = (await _db.Menus.AsNoTracking().Where(m => m.ContentKey != null).Select(m => m.ContentKey!).ToListAsync())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var serial = 0;
            var created = 0;

            foreach (var (key, name) in AccessKeys.PermissionOnly)
            {
                serial++;
                if (existingKeys.Contains(key)) continue;

                var menu = new Menu { Name = name, ContentKey = key, Icon = "pi pi-key", Route = null, IsMenu = false, IsParent = true, ParentId = 0, GroupId = group.Id, SerialNo = serial };
                _db.Menus.Add(menu);
                await _db.SaveChangesAsync();

                foreach (var role in roles)
                {
                    var g = LegacyGrant(key, role, roleManagers, productWriters) ?? DerivedGrant(key, role, held, productWriters);
                    _db.MenuPermissions.Add(new MenuPermission
                    {
                        Name = $"{name} - {role.Name}",
                        MenuId = menu.Id,
                        RoleId = role.Id,
                        IsRead = g?.Read ?? false,
                        IsWrite = g?.Write ?? false,
                        IsDelete = g?.Delete ?? false,
                        IsPrint = g?.Print ?? false,
                        DataScope = EDataScope.All,
                        UpdatedAt = now
                    });
                    if (g != null) held.Add(role.Id, key, g.Read, g.Write);
                    if (g != null) _log.LogInformation("Access backfill: {Key} granted to role {Role}", key, role.Name);
                }
                await _db.SaveChangesAsync();
                created++;
            }

            if (firstRun) await BackfillScopesAsync(roles, now);

            await tx.CommitAsync();
            return created > 0 || firstRun;
        }

        private async Task BackfillScopesAsync(List<RoleFacts> roles, long now)
        {
            var keys = new[] { AccessKeys.LeadReport, AccessKeys.SalesReport, AccessKeys.ProductReport, AccessKeys.LeadFollowUpSla, AccessKeys.LeadFollowUpSpeed, AccessKeys.LeadManage, AccessKeys.ManageProduct };
            var menus = await _db.Menus.AsNoTracking().Where(m => keys.Contains(m.ContentKey!)).ToDictionaryAsync(m => m.ContentKey!, m => m);
            var roleIds = roles.Select(r => r.Id).ToList();
            var menuIds = menus.Values.Select(m => m.Id).ToList();
            var rows = await _db.MenuPermissions.Where(p => menuIds.Contains(p.MenuId) && roleIds.Contains(p.RoleId)).ToListAsync();

            foreach (var (key, menu) in menus)
            {
                foreach (var role in roles)
                {
                    var withRead = LegacyScope(key, role);
                    var scopeOnly = LegacyScopeOnly(key, role);
                    if (withRead == null && scopeOnly == null) continue;

                    var row = rows.FirstOrDefault(p => p.MenuId == menu.Id && p.RoleId == role.Id);
                    // For the SLA / speed screens an existing read grant used to win over the advisor rule (whole team): keep it.
                    if (withRead == EDataScope.Own && row is { IsRead: true }
                        && (key == AccessKeys.LeadFollowUpSla || key == AccessKeys.LeadFollowUpSpeed)) continue;
                    if (row == null)
                    {
                        row = new MenuPermission { Name = $"{menu.Name} - {role.Name}", MenuId = menu.Id, RoleId = role.Id };
                        _db.MenuPermissions.Add(row);
                        rows.Add(row);
                    }
                    if (withRead != null) { row.IsRead = true; row.DataScope = withRead.Value; }
                    else row.DataScope = scopeOnly!.Value;
                    row.UpdatedAt = now;
                    _log.LogInformation("Access backfill: {Key} scope {Scope} for role {Role}", key, row.DataScope, role.Name);
                }
            }
            await _db.SaveChangesAsync();
        }
    }
}
