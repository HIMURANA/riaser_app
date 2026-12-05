using Microsoft.EntityFrameworkCore;
using ProBix.Entity.Payroll;

namespace ProBix.Data.Seeders
{
    public class DbSeeder
    {
        private readonly AppDbContext _db;

        public DbSeeder(AppDbContext db)
        {
            _db = db;
        }

        public async Task SeedAsync()
        {
            await SeedMenuGroups();
            await SeedMenus();

            // one-time: make the Website Management sidebar match the public website (see WebsiteMenuSeeder)
            var websiteMenus = new WebsiteMenuSeeder(_db);
            var websiteMenuPlan = await websiteMenus.MigrateAsync();
            // one-time: Site Setup screens (settings / navigation / page texts), legacy screens out
            websiteMenuPlan.AddRange(await new WebsiteSiteMenuSeeder(_db).MigrateAsync());
            // one-time: the website groups mirror the six site header menus; new "Texts" screens
            var groupsSeeder = new WebsiteGroupsSeeder(_db);
            websiteMenuPlan.AddRange(await groupsSeeder.MigrateAsync());
            // one-time: ONE group "Website" with folders (header menu > content group > screens) and a Banners screen per menu
            var treeSeeder = new WebsiteTreeSeeder(_db);
            websiteMenuPlan.AddRange(await treeSeeder.MigrateAsync());
            // one-time: Onboarded Properties screen
            var extrasSeeder = new WebsiteExtrasSeeder(_db);
            await extrasSeeder.MigrateAsync();
            // one-time: Media & Marketing group (shoot requests, PI code, editing, ad campaigns)
            var mediaSeeder = new MediaMenuSeeder(_db);
            await mediaSeeder.MigrateAsync();

            var permissionSeeder = new MenuPermissionSeeder(_db);
            await permissionSeeder.SeedAsync();
            await mediaSeeder.GrantAsync();
            // one-time: lead-form query screens (call center), granted to the roles that assign leads
            await new AdQueryMenuSeeder(_db).MigrateAsync();
            // one-time: owner follow-up panel (call center) + onboarding tasks (product persons) for public property submissions
            await new SubmissionWorkflowMenuSeeder(_db).MigrateAsync();
            // one-time: Marketing Report + the team calendar for every marketing role
            await new MarketingReportSeeder(_db).MigrateAsync();
            // one-time: Owner Report (owners who want to list a property, from first call to property added)
            await new OwnerReportMenuSeeder(_db).MigrateAsync();
            await new ManagementReportMenuSeeder(_db).MigrateAsync();
            // one-time: Registered Products screen (lead registrations with amount + commission)
            await new LeadRegistrationMenuSeeder(_db).MigrateAsync();
            // one-time: WhatsApp Inbox (staff chat with customers, live)
            await new WhatsAppInboxMenuSeeder(_db).MigrateAsync();
            // one-time: Junk Requests panel (call center approves a seller's junk request or reassigns the lead)
            await new LeadJunkRequestMenuSeeder(_db).MigrateAsync();

            await websiteMenus.InheritPermissionsAsync(websiteMenuPlan);
            await groupsSeeder.GrantAsync();
            await treeSeeder.GrantAsync();
            await extrasSeeder.GrantAsync();
            // one-time: Content Health screen (read-only diagnostics)
            var healthSeeder = new WebsiteHealthMenuSeeder(_db);
            await healthSeeder.MigrateAsync();
            await healthSeeder.GrantAsync();

            await SeedPayrollDefaults();
            await SeedCommissionPayHeadType();
        }

        private async Task SeedMenuGroups()
        {
            await using var tx = await _db.Database.BeginTransactionAsync();

            await _db.Database.ExecuteSqlRawAsync(
                "SET IDENTITY_INSERT dbo.menu_group ON"
            );

            foreach (var group in SeedData.MenuGroups)
            {
                bool exists = await _db.MenuGroups.AnyAsync(x => x.Id == group.Id);
                if (!exists)
                    _db.MenuGroups.Add(group);
            }

            await _db.SaveChangesAsync();

            await _db.Database.ExecuteSqlRawAsync(
                "SET IDENTITY_INSERT dbo.menu_group OFF"
            );

            await tx.CommitAsync();
        }

        private async Task SeedMenus()
        {
            await using var tx = await _db.Database.BeginTransactionAsync();

            await _db.Database.ExecuteSqlRawAsync(
                "SET IDENTITY_INSERT dbo.menus ON"
            );

            foreach (var menu in SeedData.Menus)
            {
                bool exists = await _db.Menus.AnyAsync(x => x.Id == menu.Id);
                if (!exists)
                    _db.Menus.Add(menu);
            }

            // One-time rename: menu rows are otherwise insert-only (never synced from SeedData once
            // created), so a display-name change here needs an explicit, narrowly-targeted patch —
            // only applied while the name still matches the old default, so it never overwrites an
            // admin's manual rename via Menu Management.
            var timeClockSettingsMenu = await _db.Menus.FirstOrDefaultAsync(x => x.Id == 115 && x.Name == "Time Clock Settings");
            if (timeClockSettingsMenu != null)
                timeClockSettingsMenu.Name = "Attendance & Payroll Settings";

            // The page is now an overview of all employees (totals, branches, departments), not just user administration.
            var employeeOverviewMenu = await _db.Menus.FirstOrDefaultAsync(x => x.Id == 3 && x.Name == "User Management");
            if (employeeOverviewMenu != null)
                employeeOverviewMenu.Name = "Employee Overview";

            // "Email Intake" didn't say what the page is for; it lists applications that arrive by email.
            var emailApplicationsMenu = await _db.Menus.FirstOrDefaultAsync(x => x.Id == 406 && x.Name == "Email Intake");
            if (emailApplicationsMenu != null)
                emailApplicationsMenu.Name = "Email Applications";

            await _db.SaveChangesAsync();

            await _db.Database.ExecuteSqlRawAsync(
                "SET IDENTITY_INSERT dbo.menus OFF"
            );

            await tx.CommitAsync();
        }

