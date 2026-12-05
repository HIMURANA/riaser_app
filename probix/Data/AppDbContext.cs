using Microsoft.EntityFrameworkCore;
using ProBix.Entity;
using ProBix.Entity.Auth;
using ProBix.Entity.Commission;
using ProBix.Entity.Demo;
using ProBix.Entity.Employee;
using ProBix.Entity.Lead;
using ProBix.Entity.Leave;
using ProBix.Entity.Media;
using ProBix.Entity.Master;
using ProBix.Entity.Messaging;
using ProBix.Entity.Notification;
using ProBix.Entity.Payroll;
using ProBix.Entity.Product;
using ProBix.Entity.Recruitment;
using ProBix.Entity.Sale;
using ProBix.Entity.Submission;
using ProBix.Entity.TimeClock;
using ProBix.Entity.Website;
using System.Security.Claims;

namespace ProBix.Data
{
    public class AppDbContext : DbContext
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        public AppDbContext(DbContextOptions dbContextOptions, IHttpContextAccessor httpContextAccessor) : base(dbContextOptions)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            // Try get user from claims (JWT or cookie auth)
            var userIdClaim = _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            int userId;

            if (!int.TryParse(userIdClaim, out userId))
            {
                // Fallback: Get an admin user from the DB
                userId = await Users
                    .Where(u => u.IsSuper == true)
                    .Select(u => u.Id)
                    .FirstOrDefaultAsync(cancellationToken);

                // Optional: fallback to "0" if no admin found
                if (userId == 0)
                    userId = 0;
            }

            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var entries = ChangeTracker.Entries<BaseEntity>();

            foreach (var entry in entries)
            {
                if (entry.State == EntityState.Added)
                {
                    entry.Entity.CreatedAt = now;

                    // Preserve explicit CreatedBy set by caller (e.g. Assign API)
                    // Only set automatic CreatedBy when value is 0 (unset)
                    if (entry.Entity.CreatedBy == 0)
                    {
                        entry.Entity.CreatedBy = userId;
                    }
                }

                if (entry.State == EntityState.Modified)
                {
                    entry.Entity.UpdatedAt = now;
                    entry.Entity.UpdatedBy = userId;
                }
            }

            return await base.SaveChangesAsync(cancellationToken);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Default value for ProductType
            modelBuilder.Entity<ProductBasicInfo>()
                .Property(p => p.ProductType)
                .HasDefaultValue(ProductType.Secondary);

            modelBuilder.Entity<ProductBasicInfo>()
                .HasOne(p => p.MeasurementUnit)
                .WithMany().HasForeignKey(p => p.MeasurementUnitId)
                .OnDelete(DeleteBehavior.NoAction);

            //modelBuilder.Entity<ProductBasicInfo>()
            //    .HasOne(p => p.LandMouUnit)
            //    .WithMany()
            //    .HasForeignKey(p => p.landMouUnitId)
            //    .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<ProductFeature>()
               .Property(p => p.Flooring)
               .HasDefaultValue(Flooring.Tiles);

            // A hiring step can only be removed once no candidate has progress on it (the controller reports this clearly).
            modelBuilder.Entity<CandidateStep>()
                .HasOne(x => x.HiringStep)
                .WithMany()
                .HasForeignKey(x => x.HiringStepId)
                .OnDelete(DeleteBehavior.Restrict);

            // Automatically apply all IEntityTypeConfiguration classes
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

