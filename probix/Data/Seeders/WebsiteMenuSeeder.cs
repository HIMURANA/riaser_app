using Microsoft.EntityFrameworkCore;
using ProBix.Entity.Auth;

namespace ProBix.Data.Seeders
{
    /// <summary>
    /// ONE-TIME re-organisation of the "Website Management" sidebar so it matches the current public website (pindex-web) and every entry opens a
    /// page that really exists.
    ///
    /// What was wrong: the original menus (ids 200-218) pointed at routes the app never had (website-management/blog, /area-guides, /guides, /loan,
    /// /gallery, /career, /contact-us, /forms, /property-ads, /sms ...) and carried keys such as "faq" / "partners", while the pages themselves check
    /// "website_faq" / "website_partner" ... (ContentKeyEnum). So the links were dead and the edit / delete buttons never appeared.
    ///
    /// What it does (once, in one transaction; gated on the group "website_properties" so it never runs again or overwrites later admin changes):
    ///   - splits the single group into six that follow the public site: Home, Properties &amp; Projects, Guides &amp; Services, Blog, Company, Old site;
    ///   - fixes the route and permission key of existing rows (keeping the row, so role permissions stay) and adds one row per missing admin page;
    ///   - hides "SMS Management" (there is no such page);
    ///   - afterwards <see cref="InheritPermissionsAsync"/> gives roles that already managed the parent page the same access to the new pages.
    /// Menu names and keys are unique in the table, so a rename that would collide is skipped.
    /// </summary>
    public class WebsiteMenuSeeder
    {
        private const string MarkerGroupKey = "website_properties";

        private readonly AppDbContext _db;

        public WebsiteMenuSeeder(AppDbContext db) => _db = db;

        private sealed record Grp(string Key, string Name, string Icon, int Serial);

        /// <param name="Id">existing menu id to fix, or the id for a new row</param>
        /// <param name="Exists">true = the row exists already (ids 200-228) and is patched; false = created</param>
        /// <param name="InheritFrom">menu whose role permissions are copied to this one</param>
        private sealed record Spec(int Id, bool Exists, string Group, int Serial, string Name, string Icon, string Route, string Key, int? InheritFrom = null, bool Visible = true);

        private static readonly Grp[] Groups =
        {
            new("website_management", "Website: Home", "pi pi-globe", 12),                      // existing group 12, renamed
            new("website_properties", "Website: Properties & Projects", "pi pi-building", 13),
            new("website_guides_services", "Website: Guides & Services", "pi pi-book", 14),
            new("website_blog", "Website: Blog", "pi pi-file", 15),
            new("website_company", "Website: Company", "pi pi-briefcase", 16),
            new("website_legacy", "Website: Old Site (legacy)", "pi pi-history", 17),
        };

