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
    [RequirePermission("area_guides")] // website screen; flag from HTTP method
    public class AreaGuideOptionController : ControllerBase
    {
        private readonly IMapper _mapper;
        private readonly IRepository<AreaGuideOption> _repository;

        public AreaGuideOptionController(IMapper mapper, IRepository<AreaGuideOption> repository)
        {
            _mapper = mapper;
            _repository = repository;
        }

        private async Task<string> GenerateUniqueSlugAsync(string titleEn)
        {
            var baseSlug = Regex.Replace(titleEn.ToLowerInvariant().Trim(), @"[^a-z0-9]+", "-").Trim('-');
            if (string.IsNullOrEmpty(baseSlug))
                baseSlug = "option";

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
        public async Task<IActionResult> GetAll([FromQuery] int? areaListId)
        {
            try
            {
                var items = areaListId.HasValue
                    ? await _repository.FindAsync(x => x.AreaListId == areaListId.Value)
                    : await _repository.GetAsync();

                if (items == null)
                    return Ok(new { success = false, message = "Area Option Get failed!" });

                return Ok(new { success = true, data = items });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPut()]
        public async Task<IActionResult> Add([FromBody] AreaGuideOptionRequest request)
        {
            try
            {
                var entity = _mapper.Map<AreaGuideOption>(request);
                entity.Slug = await GenerateUniqueSlugAsync(entity.TitleEn);

                var createResult = await _repository.AddAsync(entity);

                if (createResult == null)
                    return Ok(new { success = false, message = "Area Option Add failed!" });

                return Ok(new { success = true, data = createResult });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPatch()]
        public async Task<IActionResult> Update([FromBody] AreaGuideOptionUpdateRequest request)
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
