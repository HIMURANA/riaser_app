using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProBix.Entity.Website;
using ProBix.Model.Website;
using ProBix.Repository;
using System.Text.RegularExpressions;

using ProBix.Service;
using ProBix.Service.Access;

namespace ProBix.Controllers.WebsiteManagement
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    [RequirePermission("blog_management")] // website screen; flag from HTTP method
    public class BlogPostController : ControllerBase
    {
        private readonly IMapper _mapper;
        private readonly IRepository<BlogPost> _repository;
        private readonly IRepository<BlogCategory> _categoryRepository;

        public BlogPostController(IMapper mapper, IRepository<BlogPost> repository, IRepository<BlogCategory> categoryRepository)
        {
            _mapper = mapper;
            _repository = repository;
            _categoryRepository = categoryRepository;
        }

        // Slug is generated once at creation and never auto-changed on update, so permalinks stay stable.
        private async Task<string> GenerateUniqueSlugAsync(string titleEn)
        {
            var baseSlug = Regex.Replace(titleEn.ToLowerInvariant().Trim(), @"[^a-z0-9]+", "-").Trim('-');
            if (string.IsNullOrEmpty(baseSlug))
                baseSlug = "post";

            var slug = baseSlug;
            var suffix = 2;
            while ((await _repository.FindAsync(x => x.Slug == slug)).Any())
            {
                slug = $"{baseSlug}-{suffix}";
                suffix++;
            }

            return slug;
        }

        /// "Flat,  Legal ,flat" -> "flat, legal" (lower case, trimmed, unique, at most 12).
        private static string? NormalizeTags(string? tags)
        {
            if (string.IsNullOrWhiteSpace(tags)) return null;
            var list = tags.Split(new[] { ',', ';', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(t => t.ToLowerInvariant()).Where(t => t.Length is > 0 and <= 40).Distinct().Take(12);
            var joined = string.Join(", ", list);
            return joined.Length == 0 ? null : (joined.Length > 300 ? joined[..300] : joined);
        }

        [HttpGet()]
        public async Task<IActionResult> GetAll()
        {
            try
            {
                var items = await _repository.GetAsync();

                if (items == null)
                    return Ok(new { success = false, message = "Blog Post Get failed!" });

                var categories = await _categoryRepository.GetAsync();

                var data = items.OrderByDescending(x => x.Id).Select(x => new
                {
                    id = x.Id,
                    title_en = x.TitleEn,
                    title_bn = x.TitleBn,
                    slug = x.Slug,
                    content_en = x.ContentEn,
                    content_bn = x.ContentBn,
                    category_id = x.CategoryId,
                    category_name_en = categories.FirstOrDefault(c => c.Id == x.CategoryId)?.NameEn,
                    author_name = x.AuthorName,
                    image_url = x.ImageUrl,
                    meta_description = x.MetaDescription,
                    views = x.Views,
                    excerpt_en = x.ExcerptEn,
                    excerpt_bn = x.ExcerptBn,
                    tags = x.Tags,
                    featured = x.Featured,
                    reading_minutes = x.ReadingMinutes,
                    published_at = x.PublishedAt,
                    seo_title = x.SeoTitle,
                    status = x.Status,
                    created_at = x.CreatedAt,
                    updated_at = x.UpdatedAt
                });

                return Ok(new { success = true, data });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Something went wrong. Please try again." });
            }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetOne(int id)
        {
            try
            {
                var post = await _repository.FindOneAsync(p => p.Id.Equals(id));

                if (post == null)
                    return Ok(new { success = false, message = "Not Exist!" });

                return Ok(new { success = true, data = post });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Something went wrong. Please try again." });
            }
        }

        [HttpPut()]
        public async Task<IActionResult> Add([FromBody] BlogPostRequest request)
        {
            try
            {
                var category = await _categoryRepository.FindOneAsync(p => p.Id.Equals(request.CategoryId));
                if (category == null)
                    return Ok(new { success = false, message = "Selected category does not exist!" });

                var entity = _mapper.Map<BlogPost>(request);
                entity.Slug = await GenerateUniqueSlugAsync(entity.TitleEn);
                entity.PublishedAt ??= DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                entity.Tags = NormalizeTags(entity.Tags);

                var createResult = await _repository.AddAsync(entity);

                if (createResult == null)
                    return Ok(new { success = false, message = "Blog Post Add failed!" });

                return Ok(new { success = true, data = createResult });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Something went wrong. Please try again." });
            }
        }

        [HttpPatch()]
        public async Task<IActionResult> Update([FromBody] BlogPostUpdateRequest request)
        {
            try
            {
                var existingEntity = await _repository.FindOneAsync(p => p.Id.Equals(request.Id));

                if (existingEntity == null)
                    return Ok(new { success = false, message = "Not Exist!" });

                if (request.CategoryId.HasValue)
                {
                    var category = await _categoryRepository.FindOneAsync(p => p.Id.Equals(request.CategoryId.Value));
                    if (category == null)
                        return Ok(new { success = false, message = "Selected category does not exist!" });
                }

                request.Tags = NormalizeTags(request.Tags);
                await _repository.UpdatePartialAsync(existingEntity, request);

                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Something went wrong. Please try again." });
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var existingEntity = await _repository.FindOneAsync(p => p.Id.Equals(id));

                if (existingEntity == null)
                    return Ok(new { success = false, message = "Not Exist!" });

                await _repository.DeleteAsync(existingEntity);

                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Something went wrong. Please try again." });
            }
        }
    }
}
