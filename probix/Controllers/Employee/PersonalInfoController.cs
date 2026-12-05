using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProBix.Entity.Auth;
using ProBix.Entity.Employee;
using ProBix.Entity.Master;
using ProBix.Repository;
using ProBix.Service;
using System.Security.Claims;
using System.Text.Json.Serialization;

namespace ProBix.Controllers.Employee
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class PersonalInfoController : ControllerBase
    {
        private readonly IRepository<PersonalInfo> _personalInfoRepository;
        private readonly IRepository<User> _userRepository;
        private readonly IRepository<UserRole> _userRoleRepository;
        private readonly IRepository<Role> _roleRepository;
        private readonly IRepository<Department> _departmentRepository;
        private readonly IRepository<Education> _educationRepository;
        private readonly IRepository<JobExperience> _jobExperienceRepository;
        private readonly IWebHostEnvironment _environment;
        private readonly string _uploadFolderPath;
        private readonly string[] _allowedExtensions = new[] { ".jpg", ".png", ".jpeg", ".pdf", ".doc", ".docx" };

        public PersonalInfoController(
            IRepository<PersonalInfo> personalInfoRepository,
            IRepository<User> userRepository,
            IRepository<UserRole> userRoleRepository,
            IRepository<Role> roleRepository,
            IRepository<Department> departmentRepository,
            IRepository<Education> educationRepository,
            IRepository<JobExperience> jobExperienceRepository,
            IWebHostEnvironment environment)
        {
            _personalInfoRepository = personalInfoRepository;
            _userRepository = userRepository;
            _userRoleRepository = userRoleRepository;
            _roleRepository = roleRepository;
            _departmentRepository = departmentRepository;
            _educationRepository = educationRepository;
            _jobExperienceRepository = jobExperienceRepository;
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

        [HttpGet("{userId:int}")]
        public async Task<IActionResult> GetPersonalInfo(int userId)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!int.TryParse(userIdClaim, out int callerId))
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                if (userId != callerId && !await IsCallerHrOrAdmin())
                    return Unauthorized(new { success = false, message = "You do not have permission to view this employee's personal info" });

                var info = await _personalInfoRepository.FindOneAsync(p => p.UserId == userId);
                return Ok(new { success = true, data = info });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Failed to load personal info", error = ex.Message });
            }
        }

        [HttpPatch("{userId:int}")]
        public async Task<IActionResult> SavePersonalInfo(int userId, [FromBody] PersonalInfoRequest request)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!int.TryParse(userIdClaim, out int callerId))
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                if (userId != callerId && !await IsCallerHrOrAdmin())
                    return Unauthorized(new { success = false, message = "You do not have permission to update this employee's personal info" });

                var targetUser = await _userRepository.FindOneAsync(u => u.Id == userId);
                if (targetUser == null)
                    return Ok(new { success = false, message = "Employee not found!" });

                var info = await _personalInfoRepository.FindOneAsync(p => p.UserId == userId);
                var isNew = info == null;
                if (isNew)
                {
                    info = new PersonalInfo { UserId = userId };
                }

                if (request.FirstName != null) info!.FirstName = request.FirstName;
                if (request.LastName != null) info!.LastName = request.LastName;
                if (request.FatherName != null) info!.FatherName = request.FatherName;
                if (request.FatherPhone != null) info!.FatherPhone = request.FatherPhone;
                if (request.FatherNid != null) info!.FatherNid = request.FatherNid;
                if (request.FatherNidAttachment != null) info!.FatherNidAttachment = request.FatherNidAttachment;
                if (request.MotherName != null) info!.MotherName = request.MotherName;
                if (request.MotherPhone != null) info!.MotherPhone = request.MotherPhone;
                if (request.MotherNid != null) info!.MotherNid = request.MotherNid;
                if (request.MotherNidAttachment != null) info!.MotherNidAttachment = request.MotherNidAttachment;
                if (request.Dob.HasValue) info!.Dob = request.Dob;
                if (request.LocalGuardianName != null) info!.LocalGuardianName = request.LocalGuardianName;
                if (request.LocalGuardianPhone != null) info!.LocalGuardianPhone = request.LocalGuardianPhone;
                if (request.Gender.HasValue) info!.Gender = request.Gender;
                if (request.Religion.HasValue) info!.Religion = request.Religion;
                if (request.MaritalStatus.HasValue) info!.MaritalStatus = request.MaritalStatus;
                if (request.NationalId != null) info!.NationalId = request.NationalId;
                if (request.PrimaryMobile != null) info!.PrimaryMobile = request.PrimaryMobile;
                if (request.SecondaryMobile != null) info!.SecondaryMobile = request.SecondaryMobile;
                if (request.NidAttachment != null) info!.NidAttachment = request.NidAttachment;
                if (request.EmergencyContact != null) info!.EmergencyContact = request.EmergencyContact;
                if (request.BloodGroup.HasValue) info!.BloodGroup = request.BloodGroup;
                if (request.PresentAddress != null) info!.PresentAddress = request.PresentAddress;
                if (request.PermanentAddress != null) info!.PermanentAddress = request.PermanentAddress;
                if (request.CvAttachment != null) info!.CvAttachment = request.CvAttachment;

                if (isNew)
                    await _personalInfoRepository.AddAsync(info!);
                else
                    await _personalInfoRepository.UpdateAsync(info!);

                return Ok(new { success = true, data = info });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Failed to save personal info", error = ex.Message });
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

        [HttpPost("upload-cv")]
        public async Task<IActionResult> UploadCv(IFormFile file)
        {
            try
            {
                if (file == null || file.Length == 0)
                    return BadRequest(new { success = false, message = "No file uploaded" });

                var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (extension != ".pdf")
                    return BadRequest(new { success = false, message = "CV must be a PDF file" });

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
                return StatusCode(500, new { success = false, message = "CV upload failed", error = ex.Message });
            }
        }

        // GET /api/PersonalInfo/{userId}/cv-pdf — HR downloads a modern-design CV combining
        // basic profile, personal info, family info, address, education and work experience.
        [HttpGet("{userId:int}/cv-pdf")]
        public async Task<IActionResult> DownloadCvPdf(int userId)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!int.TryParse(userIdClaim, out int callerId))
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                if (userId != callerId && !await IsCallerHrOrAdmin())
                    return Unauthorized(new { success = false, message = "You do not have permission to download this employee's CV" });

                var user = await _userRepository.FindOneAsync(u => u.Id == userId);
                if (user == null)
                    return Ok(new { success = false, message = "Employee not found." });

                var info = await _personalInfoRepository.FindOneAsync(p => p.UserId == userId);

                var userRole = await _userRoleRepository.FindOneAsync(ur => ur.UserId == userId);
                string? designation = null;
                string? department = null;
                if (userRole != null)
                {
                    var role = await _roleRepository.FindOneAsync(r => r.Id == userRole.RoleId);
                    designation = role?.Name;
                    if (role?.DepartmentId.HasValue == true)
                    {
                        var dept = await _departmentRepository.FindOneAsync(d => d.Id == role.DepartmentId.Value);
                        department = dept?.Name;
                    }
                }

                var educations = await _educationRepository.FindAsync(e => e.UserId == userId);
                var experiences = await _jobExperienceRepository.FindAsync(e => e.UserId == userId);

                byte[]? photoBytes = null;
                if (!string.IsNullOrWhiteSpace(user.ImgUrl) && !user.ImgUrl.StartsWith("http"))
                {
                    var photoPath = Path.Combine(_uploadFolderPath, user.ImgUrl);
                    if (System.IO.File.Exists(photoPath))
                        photoBytes = await System.IO.File.ReadAllBytesAsync(photoPath);
                }

                string? FormatDate(long? ms) => ms.HasValue ? DateTimeOffset.FromUnixTimeMilliseconds(ms.Value).UtcDateTime.ToString("dd MMM yyyy") : null;

                var cvData = new EmployeeCvData
                {
                    Name = user.Name ?? "Employee",
                    EmployeeId = user.EmployeeId,
                    Designation = designation,
                    Department = department,
                    Email = user.Email,
                    Phone = user.Phone,
                    AlternativePhone = user.AlternativePhone,
                    PhotoBytes = photoBytes,

                    Dob = FormatDate(info?.Dob),
                    Gender = info?.Gender?.ToString(),
                    Religion = info?.Religion?.ToString(),
                    MaritalStatus = info?.MaritalStatus?.ToString(),
                    BloodGroup = FormatBloodGroup(info?.BloodGroup),
                    NationalId = info?.NationalId,
                    EmergencyContact = info?.EmergencyContact,

                    FatherName = info?.FatherName,
                    FatherPhone = info?.FatherPhone,
                    FatherNid = info?.FatherNid,
                    MotherName = info?.MotherName,
                    MotherPhone = info?.MotherPhone,
                    MotherNid = info?.MotherNid,

                    PresentAddress = info?.PresentAddress,
                    PermanentAddress = info?.PermanentAddress,

                    Education = educations
                        .OrderByDescending(e => e.YearOfPassing)
                        .Select(e => new EmployeeCvEducationRow
                        {
                            Level = FormatEducationLevel(e.Level),
                            Board = e.Board?.ToString(),
                            MajorOrGroup = e.MajorOrGroup,
                            InstituteName = e.InstituteName ?? "-",
                            YearOfPassing = e.YearOfPassing?.ToString(),
                            Result = e.Result
                        }).ToList(),

                    Experience = experiences
                        .OrderByDescending(e => e.JoiningDate)
                        .Select(e => new EmployeeCvExperienceRow
                        {
                            CompanyName = e.CompanyName ?? "-",
                            Designation = e.Designation,
                            JoiningDate = FormatDate(e.JoiningDate),
                            RetirementDate = FormatDate(e.RetirementDate),
                            IsVerified = e.IsVerified
                        }).ToList()
                };

                var generator = new EmployeeCvPdfGenerator();
                var pdfBytes = generator.GeneratePdf(cvData);

                var safeName = string.Join("_", (user.Name ?? "Employee").Split(Path.GetInvalidFileNameChars()));
                return File(pdfBytes, "application/pdf", $"{safeName}_CV.pdf");
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Failed to generate CV", error = ex.Message });
            }
        }

        private static string FormatEducationLevel(EEducationLevel level) => level switch
        {
            EEducationLevel.Ssc => "SSC",
            EEducationLevel.HscOrDiploma => "HSC / Diploma",
            EEducationLevel.HonoursOrDegree => "Honours / Degree",
            EEducationLevel.Masters => "Masters",
            _ => level.ToString()
        };

        private static string? FormatBloodGroup(EBloodGroup? bg) => bg switch
        {
            EBloodGroup.APositive => "A+",
            EBloodGroup.ANegative => "A-",
            EBloodGroup.BPositive => "B+",
            EBloodGroup.BNegative => "B-",
            EBloodGroup.ABPositive => "AB+",
            EBloodGroup.ABNegative => "AB-",
            EBloodGroup.OPositive => "O+",
            EBloodGroup.ONegative => "O-",
            null => null,
            _ => bg.ToString()
        };
    }

    public class PersonalInfoRequest
    {
        [JsonPropertyName("first_name")] public string? FirstName { get; set; }
        [JsonPropertyName("last_name")] public string? LastName { get; set; }
        [JsonPropertyName("father_name")] public string? FatherName { get; set; }
        [JsonPropertyName("father_phone")] public string? FatherPhone { get; set; }
        [JsonPropertyName("father_nid")] public string? FatherNid { get; set; }
        [JsonPropertyName("father_nid_attachment")] public string? FatherNidAttachment { get; set; }
        [JsonPropertyName("mother_name")] public string? MotherName { get; set; }
        [JsonPropertyName("mother_phone")] public string? MotherPhone { get; set; }
        [JsonPropertyName("mother_nid")] public string? MotherNid { get; set; }
        [JsonPropertyName("mother_nid_attachment")] public string? MotherNidAttachment { get; set; }
        [JsonPropertyName("dob")] public long? Dob { get; set; }
        [JsonPropertyName("local_guardian_name")] public string? LocalGuardianName { get; set; }
        [JsonPropertyName("local_guardian_phone")] public string? LocalGuardianPhone { get; set; }
        [JsonPropertyName("gender")] public EGender? Gender { get; set; }
        [JsonPropertyName("religion")] public EReligion? Religion { get; set; }
        [JsonPropertyName("marital_status")] public EMaritalStatus? MaritalStatus { get; set; }
        [JsonPropertyName("national_id")] public string? NationalId { get; set; }
        [JsonPropertyName("primary_mobile")] public string? PrimaryMobile { get; set; }
        [JsonPropertyName("secondary_mobile")] public string? SecondaryMobile { get; set; }
        [JsonPropertyName("nid_attachment")] public string? NidAttachment { get; set; }
        [JsonPropertyName("emergency_contact")] public string? EmergencyContact { get; set; }
        [JsonPropertyName("blood_group")] public EBloodGroup? BloodGroup { get; set; }
        [JsonPropertyName("present_address")] public string? PresentAddress { get; set; }
        [JsonPropertyName("permanent_address")] public string? PermanentAddress { get; set; }
        [JsonPropertyName("cv_attachment")] public string? CvAttachment { get; set; }
    }
}
