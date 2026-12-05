using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Website;
using ProBix.Model.Website;

namespace ProBix.Controllers.Website
{
    /// Marks every response from a legacy compatibility route with "Deprecation: true". New clients use api/public/*.
    /// The header only tells consumers to migrate; it does not change behaviour.
    public sealed class LegacyRouteAttribute : ActionFilterAttribute
    {
        public override void OnResultExecuting(ResultExecutingContext context)
        {
            context.HttpContext.Response.Headers["Deprecation"] = "true";
            base.OnResultExecuting(context);
        }
    }

    [Route("")]
    [ApiController]
    [AllowAnonymous]
    [LegacyRoute]
    public class WebsitePublicController : ControllerBase
    {
        private readonly AppDbContext _context;

        public WebsitePublicController(AppDbContext context)
        {
            _context = context;
        }

        /// Shared checks for the legacy lead forms (contact, loan, property, request, CV).
        /// Returns a message for the first problem found, or null when the input is acceptable.
        private static string? LeadError(string? name, string? phone, string? email, string? message = null)
        {
            var n = (name ?? "").Trim();
            var p = (phone ?? "").Trim();
            var e = (email ?? "").Trim();
            if (n.Length < 2 || n.Length > 120) return "Please enter your name.";
            if (p.Length > 30 || (p.Length > 0 && !System.Text.RegularExpressions.Regex.IsMatch(p, @"^\+?[\p{Nd}\s()\-]{6,30}$")))
                return "Please check the phone number.";
            if (e.Length > 200 || (e.Length > 0 && !System.Text.RegularExpressions.Regex.IsMatch(e, @"^[^@\s]+@[^@\s]+\.[^@\s]+$")))
                return "Please check the email address.";
            if (p.Length == 0 && e.Length == 0) return "Please enter a phone number or email.";
            if (message != null && message.Length > 1000) return "Message is too long (1000 characters at most).";
            return null;
        }

        // pindexwebsite reads blog.category.title_en/title_bn - project explicitly rather than
        // returning the raw BlogCategory entity, whose JsonPropertyName-driven keys are name_en/name_bn.
        private static object? ProjectCategory(BlogCategory? c)
        {
            return c == null ? null : new { title_en = c.NameEn, title_bn = c.NameBn, slug = c.Slug };
        }

        [HttpGet("web-partner-list")]
        public async Task<IActionResult> GetPartners()
        {
            var partner = await _context.Partners
                .Where(x => x.Status)
                .OrderBy(x => x.SerialNo)
                .Select(x => new { name = x.Name, image = x.Logo })
                .ToListAsync();
            return Ok(new { success = true, data = new { partner } });
        }

        [HttpGet("web-add-property")]
        public async Task<IActionResult> GetAddPropertyInfo()
        {
            // NOTE: field names/shapes below are pinned to the pindexwebsite (public React site) contract,
            // not to internal entity naming. Do not rename without updating pindexwebsite.
            // slider: pindexwebsite filters this single list client-side by banner_type (0=home page, 1=add property) —
            // both banner types must be returned together, unfiltered, from this endpoint.
            var slider = await _context.BannerSections
                .Where(x => x.Status)
                .OrderBy(x => x.SerialNo)
                .Select(x => new
                {
                    banner_type = x.BannerType == "home" ? 0 : 1,
                    title_en = x.TitleEn,
                    title_bn = x.TitleBn,
                    description_en = x.DescriptionEn,
                    description_bn = x.DescriptionBn,
                    image = x.BannerImage,
                    video_url = x.VideoUrl,
                    button_url = x.ButtonUrl
                })
                .ToListAsync();

            var how_it_works = await _context.HowItWorks
                .Where(x => x.Status)
                .OrderBy(x => x.SerialNo)
                .Select(x => new { image = x.IconImage, title_en = x.TitleEn, title_bn = x.TitleBn })
                .ToListAsync();

            var customer_exp = await _context.CustomerExperiences
                .Where(x => x.Status && x.VideoUrl != null)
                .OrderBy(x => x.SerialNo)
                .Select(x => new { video_url = x.VideoUrl })
                .ToListAsync();

            var faq = await _context.Faqs
                .Where(x => x.Status)
                .OrderBy(x => x.SerialNo)
                .Select(x => new
                {
                    title_en = x.QuestionEn,
                    title_bn = x.QuestionBn,
                    description_en = x.AnswerEn,
                    description_bn = x.AnswerBn
                })
                .ToListAsync();

            return Ok(new { success = true, data = new { slider, how_it_works, customer_exp, faq } });
        }

