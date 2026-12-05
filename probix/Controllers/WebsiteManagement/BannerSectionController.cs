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
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    [RequirePermission("home_hero")] // website screen; flag from HTTP method
    public class BannerSectionController : ControllerBase
    {
        private readonly IMapper _mapper;
        private readonly IRepository<BannerSection> _repository;

        public BannerSectionController(IMapper mapper, IRepository<BannerSection> repository)
        {
            _mapper = mapper;
            _repository = repository;
        }

        // Legacy business rule: only one "home" banner may be active at a time.
        private async Task DeactivateOtherHomeBannersAsync(int? excludeId)
        {
            var activeHomeBanners = await _repository.FindAsync(x => x.BannerType == "home" && x.Status && x.Id != (excludeId ?? 0));
            foreach (var banner in activeHomeBanners)
            {
                banner.Status = false;
                await _repository.UpdateAsync(banner);
            }
        }

        [HttpGet()]
        public async Task<IActionResult> GetAll()
        {
            try
            {
                var items = await _repository.GetAsync();

                if (items == null)
                    return Ok(new { success = false, message = "Banner Get failed!" });

                return Ok(new { success = true, data = items.OrderBy(x => x.SerialNo) });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPut()]
        public async Task<IActionResult> Add([FromBody] BannerSectionRequest request)
        {
            try
            {
                var entity = _mapper.Map<BannerSection>(request);

                var createResult = await _repository.AddAsync(entity);

                if (createResult == null)
                    return Ok(new { success = false, message = "Banner Add failed!" });

                if (entity.BannerType == "home" && entity.Status)
                    await DeactivateOtherHomeBannersAsync(createResult.Id);

                return Ok(new { success = true, data = createResult });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPatch()]
        public async Task<IActionResult> Update([FromBody] BannerSectionUpdateRequest request)
        {
            try
            {
                var existingEntity = await _repository.FindOneAsync(p => p.Id.Equals(request.Id));

                if (existingEntity == null)
                    return Ok(new { success = false, message = "Not Exist!" });

                await _repository.UpdatePartialAsync(existingEntity, request);

                if (existingEntity.BannerType == "home" && existingEntity.Status)
                    await DeactivateOtherHomeBannersAsync(existingEntity.Id);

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
