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
    [RequirePermission("interior_management")] // website screen; flag from HTTP method
    public class InteriorGalleryController : ControllerBase
    {
        private readonly IMapper _mapper;
        private readonly IRepository<InteriorGallery> _repository;

        public InteriorGalleryController(IMapper mapper, IRepository<InteriorGallery> repository)
        {
            _mapper = mapper;
            _repository = repository;
        }

        [HttpGet()]
        public async Task<IActionResult> GetAll([FromQuery] int? interiorId)
        {
            try
            {
                var items = interiorId.HasValue
                    ? await _repository.FindAsync(x => x.InteriorId == interiorId.Value)
                    : await _repository.GetAsync();

                if (items == null)
                    return Ok(new { success = false, message = "Interior Gallery Get failed!" });

                return Ok(new { success = true, data = items.OrderBy(x => x.SerialNo) });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPut()]
        public async Task<IActionResult> Add([FromBody] InteriorGalleryRequest request)
        {
            try
            {
                var entity = _mapper.Map<InteriorGallery>(request);

                var createResult = await _repository.AddAsync(entity);

                if (createResult == null)
                    return Ok(new { success = false, message = "Interior Gallery Add failed!" });

                return Ok(new { success = true, data = createResult });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPatch()]
        public async Task<IActionResult> Update([FromBody] InteriorGalleryUpdateRequest request)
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