            // PostgreSQL compares text case-sensitively; the old SQL Server database used a case-insensitive
            // collation, and searches, email/phone matching and unique indexes rely on that. Every string column
            // is therefore stored as citext (case-insensitive text). This runs last so it overrides any
            // column type set by attributes or configuration classes.
            modelBuilder.HasPostgresExtension("citext");
            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            {
                foreach (var property in entityType.GetProperties().Where(p => p.ClrType == typeof(string)))
                {
                    property.SetColumnType("citext");
                }
            }
        }

        public DbSet<Department> Departments { get; set; }
        public DbSet<Branch> Branches { get; set; }
        public DbSet<City> Cities { get; set; }
        public DbSet<Area> Areas { get; set; }
        public DbSet<Zone> Zones { get; set; }
        public DbSet<MeasurementUnit> MeasurementUnits { get; set; }
        public DbSet<DeveloperCompany> DeveloperCompanies { get; set; }
        public DbSet<LeadSource> LeadSources { get; set; }

        public DbSet<User> Users { get; set; }
        public DbSet<UserOtp> UserOtps { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<UserRole> UserRoles { get; set; }
        public DbSet<MenuGroup> MenuGroups { get; set; }
        public DbSet<Menu> Menus { get; set; }
        public DbSet<MenuPermission> MenuPermissions { get; set; }

        public DbSet<PersonalInfo> PersonalInfos { get; set; }
        public DbSet<Education> Educations { get; set; }
        public DbSet<JobExperience> JobExperiences { get; set; }
        public DbSet<Resignation> Resignations { get; set; }

        // Recruitment
        public DbSet<JobCircular> JobCirculars { get; set; }
        public DbSet<Candidate> Candidates { get; set; }
        public DbSet<HiringStep> HiringSteps { get; set; }
        public DbSet<CandidateStep> CandidateSteps { get; set; }
        public DbSet<CandidateMessage> CandidateMessages { get; set; }
        public DbSet<CandidateLetter> CandidateLetters { get; set; }
        public DbSet<EmailIntakeLog> EmailIntakeLogs { get; set; }

        public DbSet<PropertyType> PropertyType { get; set; }
        public DbSet<PropertySubmission> PropertySubmissions { get; set; }
        public DbSet<PropertySubmissionImage> PropertySubmissionImages { get; set; }
        public DbSet<PropertySubmissionHistory> PropertySubmissionHistory { get; set; }
        public DbSet<PropertyInquiry> PropertyInquiries { get; set; }

        public DbSet<ProductBasicInfo> ProductBasicInfo { get; set; }
        public DbSet<ProductFeature> ProductFeature { get; set; }
        public DbSet<ProductPrice> ProductPrice { get; set; }
        public DbSet<ProductOnboardActivity> ProductOnboardActivities { get; set; }
        public DbSet<ProductImageVideo> ProductImageVideo { get; set; }
        public DbSet<ProductFollowUp> ProductFollowUp { get; set; }

        // Media production & ad campaigns
        public DbSet<MediaRequest> MediaRequests { get; set; }
        public DbSet<MediaRequestLog> MediaRequestLogs { get; set; }
        public DbSet<MediaEditTask> MediaEditTasks { get; set; }
        public DbSet<MediaWorkItem> MediaWorkItems { get; set; }
        public DbSet<MediaPublishTask> MediaPublishTasks { get; set; }
        public DbSet<AdCampaign> AdCampaigns { get; set; }
        public DbSet<AdPerformanceDaily> AdPerformanceDaily { get; set; }

        public DbSet<Conversation> Conversations { get; set; }
        public DbSet<Message> Messages { get; set; }
        public DbSet<MessageAttachment> MessageAttachments { get; set; }
        public DbSet<MessageReadReceipt> MessageReadReceipts { get; set; }
        public DbSet<UserConnection> UserConnections { get; set; }
        public DbSet<Notice> Notices { get; set; }
        public DbSet<Notification> Notifications { get; set; }

        public DbSet<Lead> Leads { get; set; }
        public DbSet<ClientInformation> ClientInformation { get; set; }
        public DbSet<ClientRequirment> ClientRequirments { get; set; }
        public DbSet<LeadActivity> LeadActivities { get; set; }
        public DbSet<LeadFollowUp> LeadFollowUp { get; set; }
        public DbSet<LeadRegistration> LeadRegistrations { get; set; }
        public DbSet<ProBix.Entity.Messaging.WhatsAppConversation> WhatsAppConversations { get; set; }
        public DbSet<ProBix.Entity.Messaging.WhatsAppMessage> WhatsAppMessages { get; set; }
        public DbSet<AdQuery> AdQueries { get; set; }
        public DbSet<AdQueryActivity> AdQueryActivities { get; set; }
        public DbSet<LeadFollowUpSla> LeadFollowUpSla { get; set; }
        public DbSet<LeadJunkRequest> LeadJunkRequests { get; set; }

        public DbSet<TimeClock> TimeClock { get; set; }
        public DbSet<TimeClockEvent> TimeClockEvent { get; set; }
        public DbSet<TimeClockEditLog> TimeClockEditLogs { get; set; }
        public DbSet<TimeClockSettings> TimeClockSettings { get; set; }
        public DbSet<DevicePunchLog> DevicePunchLogs { get; set; }
        public DbSet<IClockRequestLog> IClockRequestLogs { get; set; }
        public DbSet<ManualPunchRequest> ManualPunchRequests { get; set; }
        public DbSet<WhatsAppReportSettings> WhatsAppReportSettings { get; set; }
        public DbSet<Holiday> Holidays { get; set; }

        public DbSet<Leave> leaves { get; set; }
        public DbSet<LeaveBalance> LeaveBalances { get; set; }
        public DbSet<LeaveType> LeaveTypes { get; set; }

        // Payroll
        public DbSet<PayHeadType> PayHeadTypes { get; set; }
        public DbSet<SalaryStructure> SalaryStructures { get; set; }
        public DbSet<SalaryStructureItem> SalaryStructureItems { get; set; }
        public DbSet<EmployeeSalary> EmployeeSalaries { get; set; }
        public DbSet<PayrollAdjustment> PayrollAdjustments { get; set; }
        public DbSet<PayrollRun> PayrollRuns { get; set; }
        public DbSet<Payslip> Payslips { get; set; }
        public DbSet<PayslipLine> PayslipLines { get; set; }

        public DbSet<CommissionRule> CommissionRules { get; set; }
        public DbSet<SalesCountTier> SalesCountTiers { get; set; }
        public DbSet<LandProfitBonusTier> LandProfitBonusTiers { get; set; }
        public DbSet<MonthlyTarget> MonthlyTargets { get; set; }
        public DbSet<ProBix.Entity.Sale.Sale> Sales { get; set; }
        public DbSet<SaleExpense> SaleExpenses { get; set; }
        public DbSet<SaleIndividualCommission> SaleIndividualCommissions { get; set; }
        public DbSet<SaleMarketingPerson> SaleMarketingPersons { get; set; }
        public DbSet<SaleSupportStaffPerson> SaleSupportStaffPersons { get; set; }
        public DbSet<SaleCommissionEntry> SaleCommissionEntries { get; set; }

        // Website Management (32 Features)
        public DbSet<BannerSection> BannerSections { get; set; }
        public DbSet<HeroSettings> HeroSettings { get; set; }
        public DbSet<HeroSlide> HeroSlides { get; set; }
        public DbSet<SiteSection> SiteSections { get; set; }
        public DbSet<SiteSettings> SiteSettings { get; set; }
        public DbSet<NavItem> NavItems { get; set; }
        public DbSet<PageMeta> PageMetas { get; set; }
        public DbSet<TextOverride> TextOverrides { get; set; }
        public DbSet<SiteBlock> SiteBlocks { get; set; }
        public DbSet<AreaHighlight> AreaHighlights { get; set; }
        public DbSet<PropertyTag> PropertyTags { get; set; }
        public DbSet<Testimonial> Testimonials { get; set; }
        public DbSet<Project> Projects { get; set; }
        public DbSet<ProjectInquiry> ProjectInquiries { get; set; }
        public DbSet<ServiceRequest> ServiceRequests { get; set; }
        public DbSet<HowItWork> HowItWorks { get; set; }
        public DbSet<CustomerExperience> CustomerExperiences { get; set; }
        public DbSet<Faq> Faqs { get; set; }
        public DbSet<BlogBanner> BlogBanners { get; set; }
        public DbSet<BlogCategory> BlogCategories { get; set; }
        public DbSet<BlogPost> BlogPosts { get; set; }
        public DbSet<BlogComment> BlogComments { get; set; }
        public DbSet<AreaGuideList> AreaGuideLists { get; set; }
        public DbSet<AreaGuideOption> AreaGuideOptions { get; set; }
        public DbSet<AreaGuideDetail> AreaGuideDetails { get; set; }
        public DbSet<GuideList> GuideLists { get; set; }
        public DbSet<GuideDetail> GuideDetails { get; set; }
        public DbSet<Partner> Partners { get; set; }
        public DbSet<LoanInstruction> LoanInstructions { get; set; }
        public DbSet<Interior> Interiors { get; set; }
        public DbSet<InteriorInfo> InteriorInfos { get; set; }
        public DbSet<WhatWeProvide> WhatWeProvides { get; set; }
        public DbSet<InteriorFaq> InteriorFaqs { get; set; }
        public DbSet<JustCallAway> JustCallAways { get; set; }
        public DbSet<InteriorGallery> InteriorGalleries { get; set; }
        public DbSet<AboutUs> AboutUs { get; set; }
        public DbSet<WhyUs> WhyUs { get; set; }
        public DbSet<GalleryAlbum> GalleryAlbums { get; set; }
        public DbSet<AboutUsGallery> AboutUsGalleries { get; set; }
        public DbSet<CareerPage> CareerPages { get; set; }
        public DbSet<Job> Jobs { get; set; }
        public DbSet<JobCv> JobCvs { get; set; }
        public DbSet<CvBank> CvBanks { get; set; }
        public DbSet<ContactPage> ContactPages { get; set; }
        public DbSet<ContactForm> ContactForms { get; set; }
        public DbSet<AddPropertyForm> AddPropertyForms { get; set; }
        public DbSet<LoanBenefit> LoanBenefits { get; set; }
        public DbSet<LoanBank> LoanBanks { get; set; }
        public DbSet<LoanApply> LoanApplies { get; set; }
        public DbSet<PropertyAd> PropertyAds { get; set; }
        public DbSet<PropertyAdProduct> PropertyAdProducts { get; set; }
        public DbSet<OurTeam> OurTeams { get; set; }
        public DbSet<RequestPropertyForm> RequestPropertyForms { get; set; }
        public DbSet<PrivacyPolicy> PrivacyPolicies { get; set; }

        // Messaging - SMS
        public DbSet<SmsCampaign> SmsCampaigns { get; set; }
        public DbSet<SmsRecipientGroup> SmsRecipientGroups { get; set; }
        public DbSet<RecipientGroupClient> RecipientGroupClients { get; set; }
        public DbSet<SmsHistory> SmsHistories { get; set; }

        // Read-only HR demo access requests
        public DbSet<DemoRequest> DemoRequests { get; set; }

    }
}
