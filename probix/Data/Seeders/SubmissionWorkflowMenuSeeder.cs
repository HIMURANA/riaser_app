using Microsoft.EntityFrameworkCore;
using ProBix.Entity.Auth;
using ProBix.Service;
using ProBix.Service.Submission;

namespace ProBix.Data.Seeders
{
    /// ONE-TIME: the call-center follow-up of public property submissions and the hand-off to a product person.
    /// Gated on the menu key "submission_follow_up": once it exists nothing here runs again, so later changes in
    /// Role Permission are never overwritten.
    ///
    /// Who gets what (copied from rows that already exist, so it matches how the company is set up today):
    ///   call center = roles that receive lead-form queries (ad_query_receive)  -> panel, auto-assign pool, send to onboarding
    ///   see everybody's follow-ups     = roles that see all form queries (ad_query_view_all)
    ///   product persons                = roles that work product follow-ups (follow_up)   -> onboarding tasks, can be chosen
    ///   admin roles                    = read/write on the call-center keys, read-only on onboarding tasks (so they are
    ///                                    not offered as a product person)
    public class SubmissionWorkflowMenuSeeder
    {
        private static readonly int[] AdminRoleIds = { 1, 2, 3, 30 };

        private record Def(string Key, string Name, string Icon, string? Route, int Serial, bool IsMenu, string Group);

        private static readonly Def[] Defs =
        {
            new(SubmissionKeys.FollowUp,         "Owner Follow-up",              "pi pi-phone",        "product/submission-follow-up", 25, true,  "customer_care"),
            new(SubmissionKeys.Receive,          "Receives Owner Submissions",   "pi pi-users",        null,                           26, false, "customer_care"),
            new(SubmissionKeys.ViewAll,          "See All Owner Follow-ups",     "pi pi-eye",          null,                           27, false, "customer_care"),
            new(SubmissionKeys.SendToOnboarding, "Send Owner to Onboarding",     "pi pi-send",         null,                           28, false, "customer_care"),
            new(SubmissionKeys.OnboardingTasks,  "Onboarding Tasks",             "pi pi-check-square", "product/onboarding-tasks",     8,  true,  "product_management"),
        };

        private readonly AppDbContext _db;

        public SubmissionWorkflowMenuSeeder(AppDbContext db) => _db = db;

        public async Task MigrateAsync()
        {
            if (await _db.Menus.AnyAsync(m => m.ContentKey == SubmissionKeys.FollowUp)) return;

            var groups = await _db.MenuGroups.ToDictionaryAsync(g => g.ContentKey, g => g.Id);
            if (!groups.ContainsKey("customer_care") || !groups.ContainsKey("product_management")) return;

            foreach (var d in Defs)
            {
                _db.Menus.Add(new Menu
                {
                    Name = d.Name, ContentKey = d.Key, Icon = d.Icon, Route = d.Route ?? "", SerialNo = d.Serial,
                    IsMenu = d.IsMenu, IsParent = d.IsMenu, GroupId = groups[d.Group],
                });
            }
            await _db.SaveChangesAsync();

            var callCenter = await WriteRolesAsync(AdQueryKeys.Receive);
            var seeAll = await WriteRolesAsync(AdQueryKeys.ViewAll);
            var productPersons = await WriteRolesAsync("follow_up");

            await GrantAsync(SubmissionKeys.FollowUp, write: callCenter.Concat(AdminRoleIds), readOnly: Array.Empty<int>());
            await GrantAsync(SubmissionKeys.Receive, write: callCenter, readOnly: Array.Empty<int>());
            await GrantAsync(SubmissionKeys.ViewAll, write: seeAll.Concat(AdminRoleIds), readOnly: Array.Empty<int>());
            await GrantAsync(SubmissionKeys.SendToOnboarding, write: callCenter.Concat(AdminRoleIds), readOnly: Array.Empty<int>());
            await GrantAsync(SubmissionKeys.OnboardingTasks, write: productPersons, readOnly: AdminRoleIds);
        }

        private Task<List<int>> WriteRolesAsync(string contentKey) =>
            (from p in _db.MenuPermissions where p.Menu!.ContentKey == contentKey && p.IsWrite select p.RoleId).Distinct().ToListAsync();

        private async Task GrantAsync(string key, IEnumerable<int> write, IEnumerable<int> readOnly)
        {
            var menu = await _db.Menus.FirstAsync(m => m.ContentKey == key);
            var roleNames = await _db.Roles.ToDictionaryAsync(r => r.Id, r => r.Name);
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var writeIds = write.Distinct().ToHashSet();

            foreach (var roleId in writeIds.Concat(readOnly).Distinct())
            {
                if (!roleNames.TryGetValue(roleId, out var roleName)) continue;
                var p = await _db.MenuPermissions.FirstOrDefaultAsync(x => x.MenuId == menu.Id && x.RoleId == roleId);
                if (p == null)
                {
                    p = new MenuPermission { MenuId = menu.Id, RoleId = roleId, Name = $"{menu.Name} - {roleName}" };
                    _db.MenuPermissions.Add(p);
                }
                p.IsRead = true;
                p.IsWrite = writeIds.Contains(roleId);
                p.IsDelete = false;
                p.IsPrint = true;
                p.UpdatedAt = now;
            }
            await _db.SaveChangesAsync();
        }
    }
}
