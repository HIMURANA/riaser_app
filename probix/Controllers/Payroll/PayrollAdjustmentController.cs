using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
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
    public class PayrollAdjustmentController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IRepository<User> _userRepository;
        private readonly IRepository<UserRole> _userRoleRepository;
        private readonly IRepository<Role> _roleRepository;

        public PayrollAdjustmentController(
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
        public async Task<IActionResult> GetAdjustments([FromQuery] int? userId, [FromQuery] int? month, [FromQuery] int? year, [FromQuery] EAdjustmentStatus? status)
        {
            try
            {
                if (!await IsCallerHrOrAdmin())
                    return Unauthorized(new { success = false, message = "You do not have permission to view payroll adjustments" });

                var query = _db.PayrollAdjustments.Include(a => a.User).Include(a => a.PayHeadType).AsQueryable();
                if (userId.HasValue) query = query.Where(a => a.UserId == userId.Value);
                if (month.HasValue) query = query.Where(a => a.Month == month.Value);
                if (year.HasValue) query = query.Where(a => a.Year == year.Value);
                if (status.HasValue) query = query.Where(a => a.Status == status.Value);

                var items = await query.OrderByDescending(a => a.CreatedAt).ToListAsync();
                return Ok(new { success = true, data = items });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        [HttpPut]
        public async Task<IActionResult> Create([FromBody] PayrollAdjustmentRequest request)
        {
            try
            {
                if (!await IsCallerHrOrAdmin())
                    return Unauthorized(new { success = false, message = "You do not have permission to manage payroll adjustments" });

                var headType = await _db.PayHeadTypes.FirstOrDefaultAsync(t => t.Id == request.PayHeadTypeId);
                if (headType == null) return Ok(new { success = false, message = "Pay head type not found." });
                if (headType.Category != EPayHeadCategory.Deduction || headType.CalculationType != EPayHeadCalculationType.Manual)
                    return Ok(new { success = false, message = "Adjustments can only use a manual deduction pay head type." });

                var entity = new PayrollAdjustment
                {
                    UserId = request.UserId,
                    PayHeadTypeId = request.PayHeadTypeId,
                    Month = request.Month,
                    Year = request.Year,
                    Amount = request.Amount,
                    Reason = request.Reason,
                    Status = EAdjustmentStatus.Pending
                };

                _db.PayrollAdjustments.Add(entity);
                await _db.SaveChangesAsync();

                return Ok(new { success = true, data = entity });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        [HttpPatch]
        public async Task<IActionResult> Update([FromBody] PayrollAdjustmentRequest request)
        {
            try
            {
                if (!await IsCallerHrOrAdmin())
                    return Unauthorized(new { success = false, message = "You do not have permission to manage payroll adjustments" });

                if (!request.Id.HasValue) return Ok(new { success = false, message = "Id is required." });

                var existing = await _db.PayrollAdjustments.FirstOrDefaultAsync(a => a.Id == request.Id.Value);
                if (existing == null) return Ok(new { success = false, message = "Adjustment not found." });
                if (existing.Status != EAdjustmentStatus.Pending)
                    return Ok(new { success = false, message = "Only pending adjustments can be edited." });

                existing.Amount = request.Amount;
                existing.Reason = request.Reason;
                existing.Month = request.Month;
                existing.Year = request.Year;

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
                if (!await IsCallerHrOrAdmin())
                    return Unauthorized(new { success = false, message = "You do not have permission to manage payroll adjustments" });

                var existing = await _db.PayrollAdjustments.FirstOrDefaultAsync(a => a.Id == id);
                if (existing == null) return Ok(new { success = false, message = "Adjustment not found." });
                if (existing.Status != EAdjustmentStatus.Pending)
                    return Ok(new { success = false, message = "Only pending adjustments can be deleted." });

                _db.PayrollAdjustments.Remove(existing);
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
