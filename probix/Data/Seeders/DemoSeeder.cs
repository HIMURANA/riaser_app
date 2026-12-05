using Microsoft.EntityFrameworkCore;
using ProBix.Controllers;
using ProBix.Entity.Auth;
using System.Security.Cryptography;

namespace ProBix.Data.Seeders
{
    /// Creates (idempotently, on every startup) the dedicated "Demo HR" role + user used by the read-only demo.
    /// The role copies the HR role's data scope (access level / department) and only the HR menu permissions
    /// listed in <see cref="DemoMenuKeys"/>, so the demo sidebar shows HR features only.
    /// Enabled by setting Demo:SourceRoleId to the Id of the existing HR role (e.g. "HR Executive").
    public class DemoSeeder
    {
        public const string DemoRoleName = "Demo HR";
        public const string CrmRoleName = "Demo CRM";

        // CRM demo (Demo:Product = "crm"): every real-estate, lead and marketing screen. HRM (employees, attendance, leave,
        // payroll, recruitment), website management, settings, role permission and demo requests are deliberately left out.
        private static readonly HashSet<string> CrmMenuKeys = new(StringComparer.OrdinalIgnoreCase)
        {
            "dashboard",
            // properties: data collection, listing, follow-up, sold / rejected, public submissions + inquiries
            "product_list", "dc_form", "property_listing", "rejected_listing", "property_submissions", "property_inquiries",
            "follow_up", "product_requisition", "sold_out", "rejected_onboard",
            // leads + customer care + Facebook form queries
            "lead_add", "lead_follow_up", "junk_lead", "create_add", "lead_list", "ad_query",
            // reports
            "sales_report", "lead_report", "product_report", "data_collector_report", "daily_activity", "lead_follow_up_sla", "marketing_report",
            // media & marketing
            "media_request", "media_shoot_approval", "media_pi_code", "media_edit_photo", "media_edit_video", "ad_campaign", "media_calendar",
            // sales & commission
            "sale_entry", "commission_structure", "sales_count_tier", "land_profit_bonus_tier", "monthly_target",
            // permissions without a menu entry of their own: they switch on the dashboard follow-up widgets and the
            // Assign / Reassign / Transfer / Onboard / Convert buttons so prospects see the whole feature set.
            // ("ad_query_receive" is left out on purpose: it would put the demo user into the auto-assign pool.)
            "upcoming_lead_follow_up", "upcoming_product_follow_up", "lead_manage", "assign_lead", "lead_follow_up_speed",
            "listing_approval", "onboard", "manage_product", "property_submission_assign", "property_submission_convert",
            "ad_query_assign", "ad_query_convert"
        };

        // Menu / permission content keys visible to the demo.
        private static readonly HashSet<string> DemoMenuKeys = new(StringComparer.OrdinalIgnoreCase)
        {
            "dashboard", "leave_overview", "leave_type", "leave_request", "leave_approval", "resignation_approval",
            "attendance_sheet", "daily_attendance", "attendance_overview", "attendance_report", "holiday", "time_clock_settings",
            // Employee overview + add-employee form, and the recruitment suite
            "user_management", "add_employee",
            "job_circular", "candidates", "hiring_pipeline", "interview_schedule", "offer_letters", "email_intake", "whatsapp_templates"
        };

        private readonly AppDbContext _db;
        private readonly IConfiguration _config;

        public DemoSeeder(AppDbContext db, IConfiguration config)
        {
            _db = db;
            _config = config;
        }

