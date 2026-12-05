using ProBix.Entity.Auth;

namespace ProBix.Data.Seeders
{
    public class SeedData
    {
        public static List<MenuGroup> MenuGroups = new()
        {
            new MenuGroup { Id = 1, Name = "Dashboard", SerialNo = 1, ContentKey = "dashboard", Icon = "pi pi-desktop" },
            new MenuGroup { Id = 2, Name = "Product List", SerialNo = 2, ContentKey = "product_list", Icon = "pi pi-list" },
            new MenuGroup { Id = 3, Name = "Administrator", SerialNo = 3, ContentKey = "administrator", Icon = "pi pi-user" },
            new MenuGroup { Id = 4, Name = "Data Collector", SerialNo = 4, ContentKey = "data_collector", Icon = "pi pi-user-plus", },
            new MenuGroup { Id = 5, Name = "Product Management", SerialNo = 5, ContentKey = "product_management", Icon = "pi pi-wrench" },
            new MenuGroup { Id = 6, Name = "Lead Management", SerialNo = 6, ContentKey = "lead_management", Icon = "pi pi-users" },
            new MenuGroup { Id = 7, Name = "Customer Care", SerialNo = 7, ContentKey = "customer_care", Icon = "pi pi-phone" },
            new MenuGroup { Id = 8, Name = "Reports", SerialNo = 8, ContentKey = "reports", Icon = "pi pi-book" },
            new MenuGroup { Id = 9, Name = "Settings", SerialNo = 9, ContentKey = "settings", Icon = "pi pi-cog" },
            new MenuGroup { Id = 10, Name = "Leave Management", SerialNo = 11, ContentKey = "leave_management", Icon = "pi pi-book" },
            new MenuGroup { Id = 11, Name = "Attendance Management", SerialNo = 10, ContentKey = "attendance_management", Icon = "pi pi-calendar-clock" },
            new MenuGroup { Id = 12, Name = "Website Management", SerialNo = 12, ContentKey = "website_management", Icon = "pi pi-globe" },
            new MenuGroup { Id = 13, Name = "Payroll Management", SerialNo = 13, ContentKey = "payroll_management", Icon = "pi pi-wallet" },
            new MenuGroup { Id = 14, Name = "Sales & Commission", SerialNo = 14, ContentKey = "sales_commission", Icon = "pi pi-percentage" },
            new MenuGroup { Id = 15, Name = "Recruitment", SerialNo = 15, ContentKey = "recruitment", Icon = "pi pi-id-card" },
        };

