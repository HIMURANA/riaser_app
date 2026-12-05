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
    public class AreaGuideListController : ControllerBase
    {
        private readonly IMapper _mapper;
        private readonly IRepository<AreaGuideList> _repository;

        public AreaGuideListController(IMapper mapper, IRepository<AreaGuideList> repository)
        {
            _mapper = mapper;
            _repository = repository;
        }

        private async Task<string> GenerateUniqueSlugAsync(string titleEn)
        {
            var baseSlug = Regex.Replace(titleEn.ToLowerInvariant().Trim(), @"[^a-z0-9]+", "-").Trim('-');
            if (string.IsNullOrEmpty(baseSlug))
                baseSlug = "area";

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
        public async Task<IActionResult> GetAll()
        {
            try
            {
                var items = await _repository.GetAsync();

                if (items == null)
                    return Ok(new { success = false, message = "Area List Get failed!" });

                return Ok(new { success = true, data = items });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPut()]
        public async Task<IActionResult> Add([FromBody] AreaGuideListRequest request)
        {
            try
            {
                var entity = _mapper.Map<AreaGuideList>(request);
                entity.Slug = await GenerateUniqueSlugAsync(entity.TitleEn);

                var createResult = await _repository.AddAsync(entity);

                if (createResult == null)
                    return Ok(new { success = false, message = "Area List Add failed!" });

                return Ok(new { success = true, data = createResult });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPatch()]
        public async Task<IActionResult> Update([FromBody] AreaGuideListUpdateRequest request)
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
