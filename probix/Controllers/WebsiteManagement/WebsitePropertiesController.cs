using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Product;
using ProBix.Entity.Website;
using ProBix.Service;
using ProBix.Service.Access;
using ProBix.Service.Listing;

namespace ProBix.Controllers.WebsiteManagement
{
    /// Admin API of "Onboarded Properties": the properties that were approved for onboarding, with what the website shows about each one
    /// (PI code = the public Property ID, public description, published or hidden) and its Home-page tags (hot / urgent / exclusive).
    /// A property is on the website when the LATEST release decision (ApproveOnboard / RejectOnboard / RejectListing / SoldOut) is an
    /// ApproveOnboard with IsPublished = true. Publishing or hiding therefore adds a new ApproveOnboard activity (history is kept).
    /// Content key `onboarded_properties`: Read = list, Write = edit / publish / tag.
    [ApiController]
    [Authorize]
    [Route("api/website-properties")]
    public class WebsitePropertiesController : ControllerBase
    {
        private static readonly ProductOnboardStatus[] Decisions =
        {
            ProductOnboardStatus.ApproveOnboard, ProductOnboardStatus.RejectOnboard, ProductOnboardStatus.RejectListing, ProductOnboardStatus.SoldOut
        };

        private readonly AppDbContext _db;
        private readonly IMenuPermissionChecker _permissions;
        private readonly IPublicListingStore _store;

        public WebsitePropertiesController(AppDbContext db, IMenuPermissionChecker permissions, IPublicListingStore store)
        {
            _db = db;
            _permissions = permissions;
            _store = store;
        }

        private sealed record Onboarded(int ProductId, bool Published, long At);

        /// Properties whose latest release decision is "approved" (published or hidden).
        private async Task<List<Onboarded>> OnboardedAsync()
        {
            var decisions = await _db.ProductOnboardActivities.AsNoTracking()
                .Where(a => Decisions.Contains(a.Status))
                .Select(a => new { a.ProductId, a.Status, a.IsPublished, a.CreatedAt, a.Id })
                .ToListAsync();
            return decisions.GroupBy(d => d.ProductId)
                .Select(g => g.OrderByDescending(d => d.CreatedAt).ThenByDescending(d => d.Id).First())
                .Where(d => d.Status == ProductOnboardStatus.ApproveOnboard)
                .Select(d => new Onboarded(d.ProductId, d.IsPublished == true, d.CreatedAt))
                .ToList();
        }

        /// GET api/website-properties?q=&state=all|published|hidden&page=1&page_size=20
        [HttpGet]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> List([FromQuery] string? q, [FromQuery] string? state, [FromQuery] int page = 1, [FromQuery] int page_size = 20)
        {
            if (!await _permissions.HasAsync(User, "onboarded_properties", EPermissionType.Read)) return StatusCode(403, new { success = false, message = "You don't have permission to view this." });
            page = Math.Max(1, page);
            page_size = Math.Clamp(page_size, 5, 100);

            var onboarded = await OnboardedAsync();
            var byId = onboarded.ToDictionary(o => o.ProductId);
            var ids = byId.Keys.ToList();

            var query = _db.ProductBasicInfo.AsNoTracking().Where(p => ids.Contains(p.Id));
            if (!string.IsNullOrWhiteSpace(q))
            {
                var term = q.Trim();
                query = query.Where(p => (p.PropertyId != null && p.PropertyId.Contains(term)) || (p.Title != null && p.Title.Contains(term)));
            }
            var rows = await query
                .Select(p => new
                {
                    p.Id, p.PropertyId, p.Title, p.PublicDescription, p.Purpose,
                    Type = p.PropertyType != null ? p.PropertyType.Name : null,
                    Area = p.Area != null ? p.Area.Name : null,
                })
                .ToListAsync();

            var items = rows.Select(r => new { r, o = byId[r.Id] })
                .Where(x => state == "published" ? x.o.Published : state == "hidden" ? !x.o.Published : true)
                .OrderByDescending(x => x.o.At)
                .ToList();
            var total = items.Count;
            var pageItems = items.Skip((page - 1) * page_size).Take(page_size).ToList();

            var pageIds = pageItems.Select(x => x.r.Id).ToList();
            var prices = await _db.ProductPrice.AsNoTracking().Where(p => pageIds.Contains(p.PropertyId))
                .GroupBy(p => p.PropertyId).Select(g => new { Id = g.Key, Price = g.OrderByDescending(x => x.Id).Select(x => x.OfferPrice).First() }).ToDictionaryAsync(x => x.Id, x => x.Price);
            var codes = pageItems.Select(x => x.r.PropertyId ?? "").Where(c => c != "").ToList();
            var tags = (await _db.PropertyTags.AsNoTracking().Where(t => codes.Contains(t.PropertyId) && t.Status).ToListAsync())
                .GroupBy(t => t.PropertyId).ToDictionary(g => g.Key, g => g.Select(t => t.Tag).Distinct().ToList());

            return Ok(new
            {
                success = true,
                data = new
                {
                    total,
                    published = onboarded.Count(o => o.Published),
                    hidden = onboarded.Count(o => !o.Published),
                    items = pageItems.Select(x => new
                    {
                        id = x.r.Id,
                        property_id = x.r.PropertyId,
                        title = x.r.Title,
                        public_description = x.r.PublicDescription,
                        purpose = x.r.Purpose.ToString(),
                        type = x.r.Type,
                        area = x.r.Area,
                        price = prices.TryGetValue(x.r.Id, out var pr) ? pr : (decimal?)null,
                        is_published = x.o.Published,
                        onboarded_at = x.o.At,
                        tags = x.r.PropertyId != null && tags.TryGetValue(x.r.PropertyId, out var t) ? t : new List<string>(),
                    })
                }
            });
        }