        private static readonly Spec[] Specs =
        {
            // ── Home (what the home page shows) ─────────────────────────────────────────────────────────────────────────────────────────────────
            new(219, true, "website_management", 1, "Home Hero", "pi pi-video", "website-management/home-hero", "home_hero"),
            new(221, true, "website_management", 2, "Page Sections", "pi pi-th-large", "website-management/page-sections", "site_sections", 219),
            new(222, true, "website_management", 3, "Content Blocks", "pi pi-objects-column", "website-management/content-blocks", "site_blocks", 219),
            new(225, true, "website_management", 4, "Testimonials", "pi pi-comments", "website-management/testimonials", "testimonials", 219),
            new(207, true, "website_management", 5, "Partners", "pi pi-handshake", "website-management/partner", "website_partner"),
            new(203, true, "website_management", 6, "FAQ", "pi pi-question-circle", "website-management/faq", "website_faq"),

            // ── Properties & Projects ───────────────────────────────────────────────────────────────────────────────────────────────────────
            new(220, true, "website_properties", 1, "Properties Banner", "pi pi-images", "website-management/properties-banner", "listing_banner"),
            new(223, true, "website_properties", 2, "Area Highlights", "pi pi-map", "website-management/area-highlights", "area_highlights", 219),
            new(224, true, "website_properties", 3, "Website Tags", "pi pi-tags", "website-management/property-tags", "property_tags", 219),
            new(226, true, "website_properties", 4, "Projects", "pi pi-building", "website-management/projects", "projects", 219),
            new(227, true, "website_properties", 5, "Project Inquiries", "pi pi-inbox", "website-management/project-inquiries", "project_inquiries", 219),

            // ── Guides & Services ───────────────────────────────────────────────────────────────────────────────────────────────────────────
            new(205, true, "website_guides_services", 1, "Area Guides", "pi pi-map-marker", "website-management/area-guide-list", "website_area_guide_list"),
            new(230, false, "website_guides_services", 2, "Area Guide Options", "pi pi-list", "website-management/area-guide-option", "website_area_guide_option", 205),
            new(231, false, "website_guides_services", 3, "Area Guide Details", "pi pi-align-left", "website-management/area-guide-detail", "website_area_guide_detail", 205),
            new(206, true, "website_guides_services", 4, "Property Guides", "pi pi-book", "website-management/guide-list", "website_guide_list"),
            new(232, false, "website_guides_services", 5, "Property Guide Details", "pi pi-align-left", "website-management/guide-detail", "website_guide_detail", 206),
            new(208, true, "website_guides_services", 6, "Loan Banks", "pi pi-dollar", "website-management/loan-bank", "website_loan_bank"),
            new(209, true, "website_guides_services", 7, "Interior Services", "pi pi-home", "website-management/interior", "website_interior"),
            new(233, false, "website_guides_services", 8, "Interior Info", "pi pi-info-circle", "website-management/interior-info", "website_interior_info", 209),
            new(234, false, "website_guides_services", 9, "Interior Gallery", "pi pi-images", "website-management/interior-gallery", "website_interior_gallery", 209),
            new(235, false, "website_guides_services", 10, "Interior FAQ", "pi pi-question-circle", "website-management/interior-faq", "website_interior_faq", 209),
            new(228, true, "website_guides_services", 11, "Service Requests", "pi pi-inbox", "website-management/service-requests", "service_requests", 219),

            // ── Blog ────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────
            new(204, true, "website_blog", 1, "Blog Posts", "pi pi-file", "website-management/blog-post", "website_blog_post"),
            new(236, false, "website_blog", 2, "Blog Categories", "pi pi-tag", "website-management/blog-category", "website_blog_category", 204),
            new(237, false, "website_blog", 3, "Blog Comments", "pi pi-comment", "website-management/blog-comment", "website_blog_comment", 204),

            // ── Company ─────────────────────────────────────────────────────────────────────────────────────────────────────────────────────
            new(210, true, "website_company", 1, "About Us", "pi pi-info-circle", "website-management/about-us", "about_why_us"),
            new(238, false, "website_company", 2, "Why Us", "pi pi-thumbs-up", "website-management/why-us", "website_why_us", 210),
            new(216, true, "website_company", 3, "Our Team", "pi pi-users", "website-management/our-team", "website_our_team"),
            new(211, true, "website_company", 4, "Gallery Albums", "pi pi-images", "website-management/gallery-album", "website_gallery_album"),
            new(239, false, "website_company", 5, "About Us Gallery", "pi pi-image", "website-management/about-us-gallery", "website_about_us_gallery", 211),
            new(212, true, "website_company", 6, "Career Page", "pi pi-briefcase", "website-management/career-page", "website_career_page"),
            new(213, true, "website_company", 7, "Contact Page", "pi pi-envelope", "website-management/contact-page", "website_contact_page"),
            new(214, true, "website_company", 8, "Contact Forms", "pi pi-inbox", "website-management/contact-form", "website_contact_form"),
            new(217, true, "website_company", 9, "Privacy Policy", "pi pi-shield", "website-management/privacy-policy", "privacy_policy"),

            // ── Old site (pages the current public website no longer reads; kept so nothing is lost) ───────────────────────────────────────
            new(200, true, "website_legacy", 1, "Banner Section", "pi pi-image", "website-management/banner-section", "website_banner_section"),
            new(201, true, "website_legacy", 2, "How It Works", "pi pi-cog", "website-management/how-it-works", "website_how_it_works"),
            new(202, true, "website_legacy", 3, "Customer Experience", "pi pi-star", "website-management/customer-experience", "website_customer_experience"),
            new(215, true, "website_legacy", 4, "Property Ads", "pi pi-bullhorn", "website-management/property-ad", "website_property_ad"),
            new(240, false, "website_legacy", 5, "Blog Banner", "pi pi-image", "website-management/blog-banner", "website_blog_banner", 200),
            new(241, false, "website_legacy", 6, "Loan Benefits", "pi pi-check-circle", "website-management/loan-benefit", "website_loan_benefit", 200),
            new(242, false, "website_legacy", 7, "Loan Instructions", "pi pi-list-check", "website-management/loan-instruction", "website_loan_instruction", 200),
            new(243, false, "website_legacy", 8, "Loan Applications", "pi pi-inbox", "website-management/loan-apply", "website_loan_apply", 200),
            new(244, false, "website_legacy", 9, "What We Provide", "pi pi-gift", "website-management/what-we-provide", "website_what_we_provide", 200),
            new(245, false, "website_legacy", 10, "Just A Call Away", "pi pi-phone", "website-management/just-call-away", "website_just_call_away", 200),
            new(246, false, "website_legacy", 11, "Add Property Forms", "pi pi-inbox", "website-management/add-property-form", "website_add_property_form", 200),
            new(247, false, "website_legacy", 12, "Request Property Forms", "pi pi-inbox", "website-management/request-property-form", "website_request_property_form", 200),
            new(248, false, "website_legacy", 13, "Old Website Jobs", "pi pi-briefcase", "website-management/job", "website_job", 200),
            new(249, false, "website_legacy", 14, "CV Bank", "pi pi-id-card", "website-management/cv-bank", "website_cv_bank", 200),
            // there is no SMS page in the app: keep the row (and its permissions) but do not show a dead link
            new(218, true, "website_legacy", 15, "SMS Management", "pi pi-send", "website-management/sms", "sms_management", Visible: false),
        };

