using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Messaging;
using ProBix.Entity.Website;
using ProBix.Service;
using ProBix.Service.Access;
using System.Security.Claims;
using System.Text.Json;

namespace ProBix.Controllers.WebsiteManagement
{
    /// Generic dispatcher for the legacy website tables. Every entity type must be listed in ContentKeys (unknown types are refused
    /// before any database access), and every operation is checked against that entity's menu content key, the same permissions
    /// that show the screen. Lead / submission tables use their own form keys, so Content permissions never expose them.
    [Route("api/website-admin")]
    [ApiController]
    [Authorize]
    public class WebsiteAdminController : ControllerBase
    {
        /// entity type -> menu content key (permission). Super users pass every check (MenuPermissionChecker).
        /// Entities without a menu (SMS) map to a key no role is granted, so only super users can use them.
        private static readonly Dictionary<string, string> ContentKeys = new(StringComparer.OrdinalIgnoreCase)
        {
            ["banner-section"] = "home_hero",
            ["how-it-works"] = "site_sections",
            ["customer-experience"] = "site_blocks",
            ["faq"] = "faq",
            ["blog-banner"] = "blog_management",
            ["blog-category"] = "blog_management",
            ["blog-post"] = "blog_management",
            ["blog-comment"] = "blog_management",
            ["area-guide-list"] = "area_guides",
            ["area-guide-option"] = "area_guides",
            ["area-guide-detail"] = "area_guides",
            ["guide-list"] = "buy_sell_guides",
            ["guide-detail"] = "buy_sell_guides",
            ["partner"] = "partners",
            ["loan-instruction"] = "loan_management",
            ["loan-benefit"] = "loan_management",
            ["loan-bank"] = "loan_management",
            ["interior"] = "interior_management",
            ["interior-info"] = "interior_management",
            ["what-we-provide"] = "interior_management",
            ["interior-faq"] = "interior_management",
            ["just-call-away"] = "interior_management",
            ["interior-gallery"] = "interior_management",
            ["about-us"] = "about_why_us",
            ["why-us"] = "about_why_us",
            ["gallery-album"] = "gallery_albums",
            ["about-us-gallery"] = "gallery_albums",
            ["career-page"] = "career_jobs",
            ["job"] = "career_jobs",
            ["job-cv"] = "career_jobs",
            ["cv-bank"] = "career_jobs",
            ["contact-page"] = "contact_page",
            ["contact-form"] = "form_submissions",
            ["request-property-form"] = "form_submissions",
            ["loan-apply"] = "form_submissions",
            ["add-property-form"] = "property_submissions",
            ["property-ad"] = "listing_banner",
            ["property-ad-product"] = "listing_banner",
            ["our-team"] = "our_team",
            ["privacy-policy"] = "privacy_policy",
            ["sms-campaign"] = "sms_campaigns",
            ["sms-recipient-group"] = "sms_campaigns",
            ["recipient-group-client"] = "sms_campaigns",
            ["sms-history"] = "sms_campaigns",
        };

        /// Entity types that hold exactly one row per site (page content). Generic delete is refused for them.
        private static readonly HashSet<string> SingleRecordTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            "about-us", "career-page", "contact-page", "privacy-policy"
        };

        private readonly AppDbContext _context;
        private readonly IMenuPermissionChecker _permissions;
        private readonly ILogger<WebsiteAdminController> _logger;
        private readonly JsonSerializerOptions _jsonOptions;