        [HttpGet("web-blog")]
        public async Task<IActionResult> GetBlogs([FromQuery] string? search)
        {
            var slider = await _context.BlogBanners
                .Where(x => x.Status)
                .OrderBy(x => x.SerialNo)
                .Select(x => new
                {
                    title_en = x.TitleEn,
                    title_bn = x.TitleBn,
                    description_en = x.DescriptionEn,
                    description_bn = x.DescriptionBn,
                    image = x.BannerImage,
                    video_url = x.VideoUrl,
                    button_url = x.ButtonUrl
                })
                .ToListAsync();

            var categories = await _context.BlogCategories.ToListAsync();

            // search is actually a year filter against created_at (legacy behavior, preserved for pindexwebsite).
            var yearFilter = int.TryParse(search, out var year) ? year : (int?)null;
            var posts = await _context.BlogPosts.Where(x => x.Status).OrderByDescending(x => x.Id).ToListAsync();
            if (yearFilter.HasValue)
            {
                posts = posts.Where(x => DateTimeOffset.FromUnixTimeMilliseconds(x.CreatedAt).Year == yearFilter.Value).ToList();
            }

            var blog = posts.Select(x => new
            {
                id = x.Id,
                title_en = x.TitleEn,
                title_bn = x.TitleBn,
                slug = x.Slug,
                description_en = x.ContentEn,
                description_bn = x.ContentBn,
                image = x.ImageUrl,
                category = ProjectCategory(categories.FirstOrDefault(c => c.Id == x.CategoryId)),
                created_at = x.CreatedAt
            });

            var archives = posts
                .GroupBy(x => DateTimeOffset.FromUnixTimeMilliseconds(x.CreatedAt).Year)
                .Select(g => new { year = g.Key, count = g.Count() })
                .OrderByDescending(x => x.year);

            return Ok(new { success = true, data = new { slider, blog, category = categories.Where(c => c.Status).OrderBy(c => c.SerialNo), archives } });
        }

        [HttpGet("web-blog-details")]
        public async Task<IActionResult> GetBlogDetails([FromQuery] string slug)
        {
            // unpublished posts are never shown (the list endpoints already filter on Status)
            var post = await _context.BlogPosts.FirstOrDefaultAsync(x => x.Slug == slug && x.Status);
            if (post == null)
                return Ok(new { success = true, data = new { blog_details = (object?)null, archives = Array.Empty<object>(), related_post = Array.Empty<object>() } });

            var category = await _context.BlogCategories.FirstOrDefaultAsync(x => x.Id == post.CategoryId);
            var comments = await _context.BlogComments
                .Where(x => x.BlogId == post.Id && x.Status)
                .OrderByDescending(x => x.Id)
                .Select(x => new { id = x.Id, name = x.Name, comments = x.Comment, created_at = x.CreatedAt })
                .ToListAsync();

            var blog_details = new
            {
                id = post.Id,
                title_en = post.TitleEn,
                title_bn = post.TitleBn,
                slug = post.Slug,
                description_en = post.ContentEn,
                description_bn = post.ContentBn,
                image = post.ImageUrl,
                meta_description = post.MetaDescription,
                category = ProjectCategory(category),
                created_at = post.CreatedAt,
                comments
            };

            var allPosts = await _context.BlogPosts.Where(x => x.Status).OrderByDescending(x => x.Id).ToListAsync();
            var archives = allPosts
                .GroupBy(x => DateTimeOffset.FromUnixTimeMilliseconds(x.CreatedAt).Year)
                .Select(g => new { year = g.Key, count = g.Count() })
                .OrderByDescending(x => x.year);

            var categories = await _context.BlogCategories.ToListAsync();
            // Fixes legacy 'slug' => !$request->slug bug (which excluded nothing, since the comparison was always false) -
            // this correctly excludes the current post from its own related list.
            var related_post = allPosts
                .Where(x => x.Slug != slug)
                .Take(4)
                .Select(x => new
                {
                    title_en = x.TitleEn,
                    title_bn = x.TitleBn,
                    slug = x.Slug,
                    description_en = x.ContentEn,
                    description_bn = x.ContentBn,
                    image = x.ImageUrl,
                    category = ProjectCategory(categories.FirstOrDefault(c => c.Id == x.CategoryId)),
                    created_at = x.CreatedAt
                });

            return Ok(new { success = true, data = new { blog_details, archives, related_post } });
        }