        public static List<Menu> Menus = new()
        {
            new Menu { Id = 1, Name = "Dashboard", SerialNo = 1, ContentKey = "dashboard", Icon = "pi pi-desktop", IsMenu = true, Route = "/", IsParent = true, GroupId = 1 },
            new Menu { Id = 2, Name = "Product", SerialNo = 1, ContentKey = "product_list", Icon = "pi pi-briefcase", IsMenu = true, Route = "product", IsParent = true, GroupId = 2 },

            new Menu { Id = 3, Name = "Employee Overview", SerialNo = 1, ContentKey = "user_management", Icon = "pi pi-users", IsMenu = true, Route = "profile/list", IsParent = true, GroupId = 3 },
            new Menu { Id = 407, Name = "Add Employee", SerialNo = 7, ContentKey = "add_employee", Icon = "pi pi-user-plus", IsMenu = true, Route = "profile/create", IsParent = true, GroupId = 3 },

            new Menu { Id = 20, Name = "DC Form", SerialNo = 1, ContentKey = "dc_form", Icon = "pi pi-plus-circle", IsMenu = true, Route = "product/data-collector/add", IsParent = true, GroupId = 4 },
            new Menu { Id = 21, Name = "Listing", SerialNo = 2, ContentKey = "property_listing", Icon = "pi pi-box", IsMenu = true, Route = "product/data-collector", IsParent = true, GroupId = 4 },
            new Menu { Id = 22, Name = "Rejected", SerialNo = 3, ContentKey = "rejected_listing", Icon = "pi pi-ban", IsMenu = true, Route = "product/rejected-listing", IsParent = true, GroupId = 4 },
            new Menu { Id = 23, Name = "Listing Approval", SerialNo = 4, ContentKey = "listing_approval", Icon = "", IsMenu = false, Route = "", IsParent = false, GroupId = 4 },

            new Menu { Id = 30, Name = "Follow Up", SerialNo = 1, ContentKey = "follow_up", Icon = "pi pi-calendar-plus", IsMenu = true, Route = "product/follow-up", IsParent = true, GroupId = 5 },
            new Menu { Id = 31, Name = "Requisition", SerialNo = 2, ContentKey = "product_requisition", Icon = "pi pi-ticket", IsMenu = true, Route = "product/requisition", IsParent = true, GroupId = 5 },
            new Menu { Id = 32, Name = "Sold Out", SerialNo = 3, ContentKey = "sold_out", Icon = "pi pi-shield", IsMenu = true, Route = "product/sold-out", IsParent = true, GroupId = 5 },
            new Menu { Id = 33, Name = "Reject Onboard", SerialNo = 4, ContentKey = "rejected_onboard", Icon = "pi pi-ban", IsMenu = true, Route = "product/rejected-onboard", IsParent = true, GroupId = 5 },
            new Menu { Id = 34, Name = "Onboard", SerialNo = 5, ContentKey = "onboard", IsMenu = false, GroupId = 5},
            new Menu { Id = 35, Name = "Upcoming Product Follow Up", SerialNo = 6, ContentKey = "upcoming_product_follow_up", IsMenu = false, GroupId = 5},
            new Menu { Id = 36, Name = "Manage Product", SerialNo = 7, ContentKey = "manage_product", IsMenu = false, GroupId = 5},

            new Menu { Id = 40, Name = "New Lead", SerialNo = 1, ContentKey = "lead_add", Icon = "pi pi-plus-circle", IsMenu = true, Route = "lead/add", IsParent = true, GroupId = 6 },
            new Menu { Id = 41, Name = "Manage Leads", SerialNo = 2, ContentKey = "lead_manage", Icon = "pi pi-calculator", IsMenu = false, GroupId = 6 },
            new Menu { Id = 42, Name = "To Do List", SerialNo = 3, ContentKey = "lead_follow_up", Icon = "pi pi-calendar-plus", IsMenu = true, Route = "lead/follow-up", IsParent = true, GroupId = 6 },
            new Menu { Id = 43, Name = "Junk Lead", SerialNo = 6, ContentKey = "junk_lead", Icon = "pi pi-trash", IsMenu = true, Route = "lead/junk", IsParent = true, GroupId = 6 },
            new Menu { Id = 44, Name = "Assign Lead", SerialNo = 7, ContentKey = "assign_lead", IsMenu = false, GroupId = 6},
            new Menu { Id = 45, Name = "Upcoming Lead Follow Up", SerialNo = 8, ContentKey = "upcoming_lead_follow_up", IsMenu = false, GroupId = 6},
            new Menu { Id = 46, Name = "Follow-up Speed", SerialNo = 7, ContentKey = "lead_follow_up_speed", Icon = "", IsMenu = false, Route = "", IsParent = false, GroupId = 6 },

            new Menu { Id = 50, Name = "Create Lead", SerialNo = 1, ContentKey = "create_add", Icon = "pi pi-plus-circle", IsMenu = true, Route = "lead/add", IsParent = true, GroupId = 7 },
            new Menu { Id = 51, Name = "Lead List", SerialNo = 2, ContentKey = "lead_list", Icon = "pi pi-calendar-plus", IsMenu = true, Route = "leads", IsParent = true, GroupId = 7 },

            new Menu { Id = 60, Name = "Sales Report", SerialNo = 1, ContentKey = "sales_report", Icon = "pi pi-chart-bar", IsMenu = true, Route = "reports/sales", IsParent = true, GroupId = 8 },
            new Menu { Id = 61, Name = "Lead Report", SerialNo = 2, ContentKey = "lead_report", Icon = "pi pi-chart-line", IsMenu = true, Route = "reports/leads", IsParent = true, GroupId = 8 },
            new Menu { Id = 62, Name = "Product Report", SerialNo = 3, ContentKey = "product_report", Icon = "pi pi-chart-pie", IsMenu = true, Route = "reports/products", IsParent = true, GroupId = 8 },
            new Menu { Id = 63, Name = "Data Collector Report", SerialNo = 4, ContentKey = "data_collector_report", Icon = "pi pi-chart-bar", IsMenu = true, Route = "reports/data-collectors", IsParent = true, GroupId = 8 },
            new Menu { Id = 64, Name = "Daily Activity", SerialNo = 5, ContentKey = "daily_activity", Icon = "pi pi-list", IsMenu = true, Route = "reports/daily-activity", IsParent = true, GroupId = 8 },
            new Menu { Id = 65, Name = "Lead Follow-up SLA", SerialNo = 6, ContentKey = "lead_follow_up_sla", Icon = "pi pi-stopwatch", IsMenu = true, Route = "reports/lead-sla", IsParent = true, GroupId = 8 },

            new Menu { Id = 90, Name = "Settings", SerialNo = 1, ContentKey = "settings", Icon = "pi pi-cog", IsMenu = true, Route = "settings", IsParent = true, GroupId = 9 },

            new Menu { Id = 100, Name = "Leave Overview", SerialNo = 1, ContentKey = "leave_overview", Icon = "pi pi-book", IsMenu = true, Route = "leave", IsParent = true, GroupId = 10 },
            new Menu { Id = 101, Name = "Leave Type", SerialNo = 2, ContentKey = "leave_type", Icon = "pi pi-book", IsMenu = true, Route = "leave/type", IsParent = true, GroupId = 10 },
            new Menu { Id = 102, Name = "Leave Request", SerialNo = 3, ContentKey = "leave_request", Icon = "", IsMenu = false, Route = "", IsParent = false, GroupId = 10 },
            new Menu { Id = 103, Name = "Leave Approval", SerialNo = 3, ContentKey = "leave_approval", Icon = "", IsMenu = false, Route = "", IsParent = false, GroupId = 10 },

            new Menu { Id = 110, Name = "Attendance Sheet", SerialNo = 2, ContentKey = "attendance_sheet", Icon = "pi pi-users", IsMenu = true, Route = "attendance", IsParent = true, GroupId = 11 },
            new Menu { Id = 111, Name = "Daily Attendance", SerialNo = 3, ContentKey = "daily_attendance", Icon = "pi pi-calendar-times", IsMenu = true, Route = "daily-attendance", IsParent = true, GroupId = 11 },
            new Menu { Id = 112, Name = "Attendance Overview", SerialNo = 1, ContentKey = "attendance_overview", Icon = "pi pi-calendar", IsMenu = true, Route = "attendance/:userId", IsParent = true, GroupId = 11 },
            new Menu { Id = 113, Name = "Attendance Report", SerialNo = 4, ContentKey = "attendance_report", Icon = "pi pi-chart-line", IsMenu = true, Route = "attendance-report", IsParent = true, GroupId = 11 },
            new Menu { Id = 114, Name = "Holiday Setup", SerialNo = 5, ContentKey = "holiday", Icon = "pi pi-clock", IsMenu = true, Route = "holidays", IsParent = true, GroupId = 11 },
            new Menu { Id = 115, Name = "Attendance & Payroll Settings", SerialNo = 6, ContentKey = "time_clock_settings", Icon = "pi pi-cog", IsMenu = true, Route = "time-clock-settings", IsParent = true, GroupId = 11 },

            new Menu { Id = 120, Name = "Role Permission", SerialNo = 2, ContentKey = "role_permission", Icon = "pi pi-lock", IsMenu = true, Route = "administrator/permission", IsParent = true, GroupId = 3 },
            new Menu { Id = 121, Name = "Menu Management", SerialNo = 3, ContentKey = "menu_management", Icon = "pi pi-bars", IsMenu = true, Route = "administrator/menu", IsParent = true, GroupId = 3 },
            new Menu { Id = 122, Name = "Menu Group Management", SerialNo = 4, ContentKey = "menu_group_management", Icon = "pi pi-bars", IsMenu = true, Route = "administrator/menu-group", IsParent = true, GroupId = 3 },
            new Menu { Id = 123, Name = "Role Management", SerialNo = 5, ContentKey = "role_management", Icon = "pi pi-users", IsMenu = true, Route = "administrator/role", IsParent = true, GroupId = 3 },

            // Website Management (Group 12)
            new Menu { Id = 203, Name = "FAQ", SerialNo = 4, ContentKey = "faq", Icon = "pi pi-question-circle", IsMenu = true, Route = "website-management/faq", IsParent = true, GroupId = 12 },
            new Menu { Id = 204, Name = "Blog Management", SerialNo = 5, ContentKey = "blog_management", Icon = "pi pi-file", IsMenu = true, Route = "website-management/blog", IsParent = true, GroupId = 12 },
            new Menu { Id = 205, Name = "Area Guides", SerialNo = 6, ContentKey = "area_guides", Icon = "pi pi-map-marker", IsMenu = true, Route = "website-management/area-guides", IsParent = true, GroupId = 12 },
            new Menu { Id = 206, Name = "Buy & Sell Guides", SerialNo = 7, ContentKey = "buy_sell_guides", Icon = "pi pi-book", IsMenu = true, Route = "website-management/guides", IsParent = true, GroupId = 12 },
            new Menu { Id = 207, Name = "Partners", SerialNo = 8, ContentKey = "partners", Icon = "pi pi-handshake", IsMenu = true, Route = "website-management/partners", IsParent = true, GroupId = 12 },
            new Menu { Id = 208, Name = "Loan Management", SerialNo = 9, ContentKey = "loan_management", Icon = "pi pi-dollar", IsMenu = true, Route = "website-management/loan", IsParent = true, GroupId = 12 },
            new Menu { Id = 209, Name = "Interior Management", SerialNo = 10, ContentKey = "interior_management", Icon = "pi pi-home", IsMenu = true, Route = "website-management/interior", IsParent = true, GroupId = 12 },
            new Menu { Id = 210, Name = "About Us & Why Us", SerialNo = 11, ContentKey = "about_why_us", Icon = "pi pi-info-circle", IsMenu = true, Route = "website-management/about-us", IsParent = true, GroupId = 12 },
            new Menu { Id = 211, Name = "Gallery & Albums", SerialNo = 12, ContentKey = "gallery_albums", Icon = "pi pi-images", IsMenu = true, Route = "website-management/gallery", IsParent = true, GroupId = 12 },
            new Menu { Id = 212, Name = "Career & Jobs", SerialNo = 13, ContentKey = "career_jobs", Icon = "pi pi-briefcase", IsMenu = true, Route = "website-management/career", IsParent = true, GroupId = 12 },
            new Menu { Id = 213, Name = "Contact Us Page", SerialNo = 14, ContentKey = "contact_page", Icon = "pi pi-envelope", IsMenu = true, Route = "website-management/contact-us", IsParent = true, GroupId = 12 },
            new Menu { Id = 214, Name = "Form Submissions", SerialNo = 15, ContentKey = "form_submissions", Icon = "pi pi-inbox", IsMenu = true, Route = "website-management/forms", IsParent = true, GroupId = 12 },
            new Menu { Id = 216, Name = "Our Team", SerialNo = 17, ContentKey = "our_team", Icon = "pi pi-users", IsMenu = true, Route = "website-management/our-team", IsParent = true, GroupId = 12 },
            new Menu { Id = 217, Name = "Privacy Policy", SerialNo = 18, ContentKey = "privacy_policy", Icon = "pi pi-shield", IsMenu = true, Route = "website-management/privacy-policy", IsParent = true, GroupId = 12 },
            new Menu { Id = 219, Name = "Home Hero", SerialNo = 20, ContentKey = "home_hero", Icon = "pi pi-video", IsMenu = true, Route = "website-management/home-hero", IsParent = true, GroupId = 12 },

            new Menu { Id = 220, Name = "Properties Banner", SerialNo = 21, ContentKey = "listing_banner", Icon = "pi pi-images", IsMenu = true, Route = "website-management/properties-banner", IsParent = true, GroupId = 12 },
            new Menu { Id = 221, Name = "Page Sections", SerialNo = 22, ContentKey = "site_sections", Icon = "pi pi-th-large", IsMenu = true, Route = "website-management/page-sections", IsParent = true, GroupId = 12 },
            new Menu { Id = 222, Name = "Content Blocks", SerialNo = 23, ContentKey = "site_blocks", Icon = "pi pi-objects-column", IsMenu = true, Route = "website-management/content-blocks", IsParent = true, GroupId = 12 },
            new Menu { Id = 223, Name = "Area Highlights", SerialNo = 24, ContentKey = "area_highlights", Icon = "pi pi-map", IsMenu = true, Route = "website-management/area-highlights", IsParent = true, GroupId = 12 },
            new Menu { Id = 224, Name = "Website Tags", SerialNo = 25, ContentKey = "property_tags", Icon = "pi pi-tags", IsMenu = true, Route = "website-management/property-tags", IsParent = true, GroupId = 12 },
            new Menu { Id = 225, Name = "Testimonials", SerialNo = 26, ContentKey = "testimonials", Icon = "pi pi-comments", IsMenu = true, Route = "website-management/testimonials", IsParent = true, GroupId = 12 },
            new Menu { Id = 226, Name = "Projects", SerialNo = 27, ContentKey = "projects", Icon = "pi pi-building", IsMenu = true, Route = "website-management/projects", IsParent = true, GroupId = 12 },
            new Menu { Id = 227, Name = "Project Inquiries", SerialNo = 28, ContentKey = "project_inquiries", Icon = "pi pi-inbox", IsMenu = true, Route = "website-management/project-inquiries", IsParent = true, GroupId = 12 },
            new Menu { Id = 228, Name = "Service Requests", SerialNo = 29, ContentKey = "service_requests", Icon = "pi pi-inbox", IsMenu = true, Route = "website-management/service-requests", IsParent = true, GroupId = 12 },

            // Payroll Management (Group 13)
            new Menu { Id = 300, Name = "Generate Payroll", SerialNo = 1, ContentKey = "payroll_generate", Icon = "pi pi-calculator", IsMenu = true, Route = "payroll", IsParent = true, GroupId = 13 },
            new Menu { Id = 301, Name = "Salary Components", SerialNo = 2, ContentKey = "payroll_pay_head_types", Icon = "pi pi-list", IsMenu = true, Route = "payroll/pay-head-types", IsParent = true, GroupId = 13 },
            new Menu { Id = 302, Name = "Salary Structure", SerialNo = 3, ContentKey = "payroll_salary_structure", Icon = "pi pi-sitemap", IsMenu = true, Route = "payroll/salary-structure", IsParent = true, GroupId = 13 },
            new Menu { Id = 303, Name = "Payroll Adjustments", SerialNo = 4, ContentKey = "payroll_adjustments", Icon = "pi pi-pencil", IsMenu = true, Route = "payroll/adjustments", IsParent = true, GroupId = 13 },

            // Sales & Commission (Group 14)
            new Menu { Id = 304, Name = "Sale Entry", SerialNo = 1, ContentKey = "sale_entry", Icon = "pi pi-money-bill", IsMenu = true, Route = "sale", IsParent = true, GroupId = 14 },
            new Menu { Id = 305, Name = "Commission Structure", SerialNo = 2, ContentKey = "commission_structure", Icon = "pi pi-sitemap", IsMenu = true, Route = "commission", IsParent = true, GroupId = 14 },
            new Menu { Id = 307, Name = "Sales Count Tiers", SerialNo = 4, ContentKey = "sales_count_tier", Icon = "pi pi-dollar", IsMenu = true, Route = "commission/sales-count-tiers", IsParent = true, GroupId = 14 },
            new Menu { Id = 308, Name = "Land Bonus Tiers", SerialNo = 5, ContentKey = "land_profit_bonus_tier", Icon = "pi pi-dollar  ", IsMenu = true, Route = "commission/land-profit-bonus-tiers", IsParent = true, GroupId = 14 },
            new Menu { Id = 309, Name = "Monthly Targets", SerialNo = 6, ContentKey = "monthly_target", Icon = "pi pi-server", IsMenu = true, Route = "commission/monthly-targets", IsParent = true, GroupId = 14 },

            // Resignation approval — permission-only (dashboard-embedded widget, no dedicated route), grouped with Leave Management (Group 10).
            new Menu { Id = 310, Name = "Resignation Approval", SerialNo = 4, ContentKey = "resignation_approval", Icon = "", IsMenu = false, Route = "", IsParent = false, GroupId = 10 },

            // Read-only HR demo requests (Administrator group) - approve/reject/revoke demo access for prospects.
            new Menu { Id = 311, Name = "Demo Requests", SerialNo = 6, ContentKey = "demo_requests", Icon = "pi pi-desktop", IsMenu = true, Route = "demo-requests", IsParent = true, GroupId = 3 },

            // Recruitment (Group 15)
            new Menu { Id = 400, Name = "Job Circulars", SerialNo = 1, ContentKey = "job_circular", Icon = "pi pi-megaphone", IsMenu = true, Route = "recruitment/job-circulars", IsParent = true, GroupId = 15 },
            new Menu { Id = 401, Name = "Candidates", SerialNo = 2, ContentKey = "candidates", Icon = "pi pi-users", IsMenu = true, Route = "recruitment/candidates", IsParent = true, GroupId = 15 },
            new Menu { Id = 402, Name = "Hiring Pipeline", SerialNo = 3, ContentKey = "hiring_pipeline", Icon = "pi pi-sitemap", IsMenu = true, Route = "recruitment/pipeline", IsParent = true, GroupId = 15 },
            new Menu { Id = 403, Name = "Interview Schedule", SerialNo = 4, ContentKey = "interview_schedule", Icon = "pi pi-calendar", IsMenu = true, Route = "recruitment/schedule", IsParent = true, GroupId = 15 },
            new Menu { Id = 404, Name = "WhatsApp Templates", SerialNo = 5, ContentKey = "whatsapp_templates", Icon = "pi pi-whatsapp", IsMenu = true, Route = "recruitment/whatsapp-templates", IsParent = true, GroupId = 15 },
            new Menu { Id = 405, Name = "Offer Letters", SerialNo = 4, ContentKey = "offer_letters", Icon = "pi pi-file-edit", IsMenu = true, Route = "recruitment/offers", IsParent = true, GroupId = 15 },
            new Menu { Id = 406, Name = "Email Applications", SerialNo = 6, ContentKey = "email_intake", Icon = "pi pi-inbox", IsMenu = true, Route = "recruitment/email-intake", IsParent = true, GroupId = 15 },

            // Public property submissions (Data Collector group 4): inbox + two permission-only keys
            new Menu { Id = 410, Name = "Public Submissions", SerialNo = 5, ContentKey = "property_submissions", Icon = "pi pi-inbox", IsMenu = true, Route = "product/submissions", IsParent = true, GroupId = 4 },
            new Menu { Id = 411, Name = "Assign Submission", SerialNo = 6, ContentKey = "property_submission_assign", Icon = "", IsMenu = false, Route = "", IsParent = false, GroupId = 4 },
            new Menu { Id = 412, Name = "Convert Submission", SerialNo = 7, ContentKey = "property_submission_convert", Icon = "", IsMenu = false, Route = "", IsParent = false, GroupId = 4 },
            new Menu { Id = 413, Name = "Property Inquiries", SerialNo = 8, ContentKey = "property_inquiries", Icon = "pi pi-comments", IsMenu = true, Route = "product/inquiries", IsParent = true, GroupId = 4 },
        };
    }
}