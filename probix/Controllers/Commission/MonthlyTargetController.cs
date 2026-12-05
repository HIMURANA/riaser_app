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
    public class MonthlyTargetController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IRepository<User> _userRepository;
        private readonly IRepository<UserRole> _userRoleRepository;
        private readonly IRepository<Role> _roleRepository;

        public MonthlyTargetController(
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
        public async Task<IActionResult> GetTargets([FromQuery] PurposeType? purpose, [FromQuery] int? branchId)
        {
            try
            {
                var query = _db.MonthlyTargets.Include(t => t.Branch).AsQueryable();
                if (purpose.HasValue) query = query.Where(t => t.Purpose == purpose.Value);
                if (branchId.HasValue) query = query.Where(t => t.BranchId == branchId.Value);

                var targets = await query.OrderByDescending(t => t.EffectiveFrom).ToListAsync();
                return Ok(new { success = true, data = targets });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        [HttpPut]
        public async Task<IActionResult> Create([FromBody] MonthlyTargetRequest request)
        {
            try
            {
                if (!await IsCallerAuthorized())
                    return Unauthorized(new { success = false, message = "You do not have permission to manage monthly targets" });

                if (request.TargetAmount < 0) return Ok(new { success = false, message = "Target amount cannot be negative." });

                var entity = new MonthlyTarget
                {
                    Purpose = request.Purpose,
                    BranchId = request.BranchId,
                    TargetAmount = request.TargetAmount,
                    EffectiveFrom = request.EffectiveFrom,
                    IsActive = true
                };

                _db.MonthlyTargets.Add(entity);
                await _db.SaveChangesAsync();

                return Ok(new { success = true, data = entity });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        [HttpPatch]
        public async Task<IActionResult> Update([FromBody] MonthlyTargetRequest request)
        {
            try
            {
                if (!await IsCallerAuthorized())
                    return Unauthorized(new { success = false, message = "You do not have permission to manage monthly targets" });

                if (!request.Id.HasValue) return Ok(new { success = false, message = "Id is required." });
                if (request.TargetAmount < 0) return Ok(new { success = false, message = "Target amount cannot be negative." });

                var existing = await _db.MonthlyTargets.FirstOrDefaultAsync(t => t.Id == request.Id.Value);
                if (existing == null) return Ok(new { success = false, message = "Monthly target not found." });

                existing.Purpose = request.Purpose;
                existing.BranchId = request.BranchId;
                existing.TargetAmount = request.TargetAmount;
                existing.EffectiveFrom = request.EffectiveFrom;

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
                    return Unauthorized(new { success = false, message = "You do not have permission to manage monthly targets" });

                var existing = await _db.MonthlyTargets.FirstOrDefaultAsync(t => t.Id == id);
                if (existing == null) return Ok(new { success = false, message = "Monthly target not found." });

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
                    return Unauthorized(new { success = false, message = "You do not have permission to manage monthly targets" });

                var existing = await _db.MonthlyTargets.FirstOrDefaultAsync(t => t.Id == id);
                if (existing == null) return Ok(new { success = false, message = "Monthly target not found." });

                _db.MonthlyTargets.Remove(existing);
                await _db.SaveChangesAsync();
                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }
    }
}
