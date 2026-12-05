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
    public class EducationController : ControllerBase
    {
        private readonly IRepository<Education> _educationRepository;
        private readonly IRepository<User> _userRepository;
        private readonly IRepository<UserRole> _userRoleRepository;
        private readonly IRepository<Role> _roleRepository;
        private readonly IWebHostEnvironment _environment;
        private readonly string _uploadFolderPath;
        private readonly string[] _allowedExtensions = new[] { ".jpg", ".png", ".jpeg", ".pdf", ".doc", ".docx" };

        public EducationController(
            IRepository<Education> educationRepository,
            IRepository<User> userRepository,
            IRepository<UserRole> userRoleRepository,
            IRepository<Role> roleRepository,
            IWebHostEnvironment environment)
        {
            _educationRepository = educationRepository;
            _userRepository = userRepository;
            _userRoleRepository = userRoleRepository;
            _roleRepository = roleRepository;
            _environment = environment;
            _uploadFolderPath = Path.Combine(_environment.ContentRootPath, "uploads");

            if (!Directory.Exists(_uploadFolderPath))
            {
                Directory.CreateDirectory(_uploadFolderPath);
            }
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
        public async Task<IActionResult> GetEducations([FromQuery] int userId)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!int.TryParse(userIdClaim, out int callerId))
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                if (userId != callerId && !await IsCallerHrOrAdmin())
                    return Unauthorized(new { success = false, message = "You do not have permission to view this employee's education records" });

                var items = await _educationRepository.FindAsync(e => e.UserId == userId);
                return Ok(new { success = true, data = items.OrderByDescending(e => e.CreatedAt) });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Failed to load education records", error = ex.Message });
            }
        }

        [HttpPut]
        public async Task<IActionResult> AddEducation([FromBody] EducationRequest request)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!int.TryParse(userIdClaim, out int callerId))
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                if (request.UserId != callerId && !await IsCallerHrOrAdmin())
                    return Unauthorized(new { success = false, message = "You do not have permission to add an education record for this employee" });

                var education = new Education
                {
                    UserId = request.UserId,
                    Level = request.Level,
                    Board = request.Board,
                    MajorOrGroup = request.MajorOrGroup,
                    InstituteName = request.InstituteName,
                    YearOfPassing = request.YearOfPassing,
                    Result = request.Result,
                    CertificateAttachment = request.CertificateAttachment,
                    AdditionalAchievement = request.AdditionalAchievement,
                    AdditionalAchievementAttachment = request.AdditionalAchievementAttachment
                };

                var created = await _educationRepository.AddAsync(education);
                return Ok(new { success = true, data = created });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Failed to add education record", error = ex.Message });
            }
        }

        [HttpPatch]
        public async Task<IActionResult> UpdateEducation([FromBody] EducationUpdateRequest request)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!int.TryParse(userIdClaim, out int callerId))
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                var existing = await _educationRepository.FindOneAsync(e => e.Id == request.Id);
                if (existing == null)
                    return Ok(new { success = false, message = "Not Exist!" });

                if (existing.UserId != callerId && !await IsCallerHrOrAdmin())
                    return Unauthorized(new { success = false, message = "You do not have permission to update this education record" });

                await _educationRepository.UpdatePartialAsync(existing, request);
                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Failed to update education record", error = ex.Message });
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteEducation(int id)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!int.TryParse(userIdClaim, out int callerId))
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                var existing = await _educationRepository.FindOneAsync(e => e.Id == id);
                if (existing == null)
                    return Ok(new { success = false, message = "Not Exist!" });

                if (existing.UserId != callerId && !await IsCallerHrOrAdmin())
                    return Unauthorized(new { success = false, message = "You do not have permission to delete this education record" });

                await _educationRepository.DeleteAsync(existing);
                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Failed to delete education record", error = ex.Message });
            }
        }

        [HttpPost("upload-attachment")]
        public async Task<IActionResult> UploadAttachment(IFormFile file)
        {
            try
            {
                if (file == null || file.Length == 0)
                    return BadRequest(new { success = false, message = "No file uploaded" });

                var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (!_allowedExtensions.Contains(extension))
                    return BadRequest(new { success = false, message = $"Invalid file type: {extension}. Allowed: {string.Join(", ", _allowedExtensions)}" });

                if (file.Length > 10 * 1024 * 1024)
                    return BadRequest(new { success = false, message = "File exceeds the 10MB limit" });

                var uniqueFileName = $"{Guid.NewGuid():N}{extension}";
                var filePath = Path.Combine(_uploadFolderPath, uniqueFileName);

                await using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                return Ok(new
                {
                    success = true,
                    data = new { url = uniqueFileName, name = file.FileName }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Attachment upload failed", error = ex.Message });
            }
        }
    }

    public class EducationRequest
    {
        [JsonPropertyName("user_id")] public int UserId { get; set; }
        [JsonPropertyName("level")] public EEducationLevel Level { get; set; }
        [JsonPropertyName("board")] public EEducationBoard? Board { get; set; }
        [JsonPropertyName("major_or_group")] public string? MajorOrGroup { get; set; }
        [JsonPropertyName("institute_name")] public string? InstituteName { get; set; }
        [JsonPropertyName("year_of_passing")] public int? YearOfPassing { get; set; }
        [JsonPropertyName("result")] public string? Result { get; set; }
        [JsonPropertyName("certificate_attachment")] public string? CertificateAttachment { get; set; }
        [JsonPropertyName("additional_achievement")] public string? AdditionalAchievement { get; set; }
        [JsonPropertyName("additional_achievement_attachment")] public string? AdditionalAchievementAttachment { get; set; }
    }

    public class EducationUpdateRequest : ProBix.Model.UpdateRequest
    {
        [JsonPropertyName("level")] public EEducationLevel? Level { get; set; }
        [JsonPropertyName("board")] public EEducationBoard? Board { get; set; }
        [JsonPropertyName("major_or_group")] public string? MajorOrGroup { get; set; }
        [JsonPropertyName("institute_name")] public string? InstituteName { get; set; }
        [JsonPropertyName("year_of_passing")] public int? YearOfPassing { get; set; }
        [JsonPropertyName("result")] public string? Result { get; set; }
        [JsonPropertyName("certificate_attachment")] public string? CertificateAttachment { get; set; }
        [JsonPropertyName("additional_achievement")] public string? AdditionalAchievement { get; set; }
        [JsonPropertyName("additional_achievement_attachment")] public string? AdditionalAchievementAttachment { get; set; }
    }
}
