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
    public class EmployeeSalaryController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IRepository<User> _userRepository;
        private readonly IRepository<UserRole> _userRoleRepository;
        private readonly IRepository<Role> _roleRepository;

        public EmployeeSalaryController(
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

        [HttpGet("{userId}")]
        public async Task<IActionResult> GetForUser(int userId)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!int.TryParse(userIdClaim, out int callerId))
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                if (userId != callerId && !await IsCallerHrOrAdmin())
                    return Unauthorized(new { success = false, message = "You do not have permission to view this employee's salary" });

                var history = await _db.EmployeeSalaries
                    .Where(s => s.UserId == userId)
                    .OrderByDescending(s => s.EffectiveFrom)
                    .ToListAsync();

                return Ok(new { success = true, data = history });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        [HttpPut]
        public async Task<IActionResult> Assign([FromBody] EmployeeSalaryRequest request)
        {
            try
            {
                if (!await IsCallerHrOrAdmin())
                    return Unauthorized(new { success = false, message = "You do not have permission to assign salaries" });

                if (request.GrossSalary <= 0)
                    return Ok(new { success = false, message = "Gross salary must be greater than zero." });

                var targetUser = await _userRepository.FindOneAsync(u => u.Id == request.UserId);
                if (targetUser == null) return Ok(new { success = false, message = "Employee not found." });

                var previousActive = await _db.EmployeeSalaries.Where(s => s.UserId == request.UserId && s.IsActive).ToListAsync();
                foreach (var prev in previousActive) prev.IsActive = false;

                var entity = new EmployeeSalary
                {
                    UserId = request.UserId,
                    GrossSalary = request.GrossSalary,
                    SalaryStructureId = request.SalaryStructureId,
                    EffectiveFrom = request.EffectiveFrom ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    Note = request.Note,
                    IsActive = true
                };

                _db.EmployeeSalaries.Add(entity);
                await _db.SaveChangesAsync();

                return Ok(new { success = true, data = entity });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }
    }
}
