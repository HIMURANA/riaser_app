using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ProBix.Entity.Leave;
using ProBix.Model.Leave;
using ProBix.Repository;

using ProBix.Service;
using ProBix.Service.Access;

namespace ProBix.Controllers.Master
{
    [Route("api/[controller]")]
    [ApiController]
    [SelfService("lookup list for pickers; add / edit / delete need the master data permission on each action")]
    public class LeaveTypeController : ControllerBase
    {
        private readonly IMapper _mapper;
        private readonly IRepository<LeaveType> _leaveTypeRepository;

        public LeaveTypeController(IMapper mapper, IRepository<LeaveType> leaveTypeRepository)
        {
            _mapper = mapper;
            _leaveTypeRepository = leaveTypeRepository;
        }

        [HttpGet()]
        //[Authorize]
        public async Task<IActionResult> GetLeaveTypes()
        {
            try
            {
                //var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                //if (userId == null)
                //{
                //    return Unauthorized(new { success = false, message = "Unauthorized User" });
                //}

                var leaveTypes = await _leaveTypeRepository.GetAsync();

                if (leaveTypes == null)
                return Ok(new
                {
                        success = false,
                        message = "Leave Type Get failed!"
                    });

                return Ok(new
                {
                    success = true,
                    data = leaveTypes
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        [HttpPut()]

        [RequirePermission("leave_type", EPermissionType.Write)]
        //[Authorize]
        public async Task<IActionResult> AddLeaveType([FromBody] LeaveTypeRequest leaveTypeRequest)
        {
            try
            {
                //var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                //if (userId == null)
                //{
                //    return Unauthorized(new { success = false, message = "Unauthorized User" });
                //}

                if (!ModelState.IsValid)
                    return BadRequest(new { success = false, message = "Invalid request data.", errors = ModelState });

                var leaveEntity = _mapper.Map<LeaveType>(leaveTypeRequest);

                // Set audit fields
                leaveEntity.CreatedBy = 1; // TODO: replace with authenticated user id
                leaveEntity.CreatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

                var created = await _leaveTypeRepository.AddAsync(leaveEntity);

                return Ok(new
                {
                    success = true,
                    data = created
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        [HttpPatch()]

        [RequirePermission("leave_type", EPermissionType.Write)]
        //[Authorize]
        public async Task<IActionResult> UpdateLeaveType([FromBody] LeaveTypeUpdateRequest leaveTypeUpdateRequest)
        {
            try
            {

                //var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                //if (userId == null)
                //{
                //    return Unauthorized(new { success = false, message = "Unauthorized User" });
                //}

                if (!ModelState.IsValid)
                    return BadRequest(new { success = false, message = "Invalid request data.", errors = ModelState });

                var existingEntity = await _leaveTypeRepository.FindOneAsync(p => p.Id.Equals(leaveTypeUpdateRequest.Id));

                if (existingEntity == null)
                    return Ok(new { success = false, message = "Leave type not found." });

                await _leaveTypeRepository.UpdatePartialAsync(existingEntity, leaveTypeUpdateRequest);

                // Re-fetch to return the updated state
                var updated = await _leaveTypeRepository.FindOneAsync(p => p.Id.Equals(leaveTypeUpdateRequest.Id));

                return Ok(new
                {
                    success = true,
                    data = updated
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        [HttpDelete("{id}")]

        [RequirePermission("leave_type", EPermissionType.Delete)]
        //[Authorize]
        public async Task<IActionResult> DeleteLeaveType(int id)
        {
            try
            {
                //var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                //if (userId == null)
                //{
                //    return Unauthorized(new { success = false, message = "Unauthorized User" });
                //}

                var entity = await _leaveTypeRepository.FindOneAsync(p => p.Id.Equals(id));

                if (entity == null)
                    return Ok(new { success = false, message = "Leave type not found." });

                await _leaveTypeRepository.DeleteAsync(entity);

                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }
    }
}
