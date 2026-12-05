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
    public class WhatWeProvideController : ControllerBase
    {
        private readonly IMapper _mapper;
        private readonly IRepository<WhatWeProvide> _repository;

        public WhatWeProvideController(IMapper mapper, IRepository<WhatWeProvide> repository)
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
                    return Ok(new { success = false, message = "What We Provide Get failed!" });

                return Ok(new { success = true, data = items.OrderBy(x => x.SerialNo) });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPut()]
        public async Task<IActionResult> Add([FromBody] WhatWeProvideRequest request)
        {
            try
            {
                var entity = _mapper.Map<WhatWeProvide>(request);

                var createResult = await _repository.AddAsync(entity);

                if (createResult == null)
                    return Ok(new { success = false, message = "What We Provide Add failed!" });

                return Ok(new { success = true, data = createResult });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPatch()]
        public async Task<IActionResult> Update([FromBody] WhatWeProvideUpdateRequest request)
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
