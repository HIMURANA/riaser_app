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
    public class SalaryStructureController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IRepository<User> _userRepository;
        private readonly IRepository<UserRole> _userRoleRepository;
        private readonly IRepository<Role> _roleRepository;

        public SalaryStructureController(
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

        [HttpGet("default")]
        public async Task<IActionResult> GetDefault()
        {
            try
            {
                if (!await IsCallerHrOrAdmin())
                    return Unauthorized(new { success = false, message = "You do not have permission to view the salary structure" });

                var structure = await _db.SalaryStructures
                    .Include(s => s.Items!).ThenInclude(i => i.PayHeadType)
                    .FirstOrDefaultAsync(s => s.IsDefault && s.UserId == null && s.IsActive);

                return Ok(new { success = true, data = structure });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetForUser(int userId)
        {
            try
            {
                if (!await IsCallerHrOrAdmin())
                    return Unauthorized(new { success = false, message = "You do not have permission to view this employee's salary structure" });

                var structure = await _db.SalaryStructures
                    .Include(s => s.Items!).ThenInclude(i => i.PayHeadType)
                    .FirstOrDefaultAsync(s => s.UserId == userId && s.IsActive);

                return Ok(new { success = true, data = structure });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        [HttpPut]
        public async Task<IActionResult> Create([FromBody] SalaryStructureRequest request)
        {
            try
            {
                if (!await IsCallerHrOrAdmin())
                    return Unauthorized(new { success = false, message = "You do not have permission to manage salary structures" });

                var validation = ValidateItems(request.Items);
                if (validation != null) return Ok(new { success = false, message = validation });

                var isCompanyDefault = !request.UserId.HasValue;

                if (isCompanyDefault)
                {
                    // Only one active company-default structure at a time.
                    var existingDefault = await _db.SalaryStructures.Where(s => s.IsDefault && s.UserId == null && s.IsActive).ToListAsync();
                    foreach (var d in existingDefault) d.IsActive = false;
                }
                else
                {
                    // Only one active override per employee at a time.
                    var existingForUser = await _db.SalaryStructures.Where(s => s.UserId == request.UserId && s.IsActive).ToListAsync();
                    foreach (var e in existingForUser) e.IsActive = false;
                }

                var structure = new SalaryStructure
                {
                    Name = request.Name,
                    UserId = request.UserId,
                    IsDefault = isCompanyDefault,
                    IsActive = true
                };

                _db.SalaryStructures.Add(structure);
                await _db.SaveChangesAsync();

                var items = request.Items.Select(i => new SalaryStructureItem
                {
                    SalaryStructureId = structure.Id,
                    PayHeadTypeId = i.PayHeadTypeId,
                    Percentage = i.Percentage,
                    FixedAmount = i.FixedAmount,
                    SortOrder = i.SortOrder
                }).ToList();

                _db.SalaryStructureItems.AddRange(items);
                await _db.SaveChangesAsync();

                return Ok(new { success = true, data = structure });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        [HttpPatch]
        public async Task<IActionResult> Update([FromBody] SalaryStructureRequest request)
        {
            try
            {
                if (!await IsCallerHrOrAdmin())
                    return Unauthorized(new { success = false, message = "You do not have permission to manage salary structures" });

                if (!request.Id.HasValue) return Ok(new { success = false, message = "Id is required." });

                var validation = ValidateItems(request.Items);
                if (validation != null) return Ok(new { success = false, message = validation });

                var structure = await _db.SalaryStructures.FirstOrDefaultAsync(s => s.Id == request.Id.Value);
                if (structure == null) return Ok(new { success = false, message = "Salary structure not found." });

                structure.Name = request.Name;

                var existingItems = await _db.SalaryStructureItems.Where(i => i.SalaryStructureId == structure.Id).ToListAsync();
                _db.SalaryStructureItems.RemoveRange(existingItems);

                var newItems = request.Items.Select(i => new SalaryStructureItem
                {
                    SalaryStructureId = structure.Id,
                    PayHeadTypeId = i.PayHeadTypeId,
                    Percentage = i.Percentage,
                    FixedAmount = i.FixedAmount,
                    SortOrder = i.SortOrder
                }).ToList();
                _db.SalaryStructureItems.AddRange(newItems);

                await _db.SaveChangesAsync();

                return Ok(new { success = true, data = structure });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        /// Percentage-based items must sum to exactly 100; fixed-amount items are excluded from that sum.
        private string? ValidateItems(List<SalaryStructureItemRequest> items)
        {
            if (items == null || items.Count == 0) return "At least one allowance head is required.";
            var percentageSum = items.Where(i => i.Percentage.HasValue).Sum(i => i.Percentage!.Value);
            var hasFixed = items.Any(i => i.FixedAmount.HasValue);
            if (!hasFixed && percentageSum != 100)
                return $"Percentages must sum to 100 (currently {percentageSum}).";
            return null;
        }
    }
}
