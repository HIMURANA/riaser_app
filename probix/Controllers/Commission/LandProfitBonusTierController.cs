using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Auth;
using ProBix.Entity.Commission;
using ProBix.Model.Commission;
using ProBix.Repository;
using System.Security.Claims;

namespace ProBix.Controllers.Commission
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class LandProfitBonusTierController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IRepository<User> _userRepository;
        private readonly IRepository<UserRole> _userRoleRepository;
        private readonly IRepository<Role> _roleRepository;

        public LandProfitBonusTierController(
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
        public async Task<IActionResult> GetTiers()
        {
            try
            {
                var tiers = await _db.LandProfitBonusTiers.OrderBy(t => t.MinProfit).ToListAsync();
                return Ok(new { success = true, data = tiers });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        [HttpPut]
        public async Task<IActionResult> Create([FromBody] LandProfitBonusTierRequest request)
        {
            try
            {
                if (!await IsCallerAuthorized())
                    return Unauthorized(new { success = false, message = "You do not have permission to manage land profit bonus tiers" });

                var validation = ValidateRequest(request);
                if (validation != null) return Ok(new { success = false, message = validation });

                var entity = new LandProfitBonusTier
                {
                    MinProfit = request.MinProfit,
                    MaxProfit = request.MaxProfit,
                    BonusAmount = request.BonusAmount,
                    Description = request.Description,
                    IsActive = true
                };

                _db.LandProfitBonusTiers.Add(entity);
                await _db.SaveChangesAsync();

                return Ok(new { success = true, data = entity });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        [HttpPatch]
        public async Task<IActionResult> Update([FromBody] LandProfitBonusTierRequest request)
        {
            try
            {
                if (!await IsCallerAuthorized())
                    return Unauthorized(new { success = false, message = "You do not have permission to manage land profit bonus tiers" });

                if (!request.Id.HasValue) return Ok(new { success = false, message = "Id is required." });

                var validation = ValidateRequest(request);
                if (validation != null) return Ok(new { success = false, message = validation });

                var existing = await _db.LandProfitBonusTiers.FirstOrDefaultAsync(t => t.Id == request.Id.Value);
                if (existing == null) return Ok(new { success = false, message = "Land profit bonus tier not found." });

                existing.MinProfit = request.MinProfit;
                existing.MaxProfit = request.MaxProfit;
                existing.BonusAmount = request.BonusAmount;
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
                    return Unauthorized(new { success = false, message = "You do not have permission to manage land profit bonus tiers" });

                var existing = await _db.LandProfitBonusTiers.FirstOrDefaultAsync(t => t.Id == id);
                if (existing == null) return Ok(new { success = false, message = "Land profit bonus tier not found." });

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
                    return Unauthorized(new { success = false, message = "You do not have permission to manage land profit bonus tiers" });

                var existing = await _db.LandProfitBonusTiers.FirstOrDefaultAsync(t => t.Id == id);
                if (existing == null) return Ok(new { success = false, message = "Land profit bonus tier not found." });

                _db.LandProfitBonusTiers.Remove(existing);
                await _db.SaveChangesAsync();
                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        private string? ValidateRequest(LandProfitBonusTierRequest request)
        {
            if (request.MinProfit < 0) return "Min profit cannot be negative.";
            if (request.MaxProfit.HasValue && request.MaxProfit.Value <= request.MinProfit) return "Max profit must be greater than min profit.";
            if (request.BonusAmount < 0) return "Bonus amount cannot be negative.";
            return null;
        }
    }
}
