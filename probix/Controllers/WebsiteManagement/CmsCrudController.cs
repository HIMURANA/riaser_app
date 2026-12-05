using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity;
using ProBix.Service;
using ProBix.Service.Access;

namespace ProBix.Controllers.WebsiteManagement
{
    /// Generic admin CRUD for the small website-content tables. A derived controller only names the content key (permission) and,
    /// optionally, the ordering. The admin screen always sends the whole record, so PATCH replaces every editable column
    /// (never the id or the audit columns) and the entity itself is the contract: no request/update DTO pair per table.
    /// Read = list, Write = add / change, Delete = remove (content-key permissions, granted per role in the admin).
    [ApiController]
    [Authorize]
    [PermissionCheckedInCode("each action checks its content key in the controller / workflow service")]
    public abstract class CmsCrudController<T> : ControllerBase where T : BaseEntity, new()
    {
        protected readonly AppDbContext _db;
        private readonly IMenuPermissionChecker _permissions;

        protected CmsCrudController(AppDbContext db, IMenuPermissionChecker permissions)
        {
            _db = db;
            _permissions = permissions;
        }

        protected abstract string ContentKey { get; }
        protected virtual IQueryable<T> Order(IQueryable<T> q) => q.OrderByDescending(x => x.Id);
        protected virtual IQueryable<T> Filter(IQueryable<T> q) => q;
        /// Hook for validation / normalisation; return an error message to reject.
        protected virtual Task<string?> BeforeSaveAsync(T entity, bool isNew) => Task.FromResult<string?>(null);
        protected virtual Task AfterChangeAsync() => Task.CompletedTask;
        /// Hook run before a record is removed (e.g. to remove its children); return an error message to refuse.
        protected virtual Task<string?> BeforeDeleteAsync(T entity) => Task.FromResult<string?>(null);
        /// True for a screen that edits exactly one row (site settings): a second row can never be added and the row cannot be deleted.
        protected virtual bool Singleton => false;

        private async Task<IActionResult?> Deny(EPermissionType type) =>
            await _permissions.HasAsync(User, ContentKey, type) ? null : StatusCode(403, new { success = false, message = "You don't have permission for this action." });

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            if (await Deny(EPermissionType.Read) is { } denied) return denied;
            var items = await Order(Filter(_db.Set<T>().AsNoTracking())).ToListAsync();
            return Ok(new { success = true, data = items });
        }

        [HttpPut]
        public async Task<IActionResult> Add([FromBody] T body)
        {
            if (await Deny(EPermissionType.Write) is { } denied) return denied;
            if (Singleton && await _db.Set<T>().AnyAsync()) return Ok(new { success = false, message = "This screen keeps one record: edit it instead of adding another." });
            body.Id = 0;
            body.CreatedBy = 0; // set from the signed-in user by the DbContext
            if (await BeforeSaveAsync(body, true) is { } error) return Ok(new { success = false, message = error });
            _db.Set<T>().Add(body);
            await _db.SaveChangesAsync();
            await AfterChangeAsync();
            return Ok(new { success = true, data = body });
        }