        /// <summary>Runs the one-time migration. Returns the (target, source) menu pairs whose permissions should be inherited, or empty when it already ran.</summary>
        public async Task<List<(int Target, int Source)>> MigrateAsync()
        {
            var plan = new List<(int Target, int Source)>();

            if (await _db.MenuGroups.AnyAsync(g => g.ContentKey == MarkerGroupKey) || await _db.Menus.AnyAsync(m => m.ContentKey == "website_blog_post"))
                return plan; // already done
            // a database without the original website menus (nothing to reorganise)
            if (!await _db.Menus.AnyAsync(m => m.Id == 219 || m.Id == 200))
                return plan;

            await using var tx = await _db.Database.BeginTransactionAsync();
            await _db.Database.ExecuteSqlRawAsync("SET IDENTITY_INSERT dbo.menu_group ON");

            // ── groups ──
            var groupIds = new Dictionary<string, int>();
            var nextGroupId = (await _db.MenuGroups.MaxAsync(g => (int?)g.Id) ?? 0) + 1;
            foreach (var g in Groups)
            {
                var existing = await _db.MenuGroups.FirstOrDefaultAsync(x => x.ContentKey == g.Key);
                if (existing == null)
                {
                    existing = new MenuGroup { Id = nextGroupId++, Name = g.Name, Icon = g.Icon, ContentKey = g.Key, SerialNo = g.Serial };
                    _db.MenuGroups.Add(existing);
                }
                else
                {
                    if (!await _db.MenuGroups.AnyAsync(x => x.Name == g.Name && x.Id != existing.Id)) existing.Name = g.Name;
                    existing.Icon = g.Icon;
                    existing.SerialNo = g.Serial;
                }
                groupIds[g.Key] = existing.Id;
            }
            await _db.SaveChangesAsync();
            await _db.Database.ExecuteSqlRawAsync("SET IDENTITY_INSERT dbo.menu_group OFF");

            // the sections after the website ones keep their relative order, just moved down so the website groups stay together
            foreach (var (key, serial) in new[] { ("payroll_management", 18), ("sales_commission", 19), ("recruitment", 20) })
            {
                var after = await _db.MenuGroups.FirstOrDefaultAsync(g => g.ContentKey == key);
                if (after != null && after.SerialNo < serial) after.SerialNo = serial;
            }

            // ── menus ──
            await _db.Database.ExecuteSqlRawAsync("SET IDENTITY_INSERT dbo.menus ON");
            var menus = await _db.Menus.ToListAsync();
            var names = menus.Select(m => m.Name!).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var keys = menus.Select(m => m.ContentKey!).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var usedIds = menus.Select(m => m.Id).ToHashSet();

            foreach (var s in Specs)
            {
                var menu = menus.FirstOrDefault(m => m.Id == s.Id && s.Exists);
                if (menu == null && !s.Exists)
                {
                    menu = menus.FirstOrDefault(m => string.Equals(m.Route, s.Route, StringComparison.OrdinalIgnoreCase)); // created by an earlier partial setup
                    if (menu == null)
                    {
                        var id = s.Id;
                        while (usedIds.Contains(id)) id++;
                        menu = new Menu { Id = id, IsParent = true, ParentId = 0 };
                        _db.Menus.Add(menu);
                        menus.Add(menu);
                        usedIds.Add(id);
                    }
                }
                if (menu == null) continue; // an existing row that is not in this database

                // key and name are unique in the table: skip (do not fail) when the wanted value is taken by another row
                if (!string.Equals(menu.ContentKey, s.Key, StringComparison.OrdinalIgnoreCase) && !keys.Contains(s.Key)) { keys.Remove(menu.ContentKey ?? ""); menu.ContentKey = s.Key; keys.Add(s.Key); }
                else if (menu.ContentKey == null) menu.ContentKey = s.Key + "_" + menu.Id;
                if (!string.Equals(menu.Name, s.Name, StringComparison.OrdinalIgnoreCase) && !names.Contains(s.Name)) { names.Remove(menu.Name ?? ""); menu.Name = s.Name; names.Add(s.Name); }
                else if (menu.Name == null) menu.Name = s.Name + " " + menu.Id;

                menu.Route = s.Route;
                menu.Icon = s.Icon;
                menu.SerialNo = s.Serial;
                menu.GroupId = groupIds[s.Group];
                menu.IsMenu = s.Visible;
                menu.IsParent = true;
                menu.ParentId = 0;

                if (s.InheritFrom.HasValue) plan.Add((menu.Id, s.InheritFrom.Value));
            }

            await _db.SaveChangesAsync();
            await _db.Database.ExecuteSqlRawAsync("SET IDENTITY_INSERT dbo.menus OFF");
            await tx.CommitAsync();
            return plan;
        }