        /// One-time seed of the 9 reserved pay head types + the company default 60/20/10/10
        /// salary structure. Idempotent via a simple "table is empty" check — unlike the
        /// fixed-id Menu/MenuGroup lists above, these are just a sensible starting point
        /// that HR immediately owns and can edit afterward via the UI.
        private async Task SeedPayrollDefaults()
        {
            if (await _db.PayHeadTypes.AnyAsync()) return;

            var basic = new PayHeadType { Name = "Basic", Category = EPayHeadCategory.Allowance, CalculationType = EPayHeadCalculationType.Percentage, DefaultPercentage = 60, IsSystemReserved = true, SortOrder = 1 };
            var houseRent = new PayHeadType { Name = "House Rent", Category = EPayHeadCategory.Allowance, CalculationType = EPayHeadCalculationType.Percentage, DefaultPercentage = 20, IsSystemReserved = true, SortOrder = 2 };
            var transport = new PayHeadType { Name = "Transport", Category = EPayHeadCategory.Allowance, CalculationType = EPayHeadCalculationType.Percentage, DefaultPercentage = 10, IsSystemReserved = true, SortOrder = 3 };
            var medical = new PayHeadType { Name = "Medical", Category = EPayHeadCategory.Allowance, CalculationType = EPayHeadCalculationType.Percentage, DefaultPercentage = 10, IsSystemReserved = true, SortOrder = 4 };

            var absent = new PayHeadType { Name = "Absent", Category = EPayHeadCategory.Deduction, CalculationType = EPayHeadCalculationType.SystemComputed, IsSystemReserved = true, SortOrder = 1 };
            var late = new PayHeadType { Name = "Late", Category = EPayHeadCategory.Deduction, CalculationType = EPayHeadCalculationType.SystemComputed, IsSystemReserved = true, SortOrder = 2 };
            var penalty = new PayHeadType { Name = "Penalty", Category = EPayHeadCategory.Deduction, CalculationType = EPayHeadCalculationType.Manual, IsSystemReserved = true, SortOrder = 3 };
            var advanceAdjustment = new PayHeadType { Name = "Advance Adjustment", Category = EPayHeadCategory.Deduction, CalculationType = EPayHeadCalculationType.Manual, IsSystemReserved = true, SortOrder = 4 };
            var others = new PayHeadType { Name = "Others", Category = EPayHeadCategory.Deduction, CalculationType = EPayHeadCalculationType.Manual, IsSystemReserved = true, SortOrder = 5 };

            _db.PayHeadTypes.AddRange(basic, houseRent, transport, medical, absent, late, penalty, advanceAdjustment, others);
            await _db.SaveChangesAsync();

            var defaultStructure = new SalaryStructure { Name = "Company Default", UserId = null, IsDefault = true, IsActive = true };
            _db.SalaryStructures.Add(defaultStructure);
            await _db.SaveChangesAsync();

            _db.SalaryStructureItems.AddRange(
                new SalaryStructureItem { SalaryStructureId = defaultStructure.Id, PayHeadTypeId = basic.Id, Percentage = 60, SortOrder = 1 },
                new SalaryStructureItem { SalaryStructureId = defaultStructure.Id, PayHeadTypeId = houseRent.Id, Percentage = 20, SortOrder = 2 },
                new SalaryStructureItem { SalaryStructureId = defaultStructure.Id, PayHeadTypeId = transport.Id, Percentage = 10, SortOrder = 3 },
                new SalaryStructureItem { SalaryStructureId = defaultStructure.Id, PayHeadTypeId = medical.Id, Percentage = 10, SortOrder = 4 }
            );
            await _db.SaveChangesAsync();
        }

        /// Separate from SeedPayrollDefaults (which is a one-time, "table is empty" seed) since this
        /// pay head type was introduced after that guard had already been satisfied on existing databases.
        /// Idempotent via a name-based existence check so it also backfills into already-seeded DBs.
        private async Task SeedCommissionPayHeadType()
        {
            var exists = await _db.PayHeadTypes.AnyAsync(t => t.Name == "Commission" && t.Category == EPayHeadCategory.Allowance);
            if (exists) return;

            _db.PayHeadTypes.Add(new PayHeadType
            {
                Name = "Commission",
                Category = EPayHeadCategory.Allowance,
                CalculationType = EPayHeadCalculationType.SystemComputed,
                IsSystemReserved = true,
                SortOrder = 5
            });
            await _db.SaveChangesAsync();
        }
    }
}
