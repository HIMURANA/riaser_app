using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProBix.Data;
using ProBix.Entity.Auth;
using ProBix.Model;
using ProBix.Repository;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;

using ProBix.Service;
using ProBix.Service.Access;

namespace ProBix.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UserController : ControllerBase
    {
        private readonly IMapper _mapper;
        private readonly IRepository<UserRole> _userRoleRepository;
        private readonly IUserRepository _userCustomRepository;
        private readonly AppDbContext _db;
        private readonly IWebHostEnvironment _environment;

        public UserController(
            IMapper mapper,
            IRepository<UserRole> userRoleRepository,
            IUserRepository userCustomRepository,
            AppDbContext db,
            IWebHostEnvironment environment)
        {
            _mapper = mapper;
            _userCustomRepository = userCustomRepository;
            _userRoleRepository = userRoleRepository;
            _db = db;
            _environment = environment;
        }

        /// <summary>
        /// GET /api/user/with-permission?key=pool_sales_advisor&amp;branchId= — active users whose role holds the key with read
        /// (a user pool like "sales advisors", or any screen key). Replaces front-end filters on department / access level.
        /// Super users are not listed (they are not members of pools).
        /// </summary>
        [HttpGet("with-permission")]
        [SelfService("user pickers (names / roles only)")]
        public async Task<IActionResult> GetUsersWithPermission([FromQuery] string? key, [FromQuery] int? branchId)
        {
            if (string.IsNullOrWhiteSpace(key) || key.Length > 200)
                return Ok(new { success = false, message = "key is required." });

            var roleIds = RowAccess.RolesWith(_db, key.Trim());
            var rows = await _db.UserRoles.AsNoTracking()
                .Where(ur => roleIds.Contains(ur.RoleId) && ur.User!.IsActive != false && ur.User.IsSuper != true
                             && (branchId == null || ur.BranchId == branchId))
                .Select(ur => new { ur.UserId, ur.User!.Name, ur.User.EmployeeId, ur.User.ImgUrl, ur.BranchId, RoleName = ur.Role!.Name })
                .ToListAsync();

            var data = rows.GroupBy(r => r.UserId).Select(g => g.First())
                .OrderBy(r => r.Name)
                .Select(r => new { id = r.UserId, name = r.Name, employee_id = r.EmployeeId, img_url = r.ImgUrl, branch_id = r.BranchId, role_name = r.RoleName })
                .ToList();
            return Ok(new { success = true, data });
        }

        /// <summary>GET /api/user/list — list all users (any authenticated user)</summary>
        [HttpGet("list")]
        [Authorize]
        [SelfService("user pickers (names / roles only)")]
        public async Task<IActionResult> GetUser()
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var usereRoleId = User.Claims.FirstOrDefault(c => c.Type == "user_role_id")?.Value;

                if (usereRoleId == null || userId == null)
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                var users = await _userCustomRepository.GetAllUserRolesAsync();

                if (users == null)
                    return Ok(new { success = false, message = "User not found!" });

                return Ok(new { success = true, data = users });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>GET /api/user/me — get my own profile</summary>
        [HttpGet("me")]
        [Authorize]
        [SelfService("own profile")]
        public async Task<IActionResult> GetMyProfile()
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!int.TryParse(userIdClaim, out int userId))
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                var profile = await _userCustomRepository.GetUserRolesByUserIdAsync(userId);
                if (profile == null)
                    return Ok(new { success = false, message = "User not found!" });

                return Ok(new { success = true, data = profile });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// PATCH /api/user/update-profile — update OWN profile info (dob, joining_date, alternative_phone, address, name).
        /// Cannot change IsActive from this endpoint.
        /// </summary>
        [HttpPatch("update-profile")]
        [Authorize]
        [SelfService("own profile")]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest request)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!int.TryParse(userIdClaim, out int userId))
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                var user = await _db.Users.FindAsync(userId);
                if (user == null)
                    return Ok(new { success = false, message = "User not found!" });

                if (request.Name != null)          user.Name = request.Name;
                if (request.Dob.HasValue)          user.Dob = request.Dob;
                if (request.JoiningDate.HasValue)  user.JoiningDate = request.JoiningDate;
                if (request.AlternativePhone != null) user.AlternativePhone = request.AlternativePhone;
                if (request.Address != null)       user.Address = request.Address;

                await _db.SaveChangesAsync();

                var updated = await _userCustomRepository.GetUserRolesByUserIdAsync(userId);
                return Ok(new { success = true, data = updated });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// POST /api/user/upload-avatar — upload avatar image for the logged-in user.
        /// </summary>
        [HttpPost("upload-avatar")]
        [Authorize]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> UploadAvatar(IFormFile file)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!int.TryParse(userIdClaim, out int userId))
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                if (file == null || file.Length == 0)
                    return BadRequest(new { success = false, message = "No file uploaded." });

                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
                var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (!allowedExtensions.Contains(extension))
                    return BadRequest(new { success = false, message = "Only image files (jpg, jpeg, png, webp) are allowed." });

                if (file.Length > 5 * 1024 * 1024)
                    return BadRequest(new { success = false, message = "File size must not exceed 5 MB." });

                var uploadsPath = Path.Combine(_environment.ContentRootPath, "uploads");
                if (!Directory.Exists(uploadsPath))
                    Directory.CreateDirectory(uploadsPath);

                var user = await _db.Users.FindAsync(userId);
                if (user == null)
                    return Ok(new { success = false, message = "User not found!" });

                // Delete old avatar file if exists and is a local file
                if (!string.IsNullOrEmpty(user.ImgUrl))
                {
                    var oldFilePath = Path.Combine(uploadsPath, user.ImgUrl);
                    if (System.IO.File.Exists(oldFilePath))
                        System.IO.File.Delete(oldFilePath);
                }

                var uniqueFileName = $"avatar_{userId}_{Guid.NewGuid():N}{extension}";
                var filePath = Path.Combine(uploadsPath, uniqueFileName);

                await using (var stream = new FileStream(filePath, FileMode.Create))
                    await file.CopyToAsync(stream);

                user.ImgUrl = uniqueFileName;
                await _db.SaveChangesAsync();

                return Ok(new
                {
                    success = true,
                    data = new { imgUrl = uniqueFileName, imgFullUrl = $"/uploads/{uniqueFileName}" }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        private Task<bool> IsCallerHrOrAdmin(int callerId) => this.HasPermissionAsync(AccessKeys.HrEmployeeRecords); // Access Rules key, managed in Role Permission

        /// <summary>
        /// GET /api/user/admin/{targetUserId} — HR/admin-only: view any user's profile + roles.
        /// </summary>
        [HttpGet("admin/{targetUserId:int}")]
        [Authorize]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> AdminGetUser(int targetUserId)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!int.TryParse(userIdClaim, out int callerId))
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                if (targetUserId != callerId && !await IsCallerHrOrAdmin(callerId))
                    return Unauthorized(new { success = false, message = "You do not have permission to view this employee's profile" });

                var profile = await _userCustomRepository.GetUserRolesByUserIdAsync(targetUserId);
                if (profile == null)
                    return Ok(new { success = false, message = "User not found!" });

                return Ok(new { success = true, data = profile });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// PATCH /api/user/admin/update-user/{targetUserId} — admin-only: update any user's profile + active status.
        /// The caller cannot deactivate themselves.
        /// </summary>
        [HttpPatch("admin/update-user/{targetUserId:int}")]
        [Authorize]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> AdminUpdateUser(int targetUserId, [FromBody] AdminUpdateUserRequest request)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!int.TryParse(userIdClaim, out int callerId))
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                // The summary above says admin-only; enforce it (same HR/admin check as AdminGetUser). Without this any
                // logged-in employee could rename, edit or deactivate any other account.
                if (!await IsCallerHrOrAdmin(callerId))
                    return Unauthorized(new { success = false, message = "You do not have permission to edit this employee" });

                var targetUser = await _db.Users.FindAsync(targetUserId);
                if (targetUser == null)
                    return Ok(new { success = false, message = "Target user not found!" });

                if (request.Name != null)            targetUser.Name = request.Name;
                if (request.EmployeeId != null)      targetUser.EmployeeId = request.EmployeeId;
                if (request.Dob.HasValue)            targetUser.Dob = request.Dob;
                if (request.JoiningDate.HasValue)    targetUser.JoiningDate = request.JoiningDate;
                if (request.AlternativePhone != null) targetUser.AlternativePhone = request.AlternativePhone;
                if (request.Address != null)         targetUser.Address = request.Address;

                // IsActive: prevent self-deactivation
                if (request.IsActive.HasValue)
                {
                    if (targetUserId == callerId && request.IsActive == false)
                        return Ok(new { success = false, message = "You cannot deactivate your own account." });

                    targetUser.IsActive = request.IsActive.Value;
                }

                await _db.SaveChangesAsync();

                var updated = await _userCustomRepository.GetUserRolesByUserIdAsync(targetUserId);
                return Ok(new { success = true, data = updated });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// PUT /api/user/admin/{targetUserId}/verify-profile — HR/admin-only: mark an employee's overall
        /// profile as verified, shown as a badge on their avatar.
        /// </summary>
        [HttpPut("admin/{targetUserId:int}/verify-profile")]
        [Authorize]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> VerifyProfile(int targetUserId)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!int.TryParse(userIdClaim, out int callerId))
                    return Unauthorized(new { success = false, message = "Unauthorized User" });

                if (!await IsCallerHrOrAdmin(callerId))
                    return Unauthorized(new { success = false, message = "You do not have permission to verify employee profiles" });

                var targetUser = await _db.Users.FindAsync(targetUserId);
                if (targetUser == null)
                    return Ok(new { success = false, message = "Target user not found!" });

                targetUser.IsProfileVerified = true;
                targetUser.ProfileVerifiedBy = callerId;
                targetUser.ProfileVerifiedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

                await _db.SaveChangesAsync();

                var updated = await _userCustomRepository.GetUserRolesByUserIdAsync(targetUserId);
                return Ok(new { success = true, data = updated });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }
    }

    // ---------- Request DTOs ----------

    public class UpdateProfileRequest
    {
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("dob")]
        public long? Dob { get; set; }

        [JsonPropertyName("joining_date")]
        public long? JoiningDate { get; set; }

        [JsonPropertyName("alternative_phone")]
        public string? AlternativePhone { get; set; }

        [JsonPropertyName("address")]
        public string? Address { get; set; }
    }

    public class AdminUpdateUserRequest
    {
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("employee_id")]
        public string? EmployeeId { get; set; }

        [JsonPropertyName("dob")]
        public long? Dob { get; set; }

        [JsonPropertyName("joining_date")]
        public long? JoiningDate { get; set; }

        [JsonPropertyName("alternative_phone")]
        public string? AlternativePhone { get; set; }

        [JsonPropertyName("address")]
        public string? Address { get; set; }

        [JsonPropertyName("is_active")]
        public bool? IsActive { get; set; }
    }
}