        [HttpPatch]
        public async Task<IActionResult> Update([FromBody] T body)
        {
            if (await Deny(EPermissionType.Write) is { } denied) return denied;
            var existing = await _db.Set<T>().FirstOrDefaultAsync(x => x.Id == body.Id);
            if (existing == null) return Ok(new { success = false, message = "Not found." });
            if (await BeforeSaveAsync(body, false) is { } error) return Ok(new { success = false, message = error });

            var createdBy = existing.CreatedBy;
            var createdAt = existing.CreatedAt;
            _db.Entry(existing).CurrentValues.SetValues(body);
            existing.CreatedBy = createdBy;
            existing.CreatedAt = createdAt;
            await _db.SaveChangesAsync();
            await AfterChangeAsync();
            return Ok(new { success = true });
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            if (await Deny(EPermissionType.Delete) is { } denied) return denied;
            if (Singleton) return Ok(new { success = false, message = "This record cannot be deleted; edit it instead." });
            var existing = await _db.Set<T>().FirstOrDefaultAsync(x => x.Id == id);
            if (existing == null) return Ok(new { success = false, message = "Not found." });
            if (await BeforeDeleteAsync(existing) is { } error) return Ok(new { success = false, message = error });
            _db.Set<T>().Remove(existing);
            await _db.SaveChangesAsync();
            await AfterChangeAsync();
            return Ok(new { success = true });
        }
    }

    [Route("api/site-sections")]
    public class SiteSectionAdminController : CmsCrudController<ProBix.Entity.Website.SiteSection>
    {
        public SiteSectionAdminController(AppDbContext db, IMenuPermissionChecker p) : base(db, p) { }
        protected override string ContentKey => "site_sections";
        protected override IQueryable<ProBix.Entity.Website.SiteSection> Order(IQueryable<ProBix.Entity.Website.SiteSection> q) => q.OrderBy(x => x.PageKey).ThenBy(x => x.SerialNo);
        protected override async Task<string?> BeforeSaveAsync(ProBix.Entity.Website.SiteSection e, bool isNew)
        {
            e.PageKey = (e.PageKey ?? "").Trim().ToLowerInvariant();
            e.SectionKey = (e.SectionKey ?? "").Trim().ToLowerInvariant();
            if (!PublicContentRegistry.IsPage(e.PageKey) || !PublicContentRegistry.IsSection(e.PageKey, e.SectionKey))
                return "This page or section is not registered for public editing.";
            e.SerialNo = PublicContentRules.ClampSerial(e.SerialNo);
            e.EyebrowEn = PublicContentRules.Short(e.EyebrowEn, 200);
            e.EyebrowBn = PublicContentRules.Short(e.EyebrowBn, 200);
            e.TitleEn = PublicContentRules.Short(e.TitleEn, 300);
            e.TitleBn = PublicContentRules.Short(e.TitleBn, 300);
            e.SubtitleEn = PublicContentRules.Short(e.SubtitleEn, 1000);
            e.SubtitleBn = PublicContentRules.Short(e.SubtitleBn, 1000);
            e.CtaLabelEn = PublicContentRules.Short(e.CtaLabelEn, 120);
            e.CtaLabelBn = PublicContentRules.Short(e.CtaLabelBn, 120);
            e.CtaUrl = PublicContentRules.Short(e.CtaUrl, 500);
            if (PublicContentRules.LinkError(e.CtaUrl) is { } linkError) return linkError;
            var hasCtaLabel = e.CtaLabelEn != null || e.CtaLabelBn != null;
            if (hasCtaLabel != (e.CtaUrl != null)) return "A call-to-action needs both a label and a link, or neither.";
            if (await _db.SiteSections.AnyAsync(x => x.PageKey == e.PageKey && x.SectionKey == e.SectionKey && x.Id != e.Id))
                return "This page section already exists: edit that row instead.";
            return null;
        }
    }

    [Route("api/site-blocks")]
    public class SiteBlockAdminController : CmsCrudController<ProBix.Entity.Website.SiteBlock>
    {
        public SiteBlockAdminController(AppDbContext db, IMenuPermissionChecker p) : base(db, p) { }
        protected override string ContentKey => "site_blocks";
        protected override IQueryable<ProBix.Entity.Website.SiteBlock> Order(IQueryable<ProBix.Entity.Website.SiteBlock> q) => q.OrderBy(x => x.PageKey).ThenBy(x => x.SectionKey).ThenBy(x => x.SerialNo).ThenBy(x => x.Id);
        protected override async Task<string?> BeforeSaveAsync(ProBix.Entity.Website.SiteBlock e, bool isNew)
        {
            e.PageKey = (e.PageKey ?? "").Trim().ToLowerInvariant();
            e.SectionKey = (e.SectionKey ?? "").Trim().ToLowerInvariant();
            e.SerialNo = PublicContentRules.ClampSerial(e.SerialNo);
            if (!PublicContentRegistry.IsPage(e.PageKey) || !PublicContentRegistry.IsBlockSection(e.PageKey, e.SectionKey))
                return "This page or block section is not registered for public editing.";
            e.TitleEn = PublicContentRules.Short(e.TitleEn, 300);
            e.TitleBn = PublicContentRules.Short(e.TitleBn, 300);
            e.SubtitleEn = PublicContentRules.Short(e.SubtitleEn, 1000);
            e.SubtitleBn = PublicContentRules.Short(e.SubtitleBn, 1000);
            e.CtaEn = PublicContentRules.Short(e.CtaEn, 120);
            e.CtaBn = PublicContentRules.Short(e.CtaBn, 120);
            e.Value = PublicContentRules.Short(e.Value, 60);
            e.Icon = PublicContentRules.Short(e.Icon, 60)?.ToLowerInvariant();
            e.LinkUrl = PublicContentRules.Short(e.LinkUrl, 500);
            e.Image = PublicContentRules.Short(e.Image, 500);
            e.BodyEn = PublicContentRules.Rich(e.BodyEn);
            e.BodyBn = PublicContentRules.Rich(e.BodyBn);
            e.ExtraJson = PublicContentRules.Short(e.ExtraJson, 4000);
            if (PublicContentRules.IconError(e.Icon) is { } iconError) return iconError;
            if (PublicContentRules.LinkError(e.LinkUrl) is { } linkError) return linkError;
            if (PublicContentRules.ImageError(e.Image) is { } imageError) return imageError;
            if (PublicContentRules.JsonError(e.ExtraJson, "Extra data") is { } jsonError) return jsonError;
            var hasContent = new[] { e.TitleEn, e.TitleBn, e.SubtitleEn, e.SubtitleBn, e.BodyEn, e.BodyBn, e.Value, e.Image }.Any(v => v != null);
            if (!hasContent) return "A block needs a title, text, a value or an image.";
            if (await _db.SiteBlocks.AnyAsync(x => x.PageKey == e.PageKey && x.SectionKey == e.SectionKey && x.SerialNo == e.SerialNo && x.Id != e.Id))
                return "This order number is already used in that section.";
            return null;
        }
    }

    [Route("api/career-values")]
    [RequirePermission("site_blocks")] // website screen; flag from HTTP method (also checked in each action)
    public class CareerValuesAdminController : ControllerBase
    {
        protected readonly AppDbContext _db;
        private readonly IMenuPermissionChecker _permissions;
        public CareerValuesAdminController(AppDbContext db, IMenuPermissionChecker permissions) { _db = db; _permissions = permissions; }
        private Task<bool> Can(EPermissionType type) => _permissions.HasAsync(User, "site_blocks", type);
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            if (!await Can(EPermissionType.Read)) return StatusCode(403, new { success = false, message = "You don't have permission for this action." });
            var items = await _db.SiteBlocks.AsNoTracking().Where(x => x.PageKey == "career" && x.SectionKey == "core_values").OrderBy(x => x.SerialNo).ThenBy(x => x.Id).ToListAsync();
            return Ok(new { success = true, data = items });
        }
        [HttpPut]
        public async Task<IActionResult> Add([FromBody] ProBix.Entity.Website.SiteBlock body)
        {
            if (!await Can(EPermissionType.Write)) return StatusCode(403, new { success = false, message = "You don't have permission for this action." });
            if (string.IsNullOrWhiteSpace(body.TitleEn) && string.IsNullOrWhiteSpace(body.TitleBn)) return Ok(new { success = false, message = "A value title is required." });
            body.Id = 0; body.PageKey = "career"; body.SectionKey = "core_values"; body.SerialNo = Math.Max(1, body.SerialNo); body.CreatedBy = 0;
            _db.SiteBlocks.Add(body); await _db.SaveChangesAsync(); return Ok(new { success = true, data = body });
        }
        [HttpPatch]
        public async Task<IActionResult> Update([FromBody] ProBix.Entity.Website.SiteBlock body)
        {
            if (!await Can(EPermissionType.Write)) return StatusCode(403, new { success = false, message = "You don't have permission for this action." });
            var item = await _db.SiteBlocks.FirstOrDefaultAsync(x => x.Id == body.Id && x.PageKey == "career" && x.SectionKey == "core_values");
            if (item == null) return Ok(new { success = false, message = "Not found." });
            if (string.IsNullOrWhiteSpace(body.TitleEn) && string.IsNullOrWhiteSpace(body.TitleBn)) return Ok(new { success = false, message = "A value title is required." });
            var createdBy = item.CreatedBy; var createdAt = item.CreatedAt; _db.Entry(item).CurrentValues.SetValues(body); item.PageKey = "career"; item.SectionKey = "core_values"; item.SerialNo = Math.Max(1, item.SerialNo); item.CreatedBy = createdBy; item.CreatedAt = createdAt;
            await _db.SaveChangesAsync(); return Ok(new { success = true });
        }
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            if (!await Can(EPermissionType.Delete)) return StatusCode(403, new { success = false, message = "You don't have permission for this action." });
            var item = await _db.SiteBlocks.FirstOrDefaultAsync(x => x.Id == id && x.PageKey == "career" && x.SectionKey == "core_values");
            if (item == null) return Ok(new { success = false, message = "Not found." });
            _db.SiteBlocks.Remove(item); await _db.SaveChangesAsync(); return Ok(new { success = true });
        }
    }

    [Route("api/area-highlights")]
    public class AreaHighlightAdminController : CmsCrudController<ProBix.Entity.Website.AreaHighlight>
    {
        public AreaHighlightAdminController(AppDbContext db, IMenuPermissionChecker p) : base(db, p) { }
        protected override string ContentKey => "area_highlights";
        protected override IQueryable<ProBix.Entity.Website.AreaHighlight> Order(IQueryable<ProBix.Entity.Website.AreaHighlight> q) => q.OrderBy(x => x.SerialNo).ThenBy(x => x.Id);
        protected override Task<string?> BeforeSaveAsync(ProBix.Entity.Website.AreaHighlight e, bool isNew)
        {
            if (string.IsNullOrWhiteSpace(e.Slug)) e.Slug = Slugify(e.NameEn);
            else e.Slug = Slugify(e.Slug);
            return Task.FromResult<string?>(null);
        }
        public static string Slugify(string s) =>
            System.Text.RegularExpressions.Regex.Replace((s ?? "").Trim().ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');
    }

    [Route("api/property-tags")]
    public class PropertyTagAdminController : CmsCrudController<ProBix.Entity.Website.PropertyTag>
    {
        public PropertyTagAdminController(AppDbContext db, IMenuPermissionChecker p) : base(db, p) { }
        protected override string ContentKey => "property_tags";
        protected override IQueryable<ProBix.Entity.Website.PropertyTag> Order(IQueryable<ProBix.Entity.Website.PropertyTag> q) => q.OrderBy(x => x.Tag).ThenBy(x => x.SerialNo).ThenByDescending(x => x.Id);
        protected override Task<string?> BeforeSaveAsync(ProBix.Entity.Website.PropertyTag e, bool isNew)
        {
            e.PropertyId = (e.PropertyId ?? "").Trim();
            e.Tag = (e.Tag ?? "").Trim().ToLowerInvariant();
            if (e.PropertyId.Length == 0) return Task.FromResult<string?>("Property ID is required.");
            if (!ProBix.Entity.Website.PropertyTag.All.Contains(e.Tag)) return Task.FromResult<string?>("Tag must be hot, urgent or exclusive.");
            return Task.FromResult<string?>(null);
        }
    }

    [Route("api/testimonials")]
    public class TestimonialAdminController : CmsCrudController<ProBix.Entity.Website.Testimonial>
    {
        public TestimonialAdminController(AppDbContext db, IMenuPermissionChecker p) : base(db, p) { }
        protected override string ContentKey => "testimonials";
        protected override IQueryable<ProBix.Entity.Website.Testimonial> Order(IQueryable<ProBix.Entity.Website.Testimonial> q) => q.OrderBy(x => x.SerialNo).ThenBy(x => x.Id);
        protected override Task<string?> BeforeSaveAsync(ProBix.Entity.Website.Testimonial e, bool isNew)
        {
            e.Rating = Math.Clamp(e.Rating, 1, 5);
            return Task.FromResult<string?>(null);
        }
    }
}