        public async Task SeedAsync()
        {
            var sourceRoleId = _config.GetValue<int?>("Demo:SourceRoleId");
            if (sourceRoleId == null) return;

            var source = await _db.Roles.AsNoTracking().FirstOrDefaultAsync(r => r.Id == sourceRoleId);
            if (source == null) return;

            var crm = DemoController.IsCrm(_config);
            var roleName = crm ? CrmRoleName : DemoRoleName;
            var menuKeys = crm ? CrmMenuKeys : DemoMenuKeys;

            var role = await _db.Roles.FirstOrDefaultAsync(r => r.Name == roleName);
            if (role == null)
            {
                role = new Role { Name = roleName, AccessLevel = source.AccessLevel, DepartmentId = source.DepartmentId };
                _db.Roles.Add(role);
                await _db.SaveChangesAsync();
            }
            else if (role.AccessLevel != source.AccessLevel || role.DepartmentId != source.DepartmentId)
            {
                role.AccessLevel = source.AccessLevel;
                role.DepartmentId = source.DepartmentId;
                await _db.SaveChangesAsync();
            }

            // Make sure every menu has a permission row for the demo role (MenuPermissionSeeder may not have seen it yet).
            var menus = await _db.Menus.AsNoTracking().ToListAsync();
            var sourcePerms = await _db.MenuPermissions.AsNoTracking().Where(p => p.RoleId == source.Id).ToDictionaryAsync(p => p.MenuId);
            var demoPerms = await _db.MenuPermissions.Where(p => p.RoleId == role.Id).ToDictionaryAsync(p => p.MenuId);
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

            foreach (var menu in menus)
            {
                var inSet = menuKeys.Contains(menu.ContentKey ?? string.Empty);
                // HR demo: only what the source role may read. CRM demo: the whole CRM set (the source role only supplies the data scope).
                var allowed = inSet && (crm || (sourcePerms.TryGetValue(menu.Id, out var sp) && sp.IsRead));
                sourcePerms.TryGetValue(menu.Id, out var src);

                if (!demoPerms.TryGetValue(menu.Id, out var dp))
                {
                    dp = new MenuPermission { Name = $"{menu.Name} - {roleName}", MenuId = menu.Id, RoleId = role.Id };
                    _db.MenuPermissions.Add(dp);
                }

                dp.IsRead = allowed;
                // Write/delete/print flags are mirrored so the UI shows the same buttons (create leave, approve...);
                // the server (DemoGuardMiddleware) is what guarantees nothing is ever saved.
                // CRM demo: every action button is visible so prospects see the full feature set; nothing is ever saved.
                dp.IsWrite = allowed && (crm || src!.IsWrite);
                dp.IsDelete = allowed && (crm || src!.IsDelete);
                dp.IsPrint = allowed && (crm || src!.IsPrint);
                dp.UpdatedAt = now;
            }
            await _db.SaveChangesAsync();

            // Dedicated demo user (cannot be logged into with a password: random, never shown).
            var demoEmail = DemoController.DemoEmail(_config);
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == demoEmail);
            if (user == null)
            {
                user = new User
                {
                    Name = crm ? "Demo CRM" : "Demo HR",
                    Email = demoEmail,
                    Phone = crm ? "DEMO-CRM-0001" : "DEMO-HR-0001",
                    Password = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)),
                    IsActive = true,
                    IsSuper = false
                };
                _db.Users.Add(user);
                await _db.SaveChangesAsync();
            }

            // The branch must exist: the dashboard welcome card prints "role, branch" and the source role (e.g. Managing Director)
            // may have nobody assigned to take a branch from. Use the source role's branch, else the first real branch.
            var branchIds = await _db.Branches.AsNoTracking().OrderBy(b => b.Id).Select(b => b.Id).ToListAsync();
            var sourceBranch = await _db.UserRoles.AsNoTracking().Where(r => r.RoleId == source.Id).Select(r => r.BranchId).FirstOrDefaultAsync();
            int? branchId = sourceBranch.HasValue && branchIds.Contains(sourceBranch.Value) ? sourceBranch : (branchIds.Count > 0 ? branchIds[0] : sourceBranch);

            var existing = await _db.UserRoles.FirstOrDefaultAsync(r => r.UserId == user.Id && r.RoleId == role.Id);
            if (existing == null)
            {
                var assigner = await _db.Users.AsNoTracking().Where(u => u.IsSuper == true).Select(u => u.Id).FirstOrDefaultAsync();
                _db.UserRoles.Add(new UserRole
                {
                    UserId = user.Id,
                    RoleId = role.Id,
                    BranchId = branchId,
                    AssignBy = assigner,
                    AssignAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
                });
                await _db.SaveChangesAsync();
            }
            else if ((!existing.BranchId.HasValue || !branchIds.Contains(existing.BranchId.Value)) && branchIds.Count > 0)
            {
                // Repairs a demo user created earlier with a branch that does not exist.
                existing.BranchId = branchId;
                await _db.SaveChangesAsync();
            }
        }
    }
}
