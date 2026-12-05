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
    [RequirePermission("buy_sell_guides")] // website screen; flag from HTTP method
    public class GuideDetailController : ControllerBase
    {
        private readonly IMapper _mapper;
        private readonly IRepository<GuideDetail> _repository;

        public GuideDetailController(IMapper mapper, IRepository<GuideDetail> repository)
        {
            _mapper = mapper;
            _repository = repository;
        }

        // Slug is generated once at creation and never auto-changed on update, matching BlogPostController's pattern.
        private async Task<string> GenerateUniqueSlugAsync(string titleEn)
        {
            var baseSlug = Regex.Replace(titleEn.ToLowerInvariant().Trim(), @"[^a-z0-9]+", "-").Trim('-');
            if (string.IsNullOrEmpty(baseSlug))
                baseSlug = "step";

            var slug = baseSlug;
            var suffix = 2;
            while ((await _repository.FindAsync(x => x.Slug == slug)).Any())
            {
                slug = $"{baseSlug}-{suffix}";
                suffix++;
            }

            return slug;
        }

        [HttpGet()]
        public async Task<IActionResult> GetAll([FromQuery] int? guideId)
        {
            try
            {
                var items = guideId.HasValue
                    ? await _repository.FindAsync(x => x.GuideId == guideId.Value)
                    : await _repository.GetAsync();

                if (items == null)
                    return Ok(new { success = false, message = "Guide Details Get failed!" });

                return Ok(new { success = true, data = items });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPut()]
        public async Task<IActionResult> Add([FromBody] GuideDetailRequest request)
        {
            try
            {
                var entity = _mapper.Map<GuideDetail>(request);
                entity.Slug = await GenerateUniqueSlugAsync(entity.TitleEn);

                var createResult = await _repository.AddAsync(entity);

                if (createResult == null)
                    return Ok(new { success = false, message = "Guide Details Add failed!" });

                return Ok(new { success = true, data = createResult });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPatch()]
        public async Task<IActionResult> Update([FromBody] GuideDetailUpdateRequest request)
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
