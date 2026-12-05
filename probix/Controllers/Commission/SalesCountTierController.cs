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
    public class SalesCountTierController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IRepository<User> _userRepository;
        private readonly IRepository<UserRole> _userRoleRepository;
        private readonly IRepository<Role> _roleRepository;

        public SalesCountTierController(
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

        /// Same rationale as CommissionRuleController.IsCallerAuthorized — this is part of the same
        /// "commission configuration" admin area.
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
        public async Task<IActionResult> GetTiers([FromQuery] ECommissionParticipantType? participantType, [FromQuery] PurposeType? purpose)
        {
            try
            {
                var query = _db.SalesCountTiers.AsQueryable();
                if (participantType.HasValue) query = query.Where(t => t.ParticipantType == participantType.Value);
                if (purpose.HasValue) query = query.Where(t => t.Purpose == purpose.Value);

                var tiers = await query.OrderBy(t => t.ParticipantType).ThenBy(t => t.MinOrdinal).ToListAsync();
                return Ok(new { success = true, data = tiers });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        [HttpPut]
        public async Task<IActionResult> Create([FromBody] SalesCountTierRequest request)
        {
            try
            {
                if (!await IsCallerAuthorized())
                    return Unauthorized(new { success = false, message = "You do not have permission to manage sales-count tiers" });

                var validation = ValidateRequest(request);
                if (validation != null) return Ok(new { success = false, message = validation });

                var entity = new SalesCountTier
                {
                    ParticipantType = request.ParticipantType,
                    Purpose = request.Purpose,
                    MinOrdinal = request.MinOrdinal,
                    MaxOrdinal = request.MaxOrdinal,
                    Percentage = request.Percentage,
                    FlatBonusAmount = request.FlatBonusAmount,
                    Description = request.Description,
                    IsActive = true
                };

                _db.SalesCountTiers.Add(entity);
                await _db.SaveChangesAsync();

                return Ok(new { success = true, data = entity });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        [HttpPatch]
        public async Task<IActionResult> Update([FromBody] SalesCountTierRequest request)
        {
            try
            {
                if (!await IsCallerAuthorized())
                    return Unauthorized(new { success = false, message = "You do not have permission to manage sales-count tiers" });

                if (!request.Id.HasValue) return Ok(new { success = false, message = "Id is required." });

                var validation = ValidateRequest(request);
                if (validation != null) return Ok(new { success = false, message = validation });

                var existing = await _db.SalesCountTiers.FirstOrDefaultAsync(t => t.Id == request.Id.Value);
                if (existing == null) return Ok(new { success = false, message = "Sales count tier not found." });

                existing.ParticipantType = request.ParticipantType;
                existing.Purpose = request.Purpose;
                existing.MinOrdinal = request.MinOrdinal;
                existing.MaxOrdinal = request.MaxOrdinal;
                existing.Percentage = request.Percentage;
                existing.FlatBonusAmount = request.FlatBonusAmount;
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
                    return Unauthorized(new { success = false, message = "You do not have permission to manage sales-count tiers" });

                var existing = await _db.SalesCountTiers.FirstOrDefaultAsync(t => t.Id == id);
                if (existing == null) return Ok(new { success = false, message = "Sales count tier not found." });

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
                    return Unauthorized(new { success = false, message = "You do not have permission to manage sales-count tiers" });

                var existing = await _db.SalesCountTiers.FirstOrDefaultAsync(t => t.Id == id);
                if (existing == null) return Ok(new { success = false, message = "Sales count tier not found." });

                _db.SalesCountTiers.Remove(existing);
                await _db.SaveChangesAsync();
                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        private string? ValidateRequest(SalesCountTierRequest request)
        {
            if (request.MinOrdinal < 1) return "Min ordinal must be at least 1.";
            if (request.MaxOrdinal.HasValue && request.MaxOrdinal.Value < request.MinOrdinal) return "Max ordinal cannot be less than min ordinal.";
            if (request.Percentage < 0 || request.Percentage > 100) return "Percentage must be between 0 and 100.";
            if (request.FlatBonusAmount.HasValue && request.FlatBonusAmount.Value < 0) return "Flat bonus amount cannot be negative.";
            return null;
        }
    }
}