        [HttpPost("web-blog-comment")]
        [EnableRateLimiting("public-submit")]
        [RequestSizeLimit(8 * 1024)]
        public async Task<IActionResult> SubmitBlogComment([FromBody] BlogCommentSubmitRequest request)
        {
            // Same rules as api/public/blog/comments: a published post only, a sane name / comment / email, duplicates ignored,
            // and the comment waits for moderation (Status = false) instead of appearing at once.
            var name = (request.Name ?? "").Trim();
            var text = (request.Comments ?? "").Trim();
            var email = (request.Email ?? "").Trim();
            if (name.Length < 2 || name.Length > 80) return BadRequest(new { success = false, field = "name", message = "Please enter your name." });
            if (text.Length < 5 || text.Length > 1000) return BadRequest(new { success = false, field = "comment", message = "Please write a comment of 5 to 1000 characters." });
            if (email.Length > 0 && (email.Length > 200 || !System.Text.RegularExpressions.Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$")))
                return BadRequest(new { success = false, field = "email", message = "Please check the email address." });

            var published = await _context.BlogPosts.AsNoTracking().AnyAsync(p => p.Id == request.BlogId && p.Status);
            if (!published) return NotFound(new { success = false, message = "Article not found." });

            var since = DateTimeOffset.UtcNow.AddMinutes(-10).ToUnixTimeMilliseconds();
            var duplicate = await _context.BlogComments.AsNoTracking()
                .AnyAsync(c => c.BlogId == request.BlogId && c.Name == name && c.Comment == text && c.CreatedAt >= since);
            if (!duplicate)
            {
                _context.BlogComments.Add(new BlogComment
                {
                    BlogId = request.BlogId,
                    Name = name,
                    Email = email.Length == 0 ? null : email,
                    Comment = text,
                    Status = false
                });
                await _context.SaveChangesAsync();
            }
            return Ok(new { success = true, pending = true, message = "Comment submit successfully" });
        }

        [HttpGet("web-about-us")]
        public async Task<IActionResult> GetAboutUs()
        {
            // gallery/team shapes still pending their respective modules (Gallery, Our Team).
            var a = await _context.AboutUs.FirstOrDefaultAsync(x => x.Status);
            var aboutPage = a == null
                ? null
                : new
                {
                    page_title_en = a.PageTitleEn,
                    page_title_bn = a.PageTitleBn,
                    page_banner_image = a.PageBannerImage,
                    our_story_title_en = a.OurStoryTitleEn,
                    our_story_title_bn = a.OurStoryTitleBn,
                    why_us_title_en = a.WhyUsTitleEn,
                    why_us_title_bn = a.WhyUsTitleBn,
                    gallery_title_en = a.GalleryTitleEn,
                    gallery_title_bn = a.GalleryTitleBn,
                    mission_title_en = a.MissionTitleEn,
                    mission_title_bn = a.MissionTitleBn,
                    mission_en = a.MissionEn,
                    mission_bn = a.MissionBn,
                    mission_image = a.MissionImage,
                    vision_en = a.VisionEn,
                    vision_bn = a.VisionBn,
                    master_mind_title_en = a.MasterMindTitleEn,
                    master_mind_title_bn = a.MasterMindTitleBn,
                    master_mind_name_en = a.MasterMindNameEn,
                    master_mind_name_bn = a.MasterMindNameBn,
                    master_mind_designation_en = a.MasterMindDesignationEn,
                    master_mind_designation_bn = a.MasterMindDesignationBn,
                    master_mind_image = a.MasterMindImage,
                    master_mind_text_en = a.MasterMindTextEn,
                    master_mind_text_bn = a.MasterMindTextBn,
                    second_master_mind_title_en = a.SecondMasterMindTitleEn,
                    second_master_mind_title_bn = a.SecondMasterMindTitleBn,
                    second_master_mind_name_en = a.SecondMasterMindNameEn,
                    second_master_mind_name_bn = a.SecondMasterMindNameBn,
                    second_master_mind_designation_en = a.SecondMasterMindDesignationEn,
                    second_master_mind_designation_bn = a.SecondMasterMindDesignationBn,
                    second_master_mind_image = a.SecondMasterMindImage,
                    second_master_mind_text_en = a.SecondMasterMindTextEn,
                    second_master_mind_text_bn = a.SecondMasterMindTextBn
                };

            var why_us = await _context.WhyUs
                .Where(x => x.Status)
                .OrderBy(x => x.SerialNo)
                .Select(x => new
                {
                    title_en = x.TitleEn,
                    title_bn = x.TitleBn,
                    image = x.Icon,
                    description_en = x.DescriptionEn,
                    description_bn = x.DescriptionBn
                })
                .ToListAsync();
            var homepageAlbums = await _context.GalleryAlbums
                .Where(x => x.Status && x.Homepage)
                .OrderBy(x => x.SerialNo)
                .Take(3)
                .ToListAsync();
            var albumIds = homepageAlbums.Select(x => x.Id).ToList();
            var albumImages = await _context.AboutUsGalleries
                .Where(x => albumIds.Contains(x.AlbumId) && x.Status)
                .OrderBy(x => x.SerialNo)
                .ToListAsync();
            var gallery = homepageAlbums.Select(a => new
            {
                id = a.Id,
                title_en = a.NameEn,
                title_bn = a.NameBn,
                album = albumImages
                    .Where(x => x.AlbumId == a.Id)
                    .Select(x => new { id = x.Id, title_en = x.TitleEn, image = x.ImageUrl })
            });

            var team = await _context.OurTeams
                .Where(x => x.Status)
                .OrderBy(x => x.SortOrder)
                .Select(x => new { thumbnail = x.ImageUrl, name_en = x.NameEn, designation_en = x.DesignationEn })
                .ToListAsync();

            return Ok(new { success = true, data = new { aboutPage, whyUs = why_us, gallery, ourTeam = team } });
        }

        [HttpGet("web-career-page")]
        public async Task<IActionResult> GetCareerPage()
        {
            var p = await _context.CareerPages.FirstOrDefaultAsync(x => x.Status);
            var careerPage = p == null
                ? null
                : new { title_en = p.TitleEn, title_bn = p.TitleBn, description_en = p.DescriptionEn, description_bn = p.DescriptionBn, banner_image = p.BannerImage };

            var jobs = await _context.Jobs
                .Where(x => x.Status)
                .OrderBy(x => x.SerialNo)
                .Select(x => new
                {
                    slug = x.Slug,
                    title_en = x.TitleEn,
                    title_bn = x.TitleBn,
                    location = x.Location,
                    department = x.Department,
                    job_type = x.JobType,
                    vacancy = x.Vacancy,
                    deadline = x.Deadline,
                    description_en = x.DescriptionEn,
                    description_bn = x.DescriptionBn,
                    requirements_en = x.RequirementsEn,
                    requirements_bn = x.RequirementsBn,
                    salary_range = x.SalaryRange
                })
                .ToListAsync();

            return Ok(new { success = true, data = new { careerPage, jobs } });
        }

        [HttpGet("web-contact-us")]
        public async Task<IActionResult> GetContactPage()
        {
            var p = await _context.ContactPages.FirstOrDefaultAsync(x => x.Status);
            var contactPage = p == null
                ? null
                : new { title_en = p.TitleEn, title_bn = p.TitleBn, address_en = p.AddressEn, address_bn = p.AddressBn, phone = p.Phone, email = p.Email, map_url = p.MapUrl };

            return Ok(new { success = true, data = new { contactPage } });
        }

        [HttpPost("web-to-contact-submit")]
        [EnableRateLimiting("public-submit")]
        [RequestSizeLimit(16 * 1024)]
        public async Task<IActionResult> SubmitContact([FromBody] ContactFormSubmitRequest request)
        {
            if (LeadError(request.Name, request.Phone, request.Email, request.Message) is { } contactErr)
                return BadRequest(new { success = false, message = contactErr });
            // Duplicate rule: same phone or email with the same message within 10 minutes is ignored (success is still returned).
            var contactSince = DateTimeOffset.UtcNow.AddMinutes(-10).ToUnixTimeMilliseconds();
            var contactPhone = (request.Phone ?? "").Trim();
            var contactEmail = (request.Email ?? "").Trim();
            if (await _context.ContactForms.AsNoTracking().AnyAsync(c => c.CreatedAt >= contactSince && c.Message == request.Message
                    && ((contactPhone.Length > 0 && c.Phone == contactPhone) || (contactEmail.Length > 0 && c.Email == contactEmail))))
                return Ok(new { success = true, message = "Contact submitted successfully" });

            var form = new ContactForm
            {
                Name = request.Name,
                Email = request.Email,
                Phone = request.Phone,
                Subject = request.Subject,
                Message = request.Message
            };
            _context.ContactForms.Add(form);
            await _context.SaveChangesAsync();
            return Ok(new { success = true, message = "Contact submitted successfully" });
        }

        [HttpGet("web-area-guide")]
        public async Task<IActionResult> GetAreaGuides()
        {
            var area_list = await _context.AreaGuideLists
                .Where(x => x.Status)
                .Select(x => new
                {
                    slug = x.Slug,
                    thumbnail = x.Thumbnail,
                    title_en = x.TitleEn,
                    title_bn = x.TitleBn
                })
                .ToListAsync();
            return Ok(new { success = true, data = new { area_list } });
        }

        [HttpGet("web-area-guide-details")]
        public async Task<IActionResult> GetAreaGuideDetails([FromQuery] string slug)
        {
            var area = await _context.AreaGuideLists.FirstOrDefaultAsync(x => x.Slug == slug && x.Status);
            if (area == null)
                return Ok(new { success = true, data = new { details = (object?)null } });

            var options = await _context.AreaGuideOptions.Where(x => x.AreaListId == area.Id && x.Status).ToListAsync();
            var optionIds = options.Select(o => o.Id).ToList();
            var details = await _context.AreaGuideDetails.Where(x => optionIds.Contains(x.OptionId) && x.Status).ToListAsync();

            var area_options = options.Select(o =>
            {
                var d = details.FirstOrDefault(x => x.OptionId == o.Id);
                return new
                {
                    title_en = o.TitleEn,
                    title_bn = o.TitleBn,
                    area_details = d == null ? null : new
                    {
                        image = d.Image,
                        first_video_url = d.FirstVideoUrl,
                        second_video_url = d.SecondVideoUrl,
                        description_en = d.DescriptionEn,
                        description_bn = d.DescriptionBn,
                        meta_description = d.MetaDescription
                    }
                };
            });

            return Ok(new
            {
                success = true,
                data = new
                {
                    details = new
                    {
                        title_en = area.TitleEn,
                        meta_description = area.MetaDescription,
                        area_options
                    }
                }
            });
        }

        [HttpGet("web-buy-and-sell")]
        public async Task<IActionResult> GetBuySellGuides()
        {
            var buy_and_sell = await _context.GuideLists
                .Where(x => x.Status)
                .Select(x => new { slug = x.Slug, thumbnail = x.Thumbnail, title_en = x.TitleEn, title_bn = x.TitleBn })
                .ToListAsync();
            return Ok(new { success = true, data = new { buy_and_sell } });
        }

        [HttpGet("web-buy-and-sell-details")]
        public async Task<IActionResult> GetBuySellDetails([FromQuery] string slug)
        {
            var guide = await _context.GuideLists.FirstOrDefaultAsync(x => x.Slug == slug && x.Status);
            if (guide == null)
                return Ok(new { success = true, data = new { buy_and_sell = (object?)null } });

            var details = await _context.GuideDetails
                .Where(x => x.GuideId == guide.Id && x.Status)
                .Select(x => new { image = x.Image, title_en = x.TitleEn, title_bn = x.TitleBn, description_en = x.DescriptionEn, description_bn = x.DescriptionBn })
                .ToListAsync();

            return Ok(new
            {
                success = true,
                data = new
                {
                    buy_and_sell = new
                    {
                        thumbnail = guide.Thumbnail,
                        title_en = guide.TitleEn,
                        title_bn = guide.TitleBn,
                        details
                    }
                }
            });
        }

        [HttpGet("web-lone-instruction")]
        public async Task<IActionResult> GetLoanInstructions()
        {
            // Singleton content block. Response envelope normalized to {success, data} (legacy returned a bare {list: {...}}).
            var instruction = await _context.LoanInstructions
                .Where(x => x.Status) // inactive instructions are never shown
                .OrderBy(x => x.Id)
                .Select(x => new { description_en = x.DescriptionEn, description_bn = x.DescriptionBn })
                .FirstOrDefaultAsync();

            return Ok(new { success = true, data = instruction });
        }

        [HttpGet("web-interior")]
        public async Task<IActionResult> GetInterior()
        {
            var interior = await _context.Interiors
                .Where(x => x.Status)
                .Select(x => new { slug = x.Slug, thumbnail = x.BannerImage, title_en = x.TitleEn, title_bn = x.TitleBn })
                .ToListAsync();

            return Ok(new { success = true, data = new { interior } });
        }

        [HttpGet("web-interior-details")]
        public async Task<IActionResult> GetInteriorDetails([FromQuery] string slug)
        {
            var item = await _context.Interiors.FirstOrDefaultAsync(x => x.Slug == slug && x.Status);
            if (item == null)
                return Ok(new { success = true, data = new { details = (object?)null } });

            var information = await _context.InteriorInfos
                .Where(x => x.InteriorId == item.Id && x.Status)
                .OrderBy(x => x.SerialNo)
                .Select(x => new { thumbnail = x.Image, title_en = x.TitleEn, title_bn = x.TitleBn, description_en = x.DescriptionEn, description_bn = x.DescriptionBn })
                .ToListAsync();

            var weprovide = await _context.WhatWeProvides
                .Where(x => x.InteriorId == item.Id && x.Status)
                .OrderBy(x => x.SerialNo)
                .Select(x => new { thumbnail = x.Icon, title_en = x.TitleEn, title_bn = x.TitleBn, description_en = x.DescriptionEn, description_bn = x.DescriptionBn })
                .ToListAsync();

            var gallery = await _context.InteriorGalleries
                .Where(x => x.InteriorId == item.Id && x.Status)
                .OrderBy(x => x.SerialNo)
                .Select(x => new { image = x.ImageUrl })
                .ToListAsync();

            var faq = await _context.InteriorFaqs
                .Where(x => x.InteriorId == item.Id && x.Status)
                .OrderBy(x => x.SerialNo)
                .Select(x => new { title_en = x.QuestionEn, title_bn = x.QuestionBn, description_en = x.AnswerEn, description_bn = x.AnswerBn })
                .ToListAsync();

            var callAway = await _context.JustCallAways.FirstOrDefaultAsync(x => x.InteriorId == item.Id && x.Status);
            var justcallaway = callAway == null ? null : new { details_en = callAway.DescriptionEn, details_bn = callAway.DescriptionBn, phone_no = callAway.PhoneNo };

            return Ok(new
            {
                success = true,
                data = new
                {
                    details = new
                    {
                        thumbnail = item.BannerImage,
                        title_en = item.TitleEn,
                        title_bn = item.TitleBn,
                        subtitle_en = item.SubtitleEn,
                        subtitle_bn = item.SubtitleBn,
                        information,
                        weprovide,
                        gallery,
                        justcallaway,
                        faq
                    }
                }
            });
        }

        [HttpGet("web-loan-benefits")]
        public async Task<IActionResult> GetLoanBenefits()
        {
            // Response envelope normalized to {success, data} (legacy returned a bare {list: [...]}).
            var benefits = await _context.LoanBenefits
                .Where(x => x.Status)
                .OrderBy(x => x.SerialNo)
                .Select(x => new { id = x.Id, thumbnail = x.Icon, title_en = x.TitleEn, title_bn = x.TitleBn, description_en = x.DescriptionEn, description_bn = x.DescriptionBn })
                .ToListAsync();
            return Ok(new { success = true, data = new { benefits } });
        }

        [HttpGet("web-loan-banks")]
        public async Task<IActionResult> GetLoanBanks()
        {
            var banks = await _context.LoanBanks
                .Where(x => x.Status)
                .OrderBy(x => x.SerialNo)
                .Select(x => new
                {
                    id = x.Id,
                    thumbnail = x.Logo,
                    title_en = x.BankName,
                    interest_rate = x.InterestRate,
                    max_loan = x.MaxLoanAmount,
                    tenure = x.MaxTenure,
                    processing_fee = x.ProcessingFee
                })
                .ToListAsync();
            return Ok(new { success = true, data = new { banks } });
        }

        [HttpPost("web-loan-apply")]
        [EnableRateLimiting("public-submit")]
        [RequestSizeLimit(16 * 1024)]
        public async Task<IActionResult> ApplyLoan([FromBody] LoanApplySubmitRequest request)
        {
            if (LeadError(request.Name, request.Phone, request.Email) is { } loanErr)
                return BadRequest(new { success = false, message = loanErr });
            // Duplicate rule: same phone or email for the same bank within 10 minutes is ignored (success is still returned).
            var loanSince = DateTimeOffset.UtcNow.AddMinutes(-10).ToUnixTimeMilliseconds();
            var loanPhone = (request.Phone ?? "").Trim();
            var loanEmail = (request.Email ?? "").Trim();
            if (await _context.LoanApplies.AsNoTracking().AnyAsync(a => a.CreatedAt >= loanSince && a.BankId == request.BankId
                    && ((loanPhone.Length > 0 && a.Phone == loanPhone) || (loanEmail.Length > 0 && a.Email == loanEmail))))
                return Ok(new { success = true, message = "Loan application submitted successfully" });

            var apply = new LoanApply
            {
                Name = request.Name,
                Email = request.Email,
                Phone = request.Phone,
                BankId = request.BankId,
                LoanAmount = request.LoanAmount,
                MonthlyIncome = request.MonthlyIncome,
                Profession = request.Profession,
                City = request.City
            };
            _context.LoanApplies.Add(apply);
            await _context.SaveChangesAsync();
            return Ok(new { success = true, message = "Loan application submitted successfully" });
        }

        [HttpGet("web-banner-ads")]
        public async Task<IActionResult> GetBannerAds()
        {
            var ads = await _context.PropertyAds
                .Where(x => x.Status && x.AdType == "banner")
                .OrderBy(x => x.SerialNo)
                .Select(x => new { id = x.Id, title_en = x.TitleEn, title_bn = x.TitleBn, image = x.ImageUrl, link_url = x.LinkUrl })
                .ToListAsync();
            return Ok(new { success = true, data = new { ads } });
        }

        [HttpGet("web-side-ads")]
        public async Task<IActionResult> GetSideAds()
        {
            var ads = await _context.PropertyAds
                .Where(x => x.Status && x.AdType == "side")
                .OrderBy(x => x.SerialNo)
                .Select(x => new { id = x.Id, title_en = x.TitleEn, title_bn = x.TitleBn, image = x.ImageUrl, link_url = x.LinkUrl })
                .ToListAsync();
            return Ok(new { success = true, data = new { ads } });
        }

        [HttpPost("web-to-add-property")]
        [EnableRateLimiting("public-submit")]
        [RequestSizeLimit(16 * 1024)]
        public async Task<IActionResult> SubmitAddProperty([FromBody] AddPropertyFormSubmitRequest request)
        {
            if (LeadError(request.Name, request.Phone, request.Email) is { } propErr)
                return BadRequest(new { success = false, message = propErr });
            // Duplicate rule: same phone or email with the same address within 10 minutes is ignored (success is still returned).
            var propSince = DateTimeOffset.UtcNow.AddMinutes(-10).ToUnixTimeMilliseconds();
            var propPhone = (request.Phone ?? "").Trim();
            var propEmail = (request.Email ?? "").Trim();
            if (await _context.AddPropertyForms.AsNoTracking().AnyAsync(f => f.CreatedAt >= propSince && f.Address == request.Address
                    && ((propPhone.Length > 0 && f.Phone == propPhone) || (propEmail.Length > 0 && f.Email == propEmail))))
                return Ok(new { success = true, message = "Property submission received successfully" });

            var form = new AddPropertyForm
            {
                Name = request.Name,
                Phone = request.Phone,
                Email = request.Email,
                PropertyType = request.PropertyType,
                Purpose = request.Purpose,
                City = request.City,
                Area = request.Area,
                Address = request.Address,
                Price = request.Price,
                Description = request.Description
            };
            _context.AddPropertyForms.Add(form);
            await _context.SaveChangesAsync();
            return Ok(new { success = true, message = "Property submission received successfully" });
        }

        [HttpPost("web-to-request-property")]
        [EnableRateLimiting("public-submit")]
        [RequestSizeLimit(16 * 1024)]
        public async Task<IActionResult> SubmitRequestProperty([FromBody] RequestPropertyFormSubmitRequest request)
        {
            if (LeadError(request.Name, request.Phone, request.Email, request.Description) is { } requestErr)
                return BadRequest(new { success = false, message = requestErr });
            // Duplicate rule: same phone or email with the same description within 10 minutes is ignored (success is still returned).
            var reqSince = DateTimeOffset.UtcNow.AddMinutes(-10).ToUnixTimeMilliseconds();
            var reqPhone = (request.Phone ?? "").Trim();
            var reqEmail = (request.Email ?? "").Trim();
            if (await _context.RequestPropertyForms.AsNoTracking().AnyAsync(f => f.CreatedAt >= reqSince && f.Description == request.Description
                    && ((reqPhone.Length > 0 && f.Phone == reqPhone) || (reqEmail.Length > 0 && f.Email == reqEmail))))
                return Ok(new { success = true, message = "Property request received successfully" });

            var form = new RequestPropertyForm
            {
                Name = request.Name,
                Phone = request.Phone,
                Email = request.Email,
                PropertyType = request.PropertyType,
                Purpose = request.Purpose,
                City = request.City,
                Area = request.Area,
                Budget = request.Budget,
                Description = request.Description
            };
            _context.RequestPropertyForms.Add(form);
            await _context.SaveChangesAsync();
            return Ok(new { success = true, message = "Property request received successfully" });
        }

        [HttpGet("privacy-policy")]
        public async Task<IActionResult> GetPrivacyPolicy()
        {
            var p = await _context.PrivacyPolicies.FirstOrDefaultAsync(x => x.Status);
            var policy = p == null ? null : new { policy_en = p.PolicyEn, policy_bn = p.PolicyBn };
            return Ok(new { success = true, data = new { policy } });
        }

        [HttpGet("our-team/list")]
        public async Task<IActionResult> GetOurTeamList()
        {
            var team = await _context.OurTeams
                .Where(x => x.Status)
                .OrderBy(x => x.SortOrder)
                .Select(x => new { thumbnail = x.ImageUrl, name_en = x.NameEn, designation_en = x.DesignationEn })
                .ToListAsync();
            return Ok(new { success = true, data = new { team } });
        }

        [HttpPost("upload-cv")]
        [EnableRateLimiting("public-submit")]
        [RequestSizeLimit(16 * 1024)]
        public async Task<IActionResult> UploadCv([FromBody] CvBankSubmitRequest request)
        {
            if (LeadError(request.Name, request.Phone, request.Email, request.CoverLetter) is { } cvErr)
                return BadRequest(new { success = false, message = cvErr });
            // Duplicate rule: same phone or email for the same position within 10 minutes is ignored (success is still returned).
            var cvSince = DateTimeOffset.UtcNow.AddMinutes(-10).ToUnixTimeMilliseconds();
            var cvPhone = (request.Phone ?? "").Trim();
            var cvEmail = (request.Email ?? "").Trim();
            if (await _context.CvBanks.AsNoTracking().AnyAsync(c => c.CreatedAt >= cvSince && c.AppliedPosition == request.AppliedPosition
                    && ((cvPhone.Length > 0 && c.Phone == cvPhone) || (cvEmail.Length > 0 && c.Email == cvEmail))))
                return Ok(new { success = true, message = "CV submitted successfully" });

            var cv = new CvBank
            {
                Name = request.Name,
                Email = request.Email,
                Phone = request.Phone,
                CvFileUrl = request.CvFileUrl,
                CoverLetter = request.CoverLetter,
                AppliedPosition = request.AppliedPosition
            };
            _context.CvBanks.Add(cv);
            await _context.SaveChangesAsync();
            return Ok(new { success = true, message = "CV submitted successfully" });
        }
    }
}