        /// <summary>
        /// Roles that already managed the parent page get the same read / write / delete / print on the pages split out of it (and on the new CMS pages,
        /// copied from Home Hero). Only fills access that is still completely off, and only right after <see cref="MigrateAsync"/> ran.
        /// Call after MenuPermissionSeeder, which creates the all-off rows.
        /// </summary>
        public async Task InheritPermissionsAsync(List<(int Target, int Source)> plan)
        {
            if (plan.Count == 0) return;

            var allMenuIds = plan.SelectMany(p => new[] { p.Target, p.Source }).Distinct().ToList();
            var perms = await _db.MenuPermissions.Where(p => allMenuIds.Contains(p.MenuId)).ToListAsync();
            var menuNames = await _db.Menus.Where(m => allMenuIds.Contains(m.Id)).ToDictionaryAsync(m => m.Id, m => m.Name);
            var roleNames = await _db.Roles.ToDictionaryAsync(r => r.Id, r => r.Name);

            foreach (var (target, source) in plan)
            {
                foreach (var src in perms.Where(p => p.MenuId == source && (p.IsRead || p.IsWrite || p.IsDelete || p.IsPrint)).ToList())
                {
                    var dst = perms.FirstOrDefault(p => p.MenuId == target && p.RoleId == src.RoleId);
                    if (dst == null)
                    {
                        dst = new MenuPermission { MenuId = target, RoleId = src.RoleId, Name = $"{menuNames.GetValueOrDefault(target)} - {roleNames.GetValueOrDefault(src.RoleId)}" };
                        _db.MenuPermissions.Add(dst);
                        perms.Add(dst);
                    }
                    else if (dst.IsRead || dst.IsWrite || dst.IsDelete || dst.IsPrint) continue; // someone already set this one

                    dst.IsRead = src.IsRead;
                    dst.IsWrite = src.IsWrite;
                    dst.IsDelete = src.IsDelete;
                    dst.IsPrint = src.IsPrint;
                    dst.UpdatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                }
            }
            await _db.SaveChangesAsync();
        }
    }
}
