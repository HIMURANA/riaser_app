using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProBix.Entity.Auth;
using ProBix.Entity.Employee;
using ProBix.Repository;
using System.Security.Claims;
using System.Text.Json.Serialization;

namespace ProBix.Controllers.Employee
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class JobExperienceController : ControllerBase
    {
        private readonly IRepository<JobExperience> _jobExperienceRepository;
        private readonly IRepository<User> _userRepository;
        private readonly IRepository<UserRole> _userRoleRepository;
        private readonly IRepository<Role> _roleRepository;

        public JobExperienceController(
            IRepository<JobExperience> jobExperienceRepository,
            IRepository<User> userRepository,
            IRepository<UserRole> userRoleRepository,
            IRepository<Role> roleRepository)
        {
            _jobExperienceRepository = jobExperienceRepository;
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
        public async Task<IActionResult> GetJobExperiences([FromQuery] int userId)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!int.TryParse(userIdClaim, out int callerId))
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                if (userId != callerId && !await IsCallerHrOrAdmin())
                    return Unauthorized(new { success = false, message = "You do not have permission to view this employee's job experience" });

                var items = await _jobExperienceRepository.FindAsync(j => j.UserId == userId);
                return Ok(new { success = true, data = items.OrderByDescending(j => j.CreatedAt) });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Failed to load job experience", error = ex.Message });
            }
        }

        [HttpPut]
        public async Task<IActionResult> AddJobExperience([FromBody] JobExperienceRequest request)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!int.TryParse(userIdClaim, out int callerId))
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                if (request.UserId != callerId && !await IsCallerHrOrAdmin())
                    return Unauthorized(new { success = false, message = "You do not have permission to add a job experience record for this employee" });

                var jobExperience = new JobExperience
                {
                    UserId = request.UserId,
                    CompanyName = request.CompanyName,
                    CompanyAddress = request.CompanyAddress,
                    CompanyPhone = request.CompanyPhone,
                    Designation = request.Designation,
                    JoiningDate = request.JoiningDate,
                    RetirementDate = request.RetirementDate
                };

                var created = await _jobExperienceRepository.AddAsync(jobExperience);
                return Ok(new { success = true, data = created });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Failed to add job experience record", error = ex.Message });
            }
        }

        [HttpPatch]
        public async Task<IActionResult> UpdateJobExperience([FromBody] JobExperienceUpdateRequest request)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!int.TryParse(userIdClaim, out int callerId))
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                var existing = await _jobExperienceRepository.FindOneAsync(j => j.Id == request.Id);
                if (existing == null)
                    return Ok(new { success = false, message = "Not Exist!" });

                if (existing.UserId != callerId && !await IsCallerHrOrAdmin())
                    return Unauthorized(new { success = false, message = "You do not have permission to update this job experience record" });

                // Editing details un-verifies a previously HR-verified entry.
                if (existing.IsVerified)
                {
                    existing.IsVerified = false;
                    existing.VerifiedBy = null;
                    existing.VerifiedAt = null;
                }

                await _jobExperienceRepository.UpdatePartialAsync(existing, request);
                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Failed to update job experience record", error = ex.Message });
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteJobExperience(int id)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!int.TryParse(userIdClaim, out int callerId))
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                var existing = await _jobExperienceRepository.FindOneAsync(j => j.Id == id);
                if (existing == null)
                    return Ok(new { success = false, message = "Not Exist!" });

                if (existing.UserId != callerId && !await IsCallerHrOrAdmin())
                    return Unauthorized(new { success = false, message = "You do not have permission to delete this job experience record" });

                await _jobExperienceRepository.DeleteAsync(existing);
                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Failed to delete job experience record", error = ex.Message });
            }
        }

        [HttpPut("{id}/verify")]
        public async Task<IActionResult> VerifyJobExperience(int id)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!int.TryParse(userIdClaim, out int callerId))
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                if (!await IsCallerHrOrAdmin())
                    return Unauthorized(new { success = false, message = "You do not have permission to verify job experience records" });

                var existing = await _jobExperienceRepository.FindOneAsync(j => j.Id == id);
                if (existing == null)
                    return Ok(new { success = false, message = "Not Exist!" });

                existing.IsVerified = true;
                existing.VerifiedBy = callerId;
                existing.VerifiedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

                await _jobExperienceRepository.UpdateAsync(existing);
                return Ok(new { success = true, data = existing });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Failed to verify job experience record", error = ex.Message });
            }
        }
    }

    public class JobExperienceRequest
    {
        [JsonPropertyName("user_id")] public int UserId { get; set; }
        [JsonPropertyName("company_name")] public string? CompanyName { get; set; }
        [JsonPropertyName("company_address")] public string? CompanyAddress { get; set; }
        [JsonPropertyName("company_phone")] public string? CompanyPhone { get; set; }
        [JsonPropertyName("designation")] public string? Designation { get; set; }
        [JsonPropertyName("joining_date")] public long? JoiningDate { get; set; }
        [JsonPropertyName("retirement_date")] public long? RetirementDate { get; set; }
    }

    public class JobExperienceUpdateRequest : ProBix.Model.UpdateRequest
    {
        [JsonPropertyName("company_name")] public string? CompanyName { get; set; }
        [JsonPropertyName("company_address")] public string? CompanyAddress { get; set; }
        [JsonPropertyName("company_phone")] public string? CompanyPhone { get; set; }
        [JsonPropertyName("designation")] public string? Designation { get; set; }
        [JsonPropertyName("joining_date")] public long? JoiningDate { get; set; }
        [JsonPropertyName("retirement_date")] public long? RetirementDate { get; set; }
    }
}