        /// GET api/website-properties/options?q= — the published properties as choices (for the Website Tags dropdown): PI code + short description.
        [HttpGet("options")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Options([FromQuery] string? q)
        {
            // the tag screen and this list share the "tags" permission: anyone who may see tags may pick a property
            if (!await _permissions.HasAsync(User, "property_tags", EPermissionType.Read) && !await _permissions.HasAsync(User, "onboarded_properties", EPermissionType.Read))
                return StatusCode(403, new { success = false, message = "You don't have permission to view this." });
            var ids = (await OnboardedAsync()).Where(o => o.Published).Select(o => o.ProductId).ToList();
            var query = _db.ProductBasicInfo.AsNoTracking().Where(p => ids.Contains(p.Id) && p.PropertyId != null && p.PropertyId != "");
            if (!string.IsNullOrWhiteSpace(q)) { var t = q.Trim(); query = query.Where(p => p.PropertyId!.Contains(t) || (p.Title != null && p.Title.Contains(t))); }
            var rows = await query.OrderBy(p => p.PropertyId).Take(2000)
                .Select(p => new { p.PropertyId, p.Title, Type = p.PropertyType != null ? p.PropertyType.Name : null, Area = p.Area != null ? p.Area.Name : null, p.Purpose })
                .ToListAsync();
            return Ok(new
            {
                success = true,
                data = rows.Select(r => new
                {
                    value = r.PropertyId,
                    label = $"{r.PropertyId} · {(string.IsNullOrWhiteSpace(r.Title) ? $"{r.Type} for {r.Purpose}".Trim() : r.Title)}{(string.IsNullOrWhiteSpace(r.Area) ? "" : " · " + r.Area)}",
                })
            });
        }

        public class SaveRequest
        {
            public string? PropertyId { get; set; }
            public string? Title { get; set; }
            public string? PublicDescription { get; set; }
            public bool IsPublished { get; set; }
            /// hot / urgent / exclusive; null = leave the tags alone
            public List<string>? Tags { get; set; }
        }

        /// PATCH api/website-properties/{id} — PI code, title, public description, published / hidden and tags of one onboarded property.
        [HttpPatch("{id:int}")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Save(int id, [FromBody] SaveRequest r)
        {
            if (!await _permissions.HasAsync(User, "onboarded_properties", EPermissionType.Write)) return StatusCode(403, new { success = false, message = "You don't have permission to do this." });

            var onboarded = (await OnboardedAsync()).FirstOrDefault(o => o.ProductId == id);
            if (onboarded == null) return Ok(new { success = false, message = "This property is not onboarded." });
            var product = await _db.ProductBasicInfo.FirstOrDefaultAsync(p => p.Id == id);
            if (product == null) return Ok(new { success = false, message = "Property not found." });

            var code = (r.PropertyId ?? "").Trim();
            if (code.Length == 0) return Ok(new { success = false, message = "PI code is required: it is the number visitors use to find the property." });
            if (code.Length > 40) return Ok(new { success = false, message = "PI code is too long." });
            if (await _db.ProductBasicInfo.AnyAsync(p => p.Id != id && p.PropertyId == code)) return Ok(new { success = false, message = $"The PI code {code} belongs to another property." });
            var description = string.IsNullOrWhiteSpace(r.PublicDescription) ? null : r.PublicDescription.Trim();
            if ((description?.Length ?? 0) > 6000) return Ok(new { success = false, message = "The description is too long (6000 characters at most)." });
            if (r.IsPublished && string.IsNullOrWhiteSpace(code)) return Ok(new { success = false, message = "A property needs a PI code to be published." });

            var oldCode = product.PropertyId;
            product.PropertyId = code;
            if (!string.IsNullOrWhiteSpace(r.Title)) product.Title = r.Title.Trim();
            product.PublicDescription = description;

            if (onboarded.Published != r.IsPublished)
                _db.ProductOnboardActivities.Add(new ProductOnboardActivity { ProductId = id, Status = ProductOnboardStatus.ApproveOnboard, IsPublished = r.IsPublished, Remarks = r.IsPublished ? "Published from Onboarded Properties" : "Hidden from Onboarded Properties" });

            // tags follow the PI code (a renamed code keeps its tags)
            var codeTags = await _db.PropertyTags.Where(t => t.PropertyId == oldCode || t.PropertyId == code).ToListAsync();
            foreach (var t in codeTags.Where(t => t.PropertyId != code)) t.PropertyId = code;
            if (r.Tags != null)
            {
                var wanted = r.Tags.Select(t => (t ?? "").Trim().ToLowerInvariant()).Where(t => PropertyTag.All.Contains(t)).Distinct().ToHashSet();
                var current = codeTags.Where(t => t.PropertyId == code).ToList();
                foreach (var t in current.Where(t => !wanted.Contains(t.Tag))) _db.PropertyTags.Remove(t);
                foreach (var tag in wanted.Where(w => !current.Any(t => t.Tag == w)))
                    _db.PropertyTags.Add(new PropertyTag { PropertyId = code, Tag = tag, Status = true, SerialNo = 1 });
            }

            await _db.SaveChangesAsync();
            _store.Invalidate(); // the public search picks the change up on its next refresh tick
            return Ok(new { success = true });
        }
    }
}
