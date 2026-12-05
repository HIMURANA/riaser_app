using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProBix.Entity.Auth;
using ProBix.Entity.Payroll;
using ProBix.Model.Payroll;
using ProBix.Repository;
using System.Security.Claims;

namespace ProBix.Controllers.Payroll
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class PayHeadTypeController : ControllerBase
    {
        private readonly IRepository<PayHeadType> _payHeadTypeRepository;
        private readonly IRepository<User> _userRepository;
        private readonly IRepository<UserRole> _userRoleRepository;
        private readonly IRepository<Role> _roleRepository;

        public PayHeadTypeController(
            IRepository<PayHeadType> payHeadTypeRepository,
            IRepository<User> userRepository,
            IRepository<UserRole> userRoleRepository,
            IRepository<Role> roleRepository)
        {
            _payHeadTypeRepository = payHeadTypeRepository;
            _userRepository = userRepository;
            _userRoleRepository = userRoleRepository;
            _roleRepository = roleRepository;
        }

        private async Task<bool> IsCallerHrOrAdmin()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var userRoleIdClaim = User.Claims.FirstOrDefault(c => c.Type == "user_role_id")?.Value;

            if (userIdClaim == null) return false;

            var user = await _userRepository.FindOneAsync(u => u.Id.ToString() == userIdClaim);
            if (user?.IsSuper == true) return true;

            if (userRoleIdClaim == null) return false;
            var userRole = await _userRoleRepository.FindOneAsync(ur => ur.Id.ToString() == userRoleIdClaim);
            if (userRole == null) return false;

            var role = await _roleRepository.FindOneAsync(r => r.Id == userRole.RoleId);
            return role != null && role.DepartmentId == 6 && role.AccessLevel > 0;
        }

        [HttpGet]
        public async Task<IActionResult> GetPayHeadTypes([FromQuery] EPayHeadCategory? category)
        {
            try
            {
                if (!await IsCallerHrOrAdmin())
                    return Unauthorized(new { success = false, message = "You do not have permission to view pay head types" });

                var items = category.HasValue
                    ? await _payHeadTypeRepository.FindAsync(p => p.Category == category.Value)
                    : await _payHeadTypeRepository.GetAsync();

                return Ok(new { success = true, data = items.OrderBy(p => p.SortOrder).ThenBy(p => p.Name) });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        [HttpPut]
        public async Task<IActionResult> CreatePayHeadType([FromBody] PayHeadTypeRequest request)
        {
            try
            {
                if (!await IsCallerHrOrAdmin())
                    return Unauthorized(new { success = false, message = "You do not have permission to manage pay head types" });

                var entity = new PayHeadType
                {
                    Name = request.Name,
                    Category = request.Category,
                    CalculationType = request.CalculationType,
                    DefaultPercentage = request.DefaultPercentage,
                    IsActive = request.IsActive ?? true,
                    SortOrder = request.SortOrder ?? 0,
                    Description = request.Description,
                    IsSystemReserved = false
                };

                var created = await _payHeadTypeRepository.AddAsync(entity);
                return Ok(new { success = true, data = created });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        [HttpPatch]
        public async Task<IActionResult> UpdatePayHeadType([FromBody] PayHeadTypeRequest request)
        {
            try
            {
                if (!await IsCallerHrOrAdmin())
                    return Unauthorized(new { success = false, message = "You do not have permission to manage pay head types" });

                if (!request.Id.HasValue)
                    return Ok(new { success = false, message = "Id is required." });

                var existing = await _payHeadTypeRepository.FindOneAsync(p => p.Id == request.Id.Value);
                if (existing == null) return Ok(new { success = false, message = "Pay head type not found." });

                existing.Name = request.Name;
                existing.CalculationType = request.CalculationType;
                existing.DefaultPercentage = request.DefaultPercentage;
                if (request.IsActive.HasValue) existing.IsActive = request.IsActive.Value;
                if (request.SortOrder.HasValue) existing.SortOrder = request.SortOrder.Value;
                existing.Description = request.Description;
                // Category is intentionally not editable after creation — changing it would orphan
                // any structure items / adjustments already pointing at this head type.

                var updated = await _payHeadTypeRepository.UpdateAsync(existing);
                return Ok(new { success = true, data = updated });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeletePayHeadType(int id)
        {
            try
            {
                if (!await IsCallerHrOrAdmin())
                    return Unauthorized(new { success = false, message = "You do not have permission to manage pay head types" });

                var existing = await _payHeadTypeRepository.FindOneAsync(p => p.Id == id);
                if (existing == null) return Ok(new { success = false, message = "Pay head type not found." });

                if (existing.IsSystemReserved)
                    return Ok(new { success = false, message = "This pay head type is system-reserved and cannot be deleted." });

                await _payHeadTypeRepository.DeleteAsync(existing);
                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }
    }
}
