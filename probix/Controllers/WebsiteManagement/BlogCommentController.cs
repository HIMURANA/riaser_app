using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProBix.Entity.Website;
using ProBix.Model.Website;
using ProBix.Repository;

using ProBix.Service;
using ProBix.Service.Access;

namespace ProBix.Controllers.WebsiteManagement
{
    // No create endpoint here - comments are only ever created by the public site
    // (see WebsitePublicController's web-blog-comment). Admin only moderates (toggle status) or deletes.
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    [RequirePermission("blog_management")] // website screen; flag from HTTP method
    public class BlogCommentController : ControllerBase
    {
        private readonly IMapper _mapper;
        private readonly IRepository<BlogComment> _repository;
        private readonly IRepository<BlogPost> _blogPostRepository;

        public BlogCommentController(IMapper mapper, IRepository<BlogComment> repository, IRepository<BlogPost> blogPostRepository)
        {
            _mapper = mapper;
            _repository = repository;
            _blogPostRepository = blogPostRepository;
        }

        [HttpGet()]
        public async Task<IActionResult> GetAll([FromQuery] int? blogId)
        {
            try
            {
                var items = await _repository.GetAsync();

                if (items == null)
                    return Ok(new { success = false, message = "Blog Comment Get failed!" });

                var filtered = blogId.HasValue ? items.Where(x => x.BlogId == blogId.Value) : items;
                var posts = await _blogPostRepository.GetAsync();

                var data = filtered.OrderByDescending(x => x.Id).Select(x => new
                {
                    id = x.Id,
                    blog_id = x.BlogId,
                    blog_title_en = posts.FirstOrDefault(p => p.Id == x.BlogId)?.TitleEn,
                    name = x.Name,
                    email = x.Email,
                    comment = x.Comment,
                    status = x.Status,
                    created_at = x.CreatedAt
                });

                return Ok(new { success = true, data });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPatch()]
        public async Task<IActionResult> Update([FromBody] BlogCommentUpdateRequest request)
        {
            try
            {
                var existingEntity = await _repository.FindOneAsync(p => p.Id.Equals(request.Id));

                if (existingEntity == null)
                    return Ok(new { success = false, message = "Not Exist!" });

                await _repository.UpdatePartialAsync(existingEntity, request);

                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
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
                return StatusCode(500, new { error = ex.Message });
            }
        }
    }
}
