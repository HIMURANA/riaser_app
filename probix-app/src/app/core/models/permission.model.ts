export type PermissionType = 'read' | 'write' | 'delete' | 'print';

export interface FlatMenuPermission {
    content_key: string;
    is_read: boolean;
    is_write: boolean;
    is_delete: boolean;
    is_print: boolean;
    is_menu: boolean;
}

export enum PermissionEnum {
    Read = 'read',
    Write = 'write',
    Delete = 'delete',
    Print = 'print'
}

export enum ContentKeyEnum {
    // Dashboard
    Dashboard = 'dashboard',

    // Product
    ProductList = 'product_list',

    // Administrator
    UserManagement = 'user_management',

    // Data Collector
    DcForm = 'dc_form',
    PropertyListing = 'property_listing',
    RejectedListing = 'rejected_listing',
    ListingApproval = 'listing_approval',
    MangeProduct = 'manage_product',
    UpcomingProductFollowUp = 'upcoming_product_follow_up',
    // Public property submissions (from the website): view/edit, assign, convert
    PropertySubmissions = 'property_submissions',
    PropertySubmissionAssign = 'property_submission_assign',
    PropertySubmissionConvert = 'property_submission_convert',
    // Owner follow-up (call center) and onboarding hand-off
    SubmissionFollowUp = 'submission_follow_up',
    SubmissionFollowUpViewAll = 'submission_follow_up_view_all',
    PropertySubmissionSendOnboarding = 'property_submission_send_onboarding',
    OnboardingTasks = 'onboarding_tasks',
    OwnerReport = 'owner_report',
    ManagementReport = 'management_report',
    // Enquiries sent from public property pages
    PropertyInquiries = 'property_inquiries',

    // Lead
    NewLead = 'lead_add',
    LeadMange = 'lead_manage',
    LeadFollowUp = 'lead_follow_up',
    UpcomingLeadFollowUp = 'upcoming_lead_follow_up',
    LeadFollowUpSpeed = 'lead_follow_up_speed',
    LeadRegistrations = 'lead_registrations',
    WhatsAppInbox = 'whatsapp_inbox',
    JunkRequest = 'junk_request',
    JunkLead = 'junk_lead',
    AssignLead = 'assign_lead',

    // Product Management
    FollowUp = 'follow_up',
    Onboard = 'onboard',
    ProductRequisition = 'product_requisition',
    SoldOut = 'sold_out',
    RejectedOnboard = 'rejected_onboard',

    // Lead-form queries (call center)
    AdQuery = 'ad_query',
    AdQueryAssign = 'ad_query_assign',
    AdQueryConvert = 'ad_query_convert',
    AdQueryReceive = 'ad_query_receive',
    AdQueryViewAll = 'ad_query_view_all',
    MarketingReport = 'marketing_report',

    // Media & Marketing
    MediaRequest = 'media_request',
    MediaShootApproval = 'media_shoot_approval',
    MediaPiCode = 'media_pi_code',
    MediaEditPhoto = 'media_edit_photo',
    MediaEditVideo = 'media_edit_video',
    AdCampaign = 'ad_campaign',
    MediaCalendar = 'media_calendar',

    // Settings
    Settings = 'settings',

    AttendanceSheet = 'attendance_sheet',
    AttendanceOverview = 'attendance_overview',
    AttendanceReport = 'attendance_report',

    // Website Management
    WebsiteFaq = 'website_faq',
    WebsiteHowItWorks = 'website_how_it_works',
    WebsiteCustomerExperience = 'website_customer_experience',
    WebsiteBannerSection = 'website_banner_section',
    HomeHero = 'home_hero',
    ListingBanner = 'listing_banner',
    WebsiteBlogBanner = 'website_blog_banner',
    WebsiteBlogCategory = 'website_blog_category',
    WebsitePartner = 'website_partner',
    WebsiteWhyUs = 'website_why_us',
    WebsiteLoanInstruction = 'website_loan_instruction',
    WebsiteAreaGuideList = 'website_area_guide_list',
    WebsiteAreaGuideOption = 'website_area_guide_option',
    WebsiteAreaGuideDetail = 'website_area_guide_detail',
    WebsiteGuideList = 'website_guide_list',
    WebsiteGuideDetail = 'website_guide_detail',
    WebsiteInterior = 'website_interior',
    WebsiteInteriorInfo = 'website_interior_info',
    WebsiteWhatWeProvide = 'website_what_we_provide',
    WebsiteInteriorFaq = 'website_interior_faq',
    WebsiteInteriorGallery = 'website_interior_gallery',
    WebsiteJustCallAway = 'website_just_call_away',
    WebsiteGalleryAlbum = 'website_gallery_album',
    WebsiteAboutUsGallery = 'website_about_us_gallery',
    WebsiteCareerPage = 'website_career_page',
    WebsiteJob = 'website_job',
    WebsiteCvBank = 'website_cv_bank',
    WebsiteContactPage = 'website_contact_page',
    WebsiteContactForm = 'website_contact_form',
    WebsiteAddPropertyForm = 'website_add_property_form',
    WebsiteRequestPropertyForm = 'website_request_property_form',
    WebsiteLoanBenefit = 'website_loan_benefit',
    WebsiteLoanBank = 'website_loan_bank',
    WebsiteLoanApply = 'website_loan_apply',
    WebsitePropertyAd = 'website_property_ad',
    WebsiteOurTeam = 'website_our_team',
    WebsiteBlogPost = 'website_blog_post',
    WebsiteBlogComment = 'website_blog_comment',

    // Payroll
    PayrollGenerate = 'payroll_generate',
    PayrollPayHeadTypes = 'payroll_pay_head_types',
    PayrollSalaryStructure = 'payroll_salary_structure',
    PayrollAdjustments = 'payroll_adjustments',

    // Commission & Sale
    CommissionStructure = 'commission_structure',
    SaleEntry = 'sale_entry',

    // Resignation
    ResignationApproval = 'resignation_approval',

    // Recruitment
    JobCircular = 'job_circular',
    Candidates = 'candidates',
    HiringPipeline = 'hiring_pipeline',
    InterviewSchedule = 'interview_schedule',
    WhatsappTemplates = 'whatsapp_templates',
    OfferLetters = 'offer_letters',
    EmailIntake = 'email_intake',
    AddEmployee = 'add_employee'
}