        public WebsiteAdminController(AppDbContext context, IMenuPermissionChecker permissions, ILogger<WebsiteAdminController> logger)
        {
            _context = context;
            _permissions = permissions;
            _logger = logger;
            _jsonOptions = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };
        }

        // ─── Helpers ─────────────────────────────────────────────────────────────

        private int GetUserId()
        {
            var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(claim, out var id) ? id : 0;
        }

        private long UnixNow() => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        /// Returns null when the caller may perform the operation, otherwise the refusal to send back.
        private async Task<IActionResult?> Guard(string entityType, EPermissionType type)
        {
            if (!ContentKeys.TryGetValue(entityType ?? "", out var contentKey))
                return BadRequest(new { success = false, message = "Invalid entity type" });
            if (await _permissions.HasAsync(User, contentKey, type)) return null;
            return StatusCode(403, new { success = false, message = "You don't have permission for this action." });
        }

        private void SetAuditCreate(ProBix.Entity.BaseEntity entity)
        {
            entity.Id = 0; // the database assigns the id; a client-sent id must never be inserted
            entity.CreatedBy = GetUserId();
            entity.CreatedAt = UnixNow();
        }

        private void SetAuditUpdate(ProBix.Entity.BaseEntity entity)
        {
            entity.UpdatedBy = GetUserId();
            entity.UpdatedAt = UnixNow();
        }

        // ─── GET ALL ─────────────────────────────────────────────────────────────

        [HttpGet("{entityType}")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> GetAll(string entityType)
        {
            if (await Guard(entityType, EPermissionType.Read) is { } denied) return denied;
            try
            {
                object? data = entityType.ToLower() switch
                {
                    "banner-section"          => await _context.BannerSections.OrderBy(x => x.SerialNo).ToListAsync(),
                    "how-it-works"            => await _context.HowItWorks.OrderBy(x => x.SerialNo).ToListAsync(),
                    "customer-experience"     => await _context.CustomerExperiences.OrderBy(x => x.SerialNo).ToListAsync(),
                    "faq"                     => await _context.Faqs.OrderBy(x => x.SerialNo).ToListAsync(),
                    "blog-banner"             => await _context.BlogBanners.ToListAsync(),
                    "blog-category"           => await _context.BlogCategories.OrderBy(x => x.SerialNo).ToListAsync(),
                    "blog-post"               => await _context.BlogPosts.OrderByDescending(x => x.Id).ToListAsync(),
                    "blog-comment"            => await _context.BlogComments.OrderByDescending(x => x.Id).ToListAsync(),
                    "area-guide-list"         => await _context.AreaGuideLists.ToListAsync(),
                    "area-guide-option"       => await _context.AreaGuideOptions.ToListAsync(),
                    "area-guide-detail"       => await _context.AreaGuideDetails.ToListAsync(),
                    "guide-list"              => await _context.GuideLists.ToListAsync(),
                    "guide-detail"            => await _context.GuideDetails.ToListAsync(),
                    "partner"                 => await _context.Partners.OrderBy(x => x.SerialNo).ToListAsync(),
                    "loan-instruction"        => await _context.LoanInstructions.OrderBy(x => x.SerialNo).ToListAsync(),
                    "interior"                => await _context.Interiors.ToListAsync(),
                    "interior-info"           => await _context.InteriorInfos.OrderBy(x => x.SerialNo).ToListAsync(),
                    "what-we-provide"         => await _context.WhatWeProvides.OrderBy(x => x.SerialNo).ToListAsync(),
                    "interior-faq"            => await _context.InteriorFaqs.OrderBy(x => x.SerialNo).ToListAsync(),
                    "just-call-away"          => await _context.JustCallAways.ToListAsync(),
                    "interior-gallery"        => await _context.InteriorGalleries.OrderBy(x => x.SerialNo).ToListAsync(),
                    "about-us"                => await _context.AboutUs.ToListAsync(),
                    "why-us"                  => await _context.WhyUs.OrderBy(x => x.SerialNo).ToListAsync(),
                    "gallery-album"           => await _context.GalleryAlbums.OrderBy(x => x.SerialNo).ToListAsync(),
                    "about-us-gallery"        => await _context.AboutUsGalleries.OrderBy(x => x.SerialNo).ToListAsync(),
                    "career-page"             => await _context.CareerPages.ToListAsync(),
                    "job"                     => await _context.Jobs.OrderBy(x => x.SerialNo).ToListAsync(),
                    "job-cv"                  => await _context.JobCvs.OrderByDescending(x => x.Id).ToListAsync(),
                    "cv-bank"                 => await _context.CvBanks.OrderByDescending(x => x.Id).ToListAsync(),
                    "contact-page"            => await _context.ContactPages.ToListAsync(),
                    "contact-form"            => await _context.ContactForms.OrderByDescending(x => x.Id).ToListAsync(),
                    "add-property-form"       => await _context.AddPropertyForms.OrderByDescending(x => x.Id).ToListAsync(),
                    "loan-benefit"            => await _context.LoanBenefits.OrderBy(x => x.SerialNo).ToListAsync(),
                    "loan-bank"               => await _context.LoanBanks.OrderBy(x => x.SerialNo).ToListAsync(),
                    "loan-apply"              => await _context.LoanApplies.OrderByDescending(x => x.Id).ToListAsync(),
                    "property-ad"             => await _context.PropertyAds.OrderBy(x => x.SerialNo).ToListAsync(),
                    "property-ad-product"     => await _context.PropertyAdProducts.ToListAsync(),
                    "our-team"                => await _context.OurTeams.OrderBy(x => x.SortOrder).ToListAsync(),
                    "request-property-form"   => await _context.RequestPropertyForms.OrderByDescending(x => x.Id).ToListAsync(),
                    "privacy-policy"          => await _context.PrivacyPolicies.ToListAsync(),
                    "sms-campaign"            => await _context.SmsCampaigns.OrderByDescending(x => x.Id).ToListAsync(),
                    "sms-recipient-group"     => await _context.SmsRecipientGroups.ToListAsync(),
                    "recipient-group-client"  => await _context.RecipientGroupClients.ToListAsync(),
                    "sms-history"             => await _context.SmsHistories.OrderByDescending(x => x.Id).ToListAsync(),
                    _                         => null
                };

                if (data == null)
                    return BadRequest(new { success = false, message = "Invalid entity type" });

                return Ok(new { success = true, data });
            }
            catch (JsonException)
            {
                return BadRequest(new { success = false, message = "The request body is not valid for this record." });
            }
            catch (Exception ex)
            {
                // Details go to the server log only; the client gets a generic message (no SQL or stack text).
                _logger.LogError(ex, "Website admin request failed");
                return StatusCode(500, new { success = false, message = "The request could not be completed." });
            }
        }

        // ─── CREATE ──────────────────────────────────────────────────────────────

        [HttpPost("{entityType}")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Create(string entityType, [FromBody] JsonElement json)
        {
            if (await Guard(entityType, EPermissionType.Write) is { } denied) return denied;
            try
            {
                bool saved = false;
                object? result = null;

                switch (entityType.ToLower())
                {
                    case "banner-section":
                        var e1 = json.DeserializeAllowed<BannerSection>(_jsonOptions)!;
                        SetAuditCreate(e1); _context.BannerSections.Add(e1);
                        await _context.SaveChangesAsync(); result = e1; saved = true; break;

                    case "how-it-works":
                        var e2 = json.DeserializeAllowed<HowItWork>(_jsonOptions)!;
                        SetAuditCreate(e2); _context.HowItWorks.Add(e2);
                        await _context.SaveChangesAsync(); result = e2; saved = true; break;

                    case "customer-experience":
                        var e3 = json.DeserializeAllowed<CustomerExperience>(_jsonOptions)!;
                        SetAuditCreate(e3); _context.CustomerExperiences.Add(e3);
                        await _context.SaveChangesAsync(); result = e3; saved = true; break;

                    case "faq":
                        var e4 = json.DeserializeAllowed<Faq>(_jsonOptions)!;
                        SetAuditCreate(e4); _context.Faqs.Add(e4);
                        await _context.SaveChangesAsync(); result = e4; saved = true; break;

                    case "blog-banner":
                        var e5 = json.DeserializeAllowed<BlogBanner>(_jsonOptions)!;
                        SetAuditCreate(e5); _context.BlogBanners.Add(e5);
                        await _context.SaveChangesAsync(); result = e5; saved = true; break;

                    case "blog-category":
                        var e6 = json.DeserializeAllowed<BlogCategory>(_jsonOptions)!;
                        SetAuditCreate(e6); _context.BlogCategories.Add(e6);
                        await _context.SaveChangesAsync(); result = e6; saved = true; break;

                    case "blog-post":
                        var e7 = json.DeserializeAllowed<BlogPost>(_jsonOptions)!;
                        SetAuditCreate(e7); _context.BlogPosts.Add(e7);
                        await _context.SaveChangesAsync(); result = e7; saved = true; break;

                    case "blog-comment":
                        var e8 = json.DeserializeAllowed<BlogComment>(_jsonOptions)!;
                        SetAuditCreate(e8); _context.BlogComments.Add(e8);
                        await _context.SaveChangesAsync(); result = e8; saved = true; break;

                    case "area-guide-list":
                        var e9 = json.DeserializeAllowed<AreaGuideList>(_jsonOptions)!;
                        SetAuditCreate(e9); _context.AreaGuideLists.Add(e9);
                        await _context.SaveChangesAsync(); result = e9; saved = true; break;

                    case "area-guide-option":
                        var e10 = json.DeserializeAllowed<AreaGuideOption>(_jsonOptions)!;
                        SetAuditCreate(e10); _context.AreaGuideOptions.Add(e10);
                        await _context.SaveChangesAsync(); result = e10; saved = true; break;

                    case "area-guide-detail":
                        var e11 = json.DeserializeAllowed<AreaGuideDetail>(_jsonOptions)!;
                        SetAuditCreate(e11); _context.AreaGuideDetails.Add(e11);
                        await _context.SaveChangesAsync(); result = e11; saved = true; break;

                    case "guide-list":
                        var e12 = json.DeserializeAllowed<GuideList>(_jsonOptions)!;
                        SetAuditCreate(e12); _context.GuideLists.Add(e12);
                        await _context.SaveChangesAsync(); result = e12; saved = true; break;

                    case "guide-detail":
                        var e13 = json.DeserializeAllowed<GuideDetail>(_jsonOptions)!;
                        SetAuditCreate(e13); _context.GuideDetails.Add(e13);
                        await _context.SaveChangesAsync(); result = e13; saved = true; break;

                    case "partner":
                        var e14 = json.DeserializeAllowed<Partner>(_jsonOptions)!;
                        SetAuditCreate(e14); _context.Partners.Add(e14);
                        await _context.SaveChangesAsync(); result = e14; saved = true; break;

                    case "loan-instruction":
                        var e15 = json.DeserializeAllowed<LoanInstruction>(_jsonOptions)!;
                        SetAuditCreate(e15); _context.LoanInstructions.Add(e15);
                        await _context.SaveChangesAsync(); result = e15; saved = true; break;

                    case "interior":
                        var e16 = json.DeserializeAllowed<Interior>(_jsonOptions)!;
                        SetAuditCreate(e16); _context.Interiors.Add(e16);
                        await _context.SaveChangesAsync(); result = e16; saved = true; break;

                    case "interior-info":
                        var e17 = json.DeserializeAllowed<InteriorInfo>(_jsonOptions)!;
                        SetAuditCreate(e17); _context.InteriorInfos.Add(e17);
                        await _context.SaveChangesAsync(); result = e17; saved = true; break;

                    case "what-we-provide":
                        var e18 = json.DeserializeAllowed<WhatWeProvide>(_jsonOptions)!;
                        SetAuditCreate(e18); _context.WhatWeProvides.Add(e18);
                        await _context.SaveChangesAsync(); result = e18; saved = true; break;

                    case "interior-faq":
                        var e19 = json.DeserializeAllowed<InteriorFaq>(_jsonOptions)!;
                        SetAuditCreate(e19); _context.InteriorFaqs.Add(e19);
                        await _context.SaveChangesAsync(); result = e19; saved = true; break;

                    case "just-call-away":
                        var e20 = json.DeserializeAllowed<JustCallAway>(_jsonOptions)!;
                        SetAuditCreate(e20); _context.JustCallAways.Add(e20);
                        await _context.SaveChangesAsync(); result = e20; saved = true; break;

                    case "interior-gallery":
                        var e21 = json.DeserializeAllowed<InteriorGallery>(_jsonOptions)!;
                        SetAuditCreate(e21); _context.InteriorGalleries.Add(e21);
                        await _context.SaveChangesAsync(); result = e21; saved = true; break;

                    case "about-us":
                        var e22 = json.DeserializeAllowed<AboutUs>(_jsonOptions)!;
                        SetAuditCreate(e22); _context.AboutUs.Add(e22);
                        await _context.SaveChangesAsync(); result = e22; saved = true; break;

                    case "why-us":
                        var e23 = json.DeserializeAllowed<WhyUs>(_jsonOptions)!;
                        SetAuditCreate(e23); _context.WhyUs.Add(e23);
                        await _context.SaveChangesAsync(); result = e23; saved = true; break;

                    case "gallery-album":
                        var e24 = json.DeserializeAllowed<GalleryAlbum>(_jsonOptions)!;
                        SetAuditCreate(e24); _context.GalleryAlbums.Add(e24);
                        await _context.SaveChangesAsync(); result = e24; saved = true; break;

                    case "about-us-gallery":
                        var e25 = json.DeserializeAllowed<AboutUsGallery>(_jsonOptions)!;
                        SetAuditCreate(e25); _context.AboutUsGalleries.Add(e25);
                        await _context.SaveChangesAsync(); result = e25; saved = true; break;

                    case "career-page":
                        var e26 = json.DeserializeAllowed<CareerPage>(_jsonOptions)!;
                        SetAuditCreate(e26); _context.CareerPages.Add(e26);
                        await _context.SaveChangesAsync(); result = e26; saved = true; break;

                    case "job":
                        var e27 = json.DeserializeAllowed<Job>(_jsonOptions)!;
                        SetAuditCreate(e27); _context.Jobs.Add(e27);
                        await _context.SaveChangesAsync(); result = e27; saved = true; break;

                    case "job-cv":
                        var e28 = json.DeserializeAllowed<JobCv>(_jsonOptions)!;
                        SetAuditCreate(e28); _context.JobCvs.Add(e28);
                        await _context.SaveChangesAsync(); result = e28; saved = true; break;

                    case "cv-bank":
                        var e29 = json.DeserializeAllowed<CvBank>(_jsonOptions)!;
                        SetAuditCreate(e29); _context.CvBanks.Add(e29);
                        await _context.SaveChangesAsync(); result = e29; saved = true; break;

                    case "contact-page":
                        var e30 = json.DeserializeAllowed<ContactPage>(_jsonOptions)!;
                        SetAuditCreate(e30); _context.ContactPages.Add(e30);
                        await _context.SaveChangesAsync(); result = e30; saved = true; break;

                    case "contact-form":
                        var e31 = json.DeserializeAllowed<ContactForm>(_jsonOptions)!;
                        SetAuditCreate(e31); _context.ContactForms.Add(e31);
                        await _context.SaveChangesAsync(); result = e31; saved = true; break;

                    case "add-property-form":
                        var e32 = json.DeserializeAllowed<AddPropertyForm>(_jsonOptions)!;
                        SetAuditCreate(e32); _context.AddPropertyForms.Add(e32);
                        await _context.SaveChangesAsync(); result = e32; saved = true; break;

                    case "loan-benefit":
                        var e33 = json.DeserializeAllowed<LoanBenefit>(_jsonOptions)!;
                        SetAuditCreate(e33); _context.LoanBenefits.Add(e33);
                        await _context.SaveChangesAsync(); result = e33; saved = true; break;

                    case "loan-bank":
                        var e34 = json.DeserializeAllowed<LoanBank>(_jsonOptions)!;
                        SetAuditCreate(e34); _context.LoanBanks.Add(e34);
                        await _context.SaveChangesAsync(); result = e34; saved = true; break;

                    case "loan-apply":
                        var e35 = json.DeserializeAllowed<LoanApply>(_jsonOptions)!;
                        SetAuditCreate(e35); _context.LoanApplies.Add(e35);
                        await _context.SaveChangesAsync(); result = e35; saved = true; break;

                    case "property-ad":
                        var e36 = json.DeserializeAllowed<PropertyAd>(_jsonOptions)!;
                        SetAuditCreate(e36); _context.PropertyAds.Add(e36);
                        await _context.SaveChangesAsync(); result = e36; saved = true; break;

                    case "property-ad-product":
                        var e37 = json.DeserializeAllowed<PropertyAdProduct>(_jsonOptions)!;
                        SetAuditCreate(e37); _context.PropertyAdProducts.Add(e37);
                        await _context.SaveChangesAsync(); result = e37; saved = true; break;

                    case "our-team":
                        var e38 = json.DeserializeAllowed<OurTeam>(_jsonOptions)!;
                        SetAuditCreate(e38); _context.OurTeams.Add(e38);
                        await _context.SaveChangesAsync(); result = e38; saved = true; break;

                    case "request-property-form":
                        var e39 = json.DeserializeAllowed<RequestPropertyForm>(_jsonOptions)!;
                        SetAuditCreate(e39); _context.RequestPropertyForms.Add(e39);
                        await _context.SaveChangesAsync(); result = e39; saved = true; break;

                    case "privacy-policy":
                        var e40 = json.DeserializeAllowed<PrivacyPolicy>(_jsonOptions)!;
                        SetAuditCreate(e40); _context.PrivacyPolicies.Add(e40);
                        await _context.SaveChangesAsync(); result = e40; saved = true; break;

                    case "sms-campaign":
                        var e41 = json.DeserializeAllowed<SmsCampaign>(_jsonOptions)!;
                        SetAuditCreate(e41); _context.SmsCampaigns.Add(e41);
                        await _context.SaveChangesAsync(); result = e41; saved = true; break;

                    case "sms-recipient-group":
                        var e42 = json.DeserializeAllowed<SmsRecipientGroup>(_jsonOptions)!;
                        SetAuditCreate(e42); _context.SmsRecipientGroups.Add(e42);
                        await _context.SaveChangesAsync(); result = e42; saved = true; break;

                    case "recipient-group-client":
                        var e43 = json.DeserializeAllowed<RecipientGroupClient>(_jsonOptions)!;
                        SetAuditCreate(e43); _context.RecipientGroupClients.Add(e43);
                        await _context.SaveChangesAsync(); result = e43; saved = true; break;

                    case "sms-history":
                        var e44 = json.DeserializeAllowed<SmsHistory>(_jsonOptions)!;
                        SetAuditCreate(e44); _context.SmsHistories.Add(e44);
                        await _context.SaveChangesAsync(); result = e44; saved = true; break;
                }

                if (!saved)
                    return BadRequest(new { success = false, message = "Invalid entity type" });

                return Ok(new { success = true, data = result });
            }
            catch (JsonException)
            {
                return BadRequest(new { success = false, message = "The request body is not valid for this record." });
            }
            catch (Exception ex)
            {
                // Details go to the server log only; the client gets a generic message (no SQL or stack text).
                _logger.LogError(ex, "Website admin request failed");
                return StatusCode(500, new { success = false, message = "The request could not be completed." });
            }
        }

        // ─── UPDATE ──────────────────────────────────────────────────────────────

        [HttpPatch("{entityType}")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Update(string entityType, [FromBody] JsonElement json)
        {
            if (await Guard(entityType, EPermissionType.Write) is { } denied) return denied;
            try
            {
                if (!json.TryGetProperty("id", out var idProp) && !json.TryGetProperty("Id", out idProp))
                    return BadRequest(new { success = false, message = "Id property is required for update" });
                if (!idProp.TryGetInt32(out int id))
                    return BadRequest(new { success = false, message = "Id must be a whole number" });
                bool updated = false;

                async Task<bool> PatchEntity<T>(Microsoft.EntityFrameworkCore.DbSet<T> dbSet)
                    where T : ProBix.Entity.BaseEntity
                {
                    var existing = await dbSet.FindAsync(id);
                    if (existing == null) return false;
                    var incoming = json.DeserializeAllowed<T>(_jsonOptions)!;
                    incoming.CreatedBy = existing.CreatedBy;
                    incoming.CreatedAt = existing.CreatedAt;
                    incoming.Id = existing.Id;
                    SetAuditUpdate(incoming);
                    _context.Entry(existing).CurrentValues.SetValues(incoming);
                    await _context.SaveChangesAsync();
                    return true;
                }

                updated = entityType.ToLower() switch
                {
                    "banner-section"         => await PatchEntity(_context.BannerSections),
                    "how-it-works"           => await PatchEntity(_context.HowItWorks),
                    "customer-experience"    => await PatchEntity(_context.CustomerExperiences),
                    "faq"                    => await PatchEntity(_context.Faqs),
                    "blog-banner"            => await PatchEntity(_context.BlogBanners),
                    "blog-category"          => await PatchEntity(_context.BlogCategories),
                    "blog-post"              => await PatchEntity(_context.BlogPosts),
                    "blog-comment"           => await PatchEntity(_context.BlogComments),
                    "area-guide-list"        => await PatchEntity(_context.AreaGuideLists),
                    "area-guide-option"      => await PatchEntity(_context.AreaGuideOptions),
                    "area-guide-detail"      => await PatchEntity(_context.AreaGuideDetails),
                    "guide-list"             => await PatchEntity(_context.GuideLists),
                    "guide-detail"           => await PatchEntity(_context.GuideDetails),
                    "partner"                => await PatchEntity(_context.Partners),
                    "loan-instruction"       => await PatchEntity(_context.LoanInstructions),
                    "interior"               => await PatchEntity(_context.Interiors),
                    "interior-info"          => await PatchEntity(_context.InteriorInfos),
                    "what-we-provide"        => await PatchEntity(_context.WhatWeProvides),
                    "interior-faq"           => await PatchEntity(_context.InteriorFaqs),
                    "just-call-away"         => await PatchEntity(_context.JustCallAways),
                    "interior-gallery"       => await PatchEntity(_context.InteriorGalleries),
                    "about-us"               => await PatchEntity(_context.AboutUs),
                    "why-us"                 => await PatchEntity(_context.WhyUs),
                    "gallery-album"          => await PatchEntity(_context.GalleryAlbums),
                    "about-us-gallery"       => await PatchEntity(_context.AboutUsGalleries),
                    "career-page"            => await PatchEntity(_context.CareerPages),
                    "job"                    => await PatchEntity(_context.Jobs),
                    "job-cv"                 => await PatchEntity(_context.JobCvs),
                    "cv-bank"                => await PatchEntity(_context.CvBanks),
                    "contact-page"           => await PatchEntity(_context.ContactPages),
                    "contact-form"           => await PatchEntity(_context.ContactForms),
                    "add-property-form"      => await PatchEntity(_context.AddPropertyForms),
                    "loan-benefit"           => await PatchEntity(_context.LoanBenefits),
                    "loan-bank"              => await PatchEntity(_context.LoanBanks),
                    "loan-apply"             => await PatchEntity(_context.LoanApplies),
                    "property-ad"            => await PatchEntity(_context.PropertyAds),
                    "property-ad-product"    => await PatchEntity(_context.PropertyAdProducts),
                    "our-team"               => await PatchEntity(_context.OurTeams),
                    "request-property-form"  => await PatchEntity(_context.RequestPropertyForms),
                    "privacy-policy"         => await PatchEntity(_context.PrivacyPolicies),
                    "sms-campaign"           => await PatchEntity(_context.SmsCampaigns),
                    "sms-recipient-group"    => await PatchEntity(_context.SmsRecipientGroups),
                    "recipient-group-client" => await PatchEntity(_context.RecipientGroupClients),
                    "sms-history"            => await PatchEntity(_context.SmsHistories),
                    _                        => false
                };

                if (!updated)
                    return Ok(new { success = false, message = "Item not found or invalid entity type" });

                return Ok(new { success = true });
            }
            catch (JsonException)
            {
                return BadRequest(new { success = false, message = "The request body is not valid for this record." });
            }
            catch (Exception ex)
            {
                // Details go to the server log only; the client gets a generic message (no SQL or stack text).
                _logger.LogError(ex, "Website admin request failed");
                return StatusCode(500, new { success = false, message = "The request could not be completed." });
            }
        }

        // ─── DELETE ──────────────────────────────────────────────────────────────

        [HttpDelete("{entityType}/{id}")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Delete(string entityType, int id)
        {
            if (await Guard(entityType, EPermissionType.Delete) is { } denied) return denied;
            if (SingleRecordTypes.Contains(entityType ?? ""))
                return Conflict(new { success = false, message = "This page is a single record. Edit it instead of deleting it." });
            try
            {
                bool deleted = false;

                async Task<bool> RemoveEntity<T>(Microsoft.EntityFrameworkCore.DbSet<T> dbSet)
                    where T : class
                {
                    var entity = await dbSet.FindAsync(id);
                    if (entity == null) return false;
                    dbSet.Remove(entity);
                    await _context.SaveChangesAsync();
                    return true;
                }

                deleted = entityType.ToLower() switch
                {
                    "banner-section"         => await RemoveEntity(_context.BannerSections),
                    "how-it-works"           => await RemoveEntity(_context.HowItWorks),
                    "customer-experience"    => await RemoveEntity(_context.CustomerExperiences),
                    "faq"                    => await RemoveEntity(_context.Faqs),
                    "blog-banner"            => await RemoveEntity(_context.BlogBanners),
                    "blog-category"          => await RemoveEntity(_context.BlogCategories),
                    "blog-post"              => await RemoveEntity(_context.BlogPosts),
                    "blog-comment"           => await RemoveEntity(_context.BlogComments),
                    "area-guide-list"        => await RemoveEntity(_context.AreaGuideLists),
                    "area-guide-option"      => await RemoveEntity(_context.AreaGuideOptions),
                    "area-guide-detail"      => await RemoveEntity(_context.AreaGuideDetails),
                    "guide-list"             => await RemoveEntity(_context.GuideLists),
                    "guide-detail"           => await RemoveEntity(_context.GuideDetails),
                    "partner"                => await RemoveEntity(_context.Partners),
                    "loan-instruction"       => await RemoveEntity(_context.LoanInstructions),
                    "interior"               => await RemoveEntity(_context.Interiors),
                    "interior-info"          => await RemoveEntity(_context.InteriorInfos),
                    "what-we-provide"        => await RemoveEntity(_context.WhatWeProvides),
                    "interior-faq"           => await RemoveEntity(_context.InteriorFaqs),
                    "just-call-away"         => await RemoveEntity(_context.JustCallAways),
                    "interior-gallery"       => await RemoveEntity(_context.InteriorGalleries),
                    "about-us"               => await RemoveEntity(_context.AboutUs),
                    "why-us"                 => await RemoveEntity(_context.WhyUs),
                    "gallery-album"          => await RemoveEntity(_context.GalleryAlbums),
                    "about-us-gallery"       => await RemoveEntity(_context.AboutUsGalleries),
                    "career-page"            => await RemoveEntity(_context.CareerPages),
                    "job"                    => await RemoveEntity(_context.Jobs),
                    "job-cv"                 => await RemoveEntity(_context.JobCvs),
                    "cv-bank"                => await RemoveEntity(_context.CvBanks),
                    "contact-page"           => await RemoveEntity(_context.ContactPages),
                    "contact-form"           => await RemoveEntity(_context.ContactForms),
                    "add-property-form"      => await RemoveEntity(_context.AddPropertyForms),
                    "loan-benefit"           => await RemoveEntity(_context.LoanBenefits),
                    "loan-bank"              => await RemoveEntity(_context.LoanBanks),
                    "loan-apply"             => await RemoveEntity(_context.LoanApplies),
                    "property-ad"            => await RemoveEntity(_context.PropertyAds),
                    "property-ad-product"    => await RemoveEntity(_context.PropertyAdProducts),
                    "our-team"               => await RemoveEntity(_context.OurTeams),
                    "request-property-form"  => await RemoveEntity(_context.RequestPropertyForms),
                    "privacy-policy"         => await RemoveEntity(_context.PrivacyPolicies),
                    "sms-campaign"           => await RemoveEntity(_context.SmsCampaigns),
                    "sms-recipient-group"    => await RemoveEntity(_context.SmsRecipientGroups),
                    "recipient-group-client" => await RemoveEntity(_context.RecipientGroupClients),
                    "sms-history"            => await RemoveEntity(_context.SmsHistories),
                    _                        => false
                };

                if (!deleted)
                    return Ok(new { success = false, message = "Item not found" });

                return Ok(new { success = true });
            }
            catch (JsonException)
            {
                return BadRequest(new { success = false, message = "The request body is not valid for this record." });
            }
            catch (Exception ex)
            {
                // Details go to the server log only; the client gets a generic message (no SQL or stack text).
                _logger.LogError(ex, "Website admin request failed");
                return StatusCode(500, new { success = false, message = "The request could not be completed." });
            }
        }

        // ─── TOGGLE STATUS ────────────────────────────────────────────────────────

        [HttpPatch("{entityType}/{id}/toggle-status")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> ToggleStatus(string entityType, int id)
        {
            if (await Guard(entityType, EPermissionType.Write) is { } denied) return denied;
            try
            {
                // Generic status toggle via EF shadow properties not feasible; use raw SQL update
                var tableName = entityType.ToLower() switch
                {
                    "banner-section"         => "banner_sections",
                    "how-it-works"           => "how_it_works",
                    "customer-experience"    => "customer_experiences",
                    "faq"                    => "faqs",
                    "blog-banner"            => "blog_banners",
                    "blog-category"          => "blog_categories",
                    "blog-post"              => "blog_posts",
                    "partner"                => "partners",
                    "loan-instruction"       => "loan_instructions",
                    "interior-info"          => "interior_infos",
                    "what-we-provide"        => "what_we_provides",
                    "interior-gallery"       => "interior_galleries",
                    "why-us"                 => "why_us",
                    "gallery-album"          => "gallery_albums",
                    "about-us-gallery"       => "about_us_galleries",
                    "job"                    => "jobs",
                    "our-team"               => "our_teams",
                    "property-ad"            => "property_ads",
                    "loan-benefit"           => "loan_benefits",
                    "loan-bank"              => "loan_banks",
                    _                        => null
                };

                if (tableName == null)
                    return BadRequest(new { success = false, message = "Toggle not supported for this entity" });

                // tableName comes only from the whitelist above; values are sent as parameters ({0}..{2}).
                await _context.Database.ExecuteSqlRawAsync(
                    $"UPDATE \"{tableName}\" SET status = NOT status, updated_by = {{0}}, updated_at = {{1}} WHERE \"Id\" = {{2}}",
                    GetUserId(), UnixNow(), id);

                return Ok(new { success = true });
            }
            catch (JsonException)
            {
                return BadRequest(new { success = false, message = "The request body is not valid for this record." });
            }
            catch (Exception ex)
            {
                // Details go to the server log only; the client gets a generic message (no SQL or stack text).
                _logger.LogError(ex, "Website admin request failed");
                return StatusCode(500, new { success = false, message = "The request could not be completed." });
            }
        }
    }
}
