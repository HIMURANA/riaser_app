namespace ProBix.Service.Access
{
    /// <summary>
    /// Content keys used for server-side access decisions. Which roles hold them, with which flags
    /// (read / write / delete / print) and which data scope, lives in the database (menu_permission) and is
    /// edited in the Role Permission screen. Code only names the key; it never names a role, department or level.
    ///
    /// Keys below the "permission-only" line have no screen of their own: they are menu rows with IsMenu = false
    /// (created by <see cref="Data.Seeders.AccessKeySeeder"/>), grouped under "Access Rules" in the permission screen.
    /// </summary>
    public static class AccessKeys
    {
        // ── existing screens whose data scope (own / branch / all) is honoured ──
        public const string LeadManage = "lead_manage";
        public const string LeadReport = "lead_report";
        public const string SalesReport = "sales_report";
        public const string ProductReport = "product_report";
        public const string LeadFollowUpSla = "lead_follow_up_sla";
        public const string LeadFollowUpSpeed = "lead_follow_up_speed";
        public const string ManageProduct = "manage_product";
        /// Keys whose data scope the code reads. Only these show the Rows (own / branch / all) choice in Role Permission.
        /// lead_manage and manage_product scope the lead / property lists even when their "See" flag is off.
        public static readonly IReadOnlyList<string> ScopedKeys = new[] { LeadManage, ManageProduct, LeadReport, SalesReport, ProductReport, LeadFollowUpSla, LeadFollowUpSpeed };

        public const string RolePermission = "role_permission";
        public const string UserManagement = "user_management";
        public const string RoleManagement = "role_management";

        // ── permission-only keys: capabilities ──
        public const string MasterData = "master_data";
        public const string LeadAccess = "lead_access";
        public const string LeadSupervise = "lead_supervise";
        public const string HrEmployeeRecords = "hr_employee_records";
        public const string HrNoticeManage = "hr_notice_manage";
        public const string HrResignationManage = "hr_resignation_manage";
        public const string HrPayrollManage = "hr_payroll_manage";
        public const string PasswordResetOthers = "password_reset_others";
        public const string CommissionManage = "commission_manage";
        public const string SaleManage = "sale_manage";
        public const string ProductOnboardApprove = "product_onboard_approve";
        public const string ProductAccess = "product_access";
        public const string ProductEdit = "product_edit";
        public const string ProductFollowUp = "product_follow_up_work";
        public const string AssignLead = "assign_lead";
        public const string WebsiteUpload = "website_upload";
        public const string AttendanceSheet = "attendance_sheet";
        public const string AttendanceOverview = "attendance_overview";
        public const string LeaveApproval = "leave_approval";
        public const string LeaveOverview = "leave_overview";

        // ── business lines: a role sees only leads / products / reports of the lines it holds (read) ──
        public const string PurposeSell = "purpose_sell";
        public const string PurposeRent = "purpose_rent";
        public const string PurposeLand = "purpose_land";
        public static readonly IReadOnlyDictionary<string, Entity.Product.PurposeType> PurposeKeys =
            new Dictionary<string, Entity.Product.PurposeType>(StringComparer.OrdinalIgnoreCase)
            {
                [PurposeSell] = Entity.Product.PurposeType.Sell,
                [PurposeRent] = Entity.Product.PurposeType.Rent,
                [PurposeLand] = Entity.Product.PurposeType.Land,
            };

        // ── workflow steps ("step forward"): a role may move a record to a step only when it holds the step's key (write) ──
        public const string LeadStagePrefix = "lead_stage_";
        public const string ProductStepPrefix = "product_step_";

        /// Lead stages a user sets through PUT api/Lead/progress (assign / transfer use <see cref="AssignLead"/>).
        public static readonly IReadOnlyList<(LeadActivityStatus Status, string Key, string Name)> LeadStages = new[]
        {
            (LeadActivityStatus.KYC, LeadStagePrefix + "kyc", "Lead step: move to KYC"),
            (LeadActivityStatus.Prospect, LeadStagePrefix + "prospect", "Lead step: move to Prospect"),
            (LeadActivityStatus.HighProspect, LeadStagePrefix + "high_prospect", "Lead step: move to High prospect"),
            (LeadActivityStatus.Token, LeadStagePrefix + "token", "Lead step: move to Token"),
            (LeadActivityStatus.Registration, LeadStagePrefix + "registration", "Lead step: move to Registration"),
            (LeadActivityStatus.Hold, LeadStagePrefix + "hold", "Lead step: put on Hold"),
            (LeadActivityStatus.Junk, LeadStagePrefix + "junk", "Lead step: mark Junk directly (without a junk request)"),
        };

        /// Product onboarding steps set through PUT api/Product/onboard-activity.
        public static readonly IReadOnlyList<(ProductOnboardStatus Status, string Key, string Name)> ProductSteps = new[]
        {
            (ProductOnboardStatus.DataCollect, ProductStepPrefix + "data_collect", "Product step: data collected"),
            (ProductOnboardStatus.ApproveForListing, ProductStepPrefix + "approve_listing", "Product step: approve for listing"),
            (ProductOnboardStatus.AddFeatureAndAmenities, ProductStepPrefix + "features", "Product step: features & amenities done"),
            (ProductOnboardStatus.AddPricingAndCommission, ProductStepPrefix + "pricing", "Product step: pricing & commission done"),
            (ProductOnboardStatus.VisualDone, ProductStepPrefix + "visual", "Product step: visuals done"),
            (ProductOnboardStatus.MouDone, ProductStepPrefix + "mou", "Product step: MOU done"),
            (ProductOnboardStatus.OnboardRequest, ProductStepPrefix + "onboard_request", "Product step: request onboarding"),
            (ProductOnboardStatus.ApproveOnboard, ProductStepPrefix + "approve_onboard", "Product step: approve onboarding"),
            (ProductOnboardStatus.RejectListing, ProductStepPrefix + "reject_listing", "Product step: reject listing"),
            (ProductOnboardStatus.RejectOnboard, ProductStepPrefix + "reject_onboard", "Product step: reject onboarding"),
            (ProductOnboardStatus.SoldOut, ProductStepPrefix + "sold_out", "Product step: mark sold out"),
        };

        public static string? LeadStageKey(LeadActivityStatus status) => LeadStages.FirstOrDefault(s => s.Status == status).Key;
        public static string? ProductStepKey(ProductOnboardStatus status) => ProductSteps.FirstOrDefault(s => s.Status == status).Key;

        // ── permission-only keys: user pools (who appears in a team / assignee list) ──
        public const string PoolPrefix = "pool_";
        public static bool IsPool(string key) => key.StartsWith(PoolPrefix, StringComparison.OrdinalIgnoreCase);
        public const string PoolSalesAdvisor = "pool_sales_advisor";
        public const string PoolCustomerCare = "pool_customer_care";
        public const string PoolQcSupervisor = "pool_qc_supervisor";
        public const string PoolDataCollector = "pool_data_collector";
        public const string PoolProductAdvisor = "pool_product_advisor";
        public const string PoolProductTeam = "pool_product_team";
        public const string PoolMarketing = "pool_marketing";
        public const string PoolHr = "pool_hr";

        /// Name shown in the Role Permission screen for every permission-only key.
        /// (A lazy property: it is built from lists declared further down, which a static field initializer here would see as null.)
        public static IReadOnlyList<(string Key, string Name)> PermissionOnly => _permissionOnly ??= BuildPermissionOnly();
        private static IReadOnlyList<(string Key, string Name)>? _permissionOnly;

        private static IReadOnlyList<(string Key, string Name)> BuildPermissionOnly() => Fixed
            .Concat(new[]
            {
                (PurposeSell, "Business line: Sale (see sale leads, products, reports)"),
                (PurposeRent, "Business line: Rent (see rent leads, products, reports)"),
                (PurposeLand, "Business line: Land (see land leads, products, reports)"),
                (ProductAccess, "Products: open the product module (lists, details, pickers)"),
                (ProductEdit, "Products: edit property info, features and prices"),
                (ProductFollowUp, "Products: add / complete product follow-ups"),
                (WebsiteUpload, "Website: upload / delete website images"),
            })
            .Concat(LeadStages.Select(s => (s.Key, s.Name)))
            .Concat(ProductSteps.Select(s => (s.Key, s.Name)))
            .ToList();

        private static readonly (string Key, string Name)[] Fixed =
        {
            (MasterData, "Master data: add / edit / delete branches, cities, areas, departments, ..."),
            (LeadAccess, "Leads: open the lead module"),
            (LeadSupervise, "Leads: supervise (junk any lead, see & decide all junk requests)"),
            (HrEmployeeRecords, "HR: view / edit other employees' records"),
            (HrNoticeManage, "HR: manage notices"),
            (HrResignationManage, "HR: manage resignations"),
            (HrPayrollManage, "HR: payroll, salaries, pay heads, adjustments"),
            (PasswordResetOthers, "Users: change other users' passwords"),
            (CommissionManage, "Sales: manage commission rules, tiers and targets"),
            (SaleManage, "Sales: manage sales"),
            (ProductOnboardApprove, "Products: approve onboarding"),
            (PoolSalesAdvisor, "Team: sales advisor (receives leads, own-panel rules)"),
            (PoolCustomerCare, "Team: customer care"),
            (PoolQcSupervisor, "Team: QC supervisor"),
            (PoolDataCollector, "Team: data collector"),
            (PoolProductAdvisor, "Team: product advisor"),
            (PoolProductTeam, "Team: product department"),
            (PoolMarketing, "Team: marketing"),
            (PoolHr, "Team: HR (receives HR notifications)"),
        };
    }
}
