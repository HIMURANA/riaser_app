using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ProBix.Entity.Master;
using ProBix.Model.Master;
using ProBix.Repository;

using ProBix.Service;
using ProBix.Service.Access;

namespace ProBix.Controllers.Master
{
    [Route("api/[controller]")]
    [ApiController]
    [SelfService("lookup list for pickers; add / edit / delete need the master data permission on each action")]
    public class MeasurementUnitController : ControllerBase
    {

        private readonly IMapper _mapper;
        private readonly IRepository<MeasurementUnit> _measurementUnitRepository;

        public MeasurementUnitController(IMapper mapper, IRepository<MeasurementUnit> measurementUnitRepository)
        {
            _mapper = mapper;
            _measurementUnitRepository = measurementUnitRepository;
        }

        [HttpGet()]
        //[Authorize]
        public async Task<IActionResult> GetMeasurementUnits()
        {
            try
            {
                //var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                //if (userId == null)
                //{
                //    return Unauthorized(new { success = false, message = "Unauthorized User" });
                //}

                var measurementUnit = await _measurementUnitRepository.GetAsync();

                if (measurementUnit == null)
                    return Ok(new
                    {
                        success = false,
                        message = "MeasurementUnits Get failed!"
                    });

                return Ok(new
                {
                    success = true,
                    data = measurementUnit
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPut()]

        [RequirePermission(AccessKeys.MasterData, EPermissionType.Write)]
        //[Authorize]
        public async Task<IActionResult> AddMeasurementUnit([FromBody] MeasurementUnitRequest measurementUnitRequest)
        {
            try
            {
                //var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                //if (userId == null)
                //{
                //    return Unauthorized(new { success = false, message = "Unauthorized User" });
                //}

                var measurementUnit = _mapper.Map<MeasurementUnit>(measurementUnitRequest);

                var createResult = await _measurementUnitRepository.AddAsync(measurementUnit);

                if (createResult == null)
                    return Ok(new
                    {
                        success = false,
                        message = "MeasurementUnit Add failed!"
                    });

                return Ok(new
                {
                    success = true,
                    data = createResult
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPatch()]

        [RequirePermission(AccessKeys.MasterData, EPermissionType.Write)]
        //[Authorize]
        public async Task<IActionResult> UpdateMeasurementUnit([FromBody] MeasurementUnitUpdateRequest measurementUnitUpdateRequest)
        {
            try
            {

                //var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                //if (userId == null)
                //{
                //    return Unauthorized(new { success = false, message = "Unauthorized User" });
                //}

                var existingEntity = await _measurementUnitRepository.FindOneAsync(b => b.Id.Equals(measurementUnitUpdateRequest.Id));

                if (existingEntity == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Not Exist!"
                    });

                await _measurementUnitRepository.UpdatePartialAsync(existingEntity, measurementUnitUpdateRequest);

                return Ok(new
                {
                    success = true,
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpDelete("{id}")]

        [RequirePermission(AccessKeys.MasterData, EPermissionType.Delete)]
        //[Authorize]
        public async Task<IActionResult> DeleteBranch(int id)
        {
            try
            {
                //var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                //if (userId == null)
                //{
                //    return Unauthorized(new { success = false, message = "Unauthorized User" });
                //}

                var branch = await _measurementUnitRepository.FindOneAsync(p => p.Id.Equals(id));

                if (branch == null)
                    return Ok(new
                    {
                        success = false,
                        message = "Not Exist!"
                    });

                await _measurementUnitRepository.DeleteAsync(branch);

                return Ok(new
                {
                    success = true,
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }
    }
}
