using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Auth;
using ProBix.Entity.Commission;
using ProBix.Entity.Product;
using ProBix.Model.Commission;
using ProBix.Repository;
using System.Security.Claims;

namespace ProBix.Controllers.Commission
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class CommissionRuleController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IRepository<User> _userRepository;
        private readonly IRepository<UserRole> _userRoleRepository;
        private readonly IRepository<Role> _roleRepository;

        public CommissionRuleController(
            AppDbContext db,
            IRepository<User> userRepository,
            IRepository<UserRole> userRoleRepository,
            IRepository<Role> roleRepository)
        {
            _db = db;
            _userRepository = userRepository;
            _userRoleRepository = userRoleRepository;
            _roleRepository = roleRepository;
        }

        /// Any authenticated user with an elevated role (Super or AccessLevel > 0) can manage commission
        /// rules — unlike Payroll's HR-only gate, commission structure is typically owned by accounts/finance,
        /// not a single fixed department, so this isn't pinned to one DepartmentId.
        private async Task<bool> IsCallerAuthorized()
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
            return role != null && role.AccessLevel > 0;
        }

        [HttpGet]
        public async Task<IActionResult> GetRules([FromQuery] ECommissionParticipantType? participantType, [FromQuery] int? roleId, [FromQuery] int? departmentId, [FromQuery] int? userId, [FromQuery] PurposeType? purpose)
        {
            try
            {
                var query = _db.CommissionRules.Include(r => r.Role).Include(r => r.Department).Include(r => r.User).AsQueryable();
                if (participantType.HasValue) query = query.Where(r => r.ParticipantType == participantType.Value);
                if (roleId.HasValue) query = query.Where(r => r.RoleId == roleId.Value);
                if (departmentId.HasValue) query = query.Where(r => r.DepartmentId == departmentId.Value);
                if (userId.HasValue) query = query.Where(r => r.UserId == userId.Value);
                if (purpose.HasValue) query = query.Where(r => r.Purpose == purpose.Value);

                var rules = await query.OrderByDescending(r => r.CreatedAt).ToListAsync();
                return Ok(new { success = true, data = rules });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        [HttpPut]
        public async Task<IActionResult> Create([FromBody] CommissionRuleRequest request)
        {
            try
            {
                if (!await IsCallerAuthorized())
                    return Unauthorized(new { success = false, message = "You do not have permission to manage commission rules" });

                var validation = ValidateScope(request);
                if (validation != null) return Ok(new { success = false, message = validation });

                var entity = new CommissionRule
                {
                    ParticipantType = request.ParticipantType,
                    Purpose = request.Purpose,
                    RoleId = request.RoleId,
                    DepartmentId = request.DepartmentId,
                    UserId = request.UserId,
                    Mode = request.Mode,
                    Percentage = request.Percentage,
                    FixedAmount = request.FixedAmount,
                    SelfGeneratedBonusPercentage = request.SelfGeneratedBonusPercentage,
                    Description = request.Description,
                    IsActive = true
                };

                _db.CommissionRules.Add(entity);
                await _db.SaveChangesAsync();

                return Ok(new { success = true, data = entity });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        [HttpPatch]
        public async Task<IActionResult> Update([FromBody] CommissionRuleRequest request)
        {
            try
            {
                if (!await IsCallerAuthorized())
                    return Unauthorized(new { success = false, message = "You do not have permission to manage commission rules" });

                if (!request.Id.HasValue) return Ok(new { success = false, message = "Id is required." });

                var validation = ValidateScope(request);
                if (validation != null) return Ok(new { success = false, message = validation });

                var existing = await _db.CommissionRules.FirstOrDefaultAsync(r => r.Id == request.Id.Value);
                if (existing == null) return Ok(new { success = false, message = "Commission rule not found." });

                existing.ParticipantType = request.ParticipantType;
                existing.Purpose = request.Purpose;
                existing.RoleId = request.RoleId;
                existing.DepartmentId = request.DepartmentId;
                existing.UserId = request.UserId;
                existing.Mode = request.Mode;
                existing.Percentage = request.Percentage;
                existing.FixedAmount = request.FixedAmount;
                existing.SelfGeneratedBonusPercentage = request.SelfGeneratedBonusPercentage;
                existing.Description = request.Description;

                await _db.SaveChangesAsync();
                return Ok(new { success = true, data = existing });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        [HttpPatch("{id}/toggle-active")]
        public async Task<IActionResult> ToggleActive(int id)
        {
            try
            {
                if (!await IsCallerAuthorized())
                    return Unauthorized(new { success = false, message = "You do not have permission to manage commission rules" });

                var existing = await _db.CommissionRules.FirstOrDefaultAsync(r => r.Id == id);
                if (existing == null) return Ok(new { success = false, message = "Commission rule not found." });

                existing.IsActive = !existing.IsActive;
                await _db.SaveChangesAsync();
                return Ok(new { success = true, data = existing });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                if (!await IsCallerAuthorized())
                    return Unauthorized(new { success = false, message = "You do not have permission to manage commission rules" });

                var existing = await _db.CommissionRules.FirstOrDefaultAsync(r => r.Id == id);
                if (existing == null) return Ok(new { success = false, message = "Commission rule not found." });

                _db.CommissionRules.Remove(existing);
                await _db.SaveChangesAsync();
                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        /// Exactly one scope may be set per rule: Individual (UserId only), Role+Department (both, no UserId),
        /// Role-only, or Department-only.
        private string? ValidateScope(CommissionRuleRequest request)
        {
            if (request.Mode == ECommissionRuleMode.Percentage)
            {
                if (!request.Percentage.HasValue || request.Percentage < 0 || request.Percentage > 100)
                    return "Percentage must be between 0 and 100.";
                if (request.FixedAmount.HasValue) return "A percentage-mode rule cannot also specify a fixed amount.";
            }
            else
            {
                if (!request.FixedAmount.HasValue || request.FixedAmount < 0) return "Fixed amount must be zero or greater.";
                if (request.Percentage.HasValue) return "A fixed-amount-mode rule cannot also specify a percentage.";
            }

            if (request.SelfGeneratedBonusPercentage.HasValue &&
                (request.SelfGeneratedBonusPercentage < 0 || request.SelfGeneratedBonusPercentage > 100))
                return "Self-generated bonus percentage must be between 0 and 100.";

            var hasUser = request.UserId.HasValue;
            var hasRole = request.RoleId.HasValue;
            var hasDept = request.DepartmentId.HasValue;

            if (hasUser && (hasRole || hasDept)) return "An individual override rule cannot also specify a Role or Department.";
            if (!hasUser && !hasRole && !hasDept) return "Select an individual, a Role, a Department, or both Role and Department.";

            return null;
        }
    }
}
