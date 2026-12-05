using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Entity.Auth;
using ProBix.Entity.Messaging;
using ProBix.Entity.Notification;
using ProBix.Model.Notice;
using ProBix.Repository;
using ProBix.Service;
using System.Security.Claims;

namespace ProBix.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class NoticeController : ControllerBase
    {
        private readonly IRepository<Notice> _noticeRepository;
        private readonly IRepository<User> _userRepository;
        private readonly IRepository<UserRole> _userRoleRepository;
        private readonly IRepository<Role> _roleRepository;
        private readonly IWebHostEnvironment _environment;
        private readonly INotificationService _notificationService;
        private readonly IWhatsAppNotificationService _waNotificationService;
        private readonly string _uploadFolderPath;
        private readonly string[] _allowedExtensions = new[] { ".jpg", ".png", ".jpeg", ".pdf", ".doc", ".docx" };

        public NoticeController(
            IRepository<Notice> noticeRepository,
            IRepository<User> userRepository,
            IRepository<UserRole> userRoleRepository,
            IRepository<Role> roleRepository,
            IWebHostEnvironment environment,
            INotificationService notificationService,
            IWhatsAppNotificationService waNotificationService)
        {
            _noticeRepository = noticeRepository;
            _userRepository = userRepository;
            _userRoleRepository = userRoleRepository;
            _roleRepository = roleRepository;
            _environment = environment;
            _notificationService = notificationService;
            _waNotificationService = waNotificationService;
            _uploadFolderPath = Path.Combine(_environment.ContentRootPath, "uploads", "notices");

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

        [HttpGet("active")]
        public async Task<IActionResult> GetActiveNotices()
        {
            try
            {
                var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                var allNotices = await _noticeRepository.FindAsync(n => n.IsActive == true);

                var activeNotices = allNotices
                    .Where(n => (n.ActiveFrom == null || n.ActiveFrom <= now) &&
                                (n.ActiveTo == null || n.ActiveTo >= now))
                    .OrderByDescending(n => n.IsPinned)
                    .ThenByDescending(n => n.Priority)
                    .ThenByDescending(n => n.CreatedAt)
                    .ToList();

                var userIds = activeNotices.Select(n => n.CreatedBy).Distinct().ToList();
                var authors = await _userRepository.FindAsync(u => userIds.Contains(u.Id));
                var authorMap = authors.ToDictionary(u => u.Id, u => u.Name);

                var result = activeNotices.Select(n => new
                {
                    n.Id,
                    n.Title,
                    n.Content,
                    n.Priority,
                    n.ActiveFrom,
                    n.ActiveTo,
                    n.IsActive,
                    n.IsPinned,
                    n.AttachmentUrl,
                    n.AttachmentName,
                    n.AttachmentType,
                    n.ViewCount,
                    n.CreatedAt,
                    n.CreatedBy,
                    AuthorName = authorMap.ContainsKey(n.CreatedBy) ? authorMap[n.CreatedBy] : "HR Admin"
                });

                return Ok(new { success = true, data = result });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Failed to load active notices", error = ex.Message });
            }
        }

        [HttpGet("all")]
        public async Task<IActionResult> GetAllNotices()
        {
            try
            {
                if (!await IsCallerHrOrAdmin())
                {
                    return Unauthorized(new { success = false, message = "You do not have permission to manage notices" });
                }

                var allNotices = await _noticeRepository.GetAsync();
                var ordered = allNotices.OrderByDescending(n => n.CreatedAt).ToList();

                var userIds = ordered.Select(n => n.CreatedBy).Distinct().ToList();
                var authors = await _userRepository.FindAsync(u => userIds.Contains(u.Id));
                var authorMap = authors.ToDictionary(u => u.Id, u => u.Name);

                var result = ordered.Select(n => new
                {
                    n.Id,
                    n.Title,
                    n.Content,
                    n.Priority,
                    n.ActiveFrom,
                    n.ActiveTo,
                    n.IsActive,
                    n.IsPinned,
                    n.AttachmentUrl,
                    n.AttachmentName,
                    n.AttachmentType,
                    n.ViewCount,
                    n.CreatedAt,
                    n.CreatedBy,
                    AuthorName = authorMap.ContainsKey(n.CreatedBy) ? authorMap[n.CreatedBy] : "HR Admin"
                });

                return Ok(new { success = true, data = result });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Failed to load all notices", error = ex.Message });
            }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetNoticeById(int id)
        {
            try
            {
                var notice = await _noticeRepository.FindOneAsync(n => n.Id == id);
                if (notice == null)
                {
                    return NotFound(new { success = false, message = "Notice not found" });
                }

                notice.ViewCount++;
                await _noticeRepository.UpdateAsync(notice);

                var author = await _userRepository.FindOneAsync(u => u.Id == notice.CreatedBy);

                return Ok(new
                {
                    success = true,
                    data = new
                    {
                        notice.Id,
                        notice.Title,
                        notice.Content,
                        notice.Priority,
                        notice.ActiveFrom,
                        notice.ActiveTo,
                        notice.IsActive,
                        notice.IsPinned,
                        notice.AttachmentUrl,
                        notice.AttachmentName,
                        notice.AttachmentType,
                        notice.ViewCount,
                        notice.CreatedAt,
                        notice.CreatedBy,
                        AuthorName = author?.Name ?? "HR Admin"
                    }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Failed to get notice", error = ex.Message });
            }
        }

        [HttpPost("create")]
        public async Task<IActionResult> CreateNotice([FromBody] NoticeCreateRequest request)
        {
            try
            {
                if (!await IsCallerHrOrAdmin())
                {
                    return Unauthorized(new { success = false, message = "You do not have permission to post notices" });
                }

                if (string.IsNullOrWhiteSpace(request.Title) || string.IsNullOrWhiteSpace(request.Content))
                {
                    return BadRequest(new { success = false, message = "Title and content are required" });
                }

                var notice = new Notice
                {
                    Title = request.Title,
                    Content = request.Content,
                    Priority = request.Priority,
                    ActiveFrom = request.ActiveFrom,
                    ActiveTo = request.ActiveTo,
                    IsActive = request.IsActive,
                    IsPinned = request.IsPinned,
                    AttachmentUrl = request.AttachmentUrl,
                    AttachmentName = request.AttachmentName,
                    AttachmentType = request.AttachmentType
                };

                await _noticeRepository.AddAsync(notice);

                if (notice.IsActive)
                {
                    await _notificationService.NotifyAllActiveUsersAsync(
                        ENotificationType.Notice,
                        "New notice published",
                        notice.Title,
                        link: "/",
                        relatedId: notice.Id
                    );

                    await _waNotificationService.NotifyNoticeAsync(notice.Id);
                }

                return Ok(new { success = true, message = "Notice created successfully", data = notice });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Failed to create notice", error = ex.Message });
            }
        }

        [HttpPut("update/{id}")]
        public async Task<IActionResult> UpdateNotice(int id, [FromBody] NoticeCreateRequest request)
        {
            try
            {
                if (!await IsCallerHrOrAdmin())
                {
                    return Unauthorized(new { success = false, message = "You do not have permission to update notices" });
                }

                var notice = await _noticeRepository.FindOneAsync(n => n.Id == id);
                if (notice == null)
                {
                    return NotFound(new { success = false, message = "Notice not found" });
                }

                if (!string.IsNullOrWhiteSpace(request.Title))
                    notice.Title = request.Title;
                if (!string.IsNullOrWhiteSpace(request.Content))
                    notice.Content = request.Content;

                notice.Priority = request.Priority;
                notice.ActiveFrom = request.ActiveFrom;
                notice.ActiveTo = request.ActiveTo;
                notice.IsActive = request.IsActive;
                notice.IsPinned = request.IsPinned;
                notice.AttachmentUrl = request.AttachmentUrl;
                notice.AttachmentName = request.AttachmentName;
                notice.AttachmentType = request.AttachmentType;

                await _noticeRepository.UpdateAsync(notice);

                return Ok(new { success = true, message = "Notice updated successfully", data = notice });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Failed to update notice", error = ex.Message });
            }
        }

        [HttpPut("toggle-status/{id}")]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            try
            {
                if (!await IsCallerHrOrAdmin())
                {
                    return Unauthorized(new { success = false, message = "You do not have permission to change notice status" });
                }

                var notice = await _noticeRepository.FindOneAsync(n => n.Id == id);
                if (notice == null)
                {
                    return NotFound(new { success = false, message = "Notice not found" });
                }

                notice.IsActive = !notice.IsActive;
                await _noticeRepository.UpdateAsync(notice);

                if (notice.IsActive)
                {
                    await _notificationService.NotifyAllActiveUsersAsync(
                        ENotificationType.Notice,
                        "New notice published",
                        notice.Title,
                        link: "/",
                        relatedId: notice.Id
                    );
                }

                return Ok(new { success = true, message = $"Notice is now {(notice.IsActive ? "Active" : "Inactive")}", isActive = notice.IsActive });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Failed to toggle notice status", error = ex.Message });
            }
        }

        [HttpDelete("delete/{id}")]
        public async Task<IActionResult> DeleteNotice(int id)
        {
            try
            {
                if (!await IsCallerHrOrAdmin())
                {
                    return Unauthorized(new { success = false, message = "You do not have permission to delete notices" });
                }

                var notice = await _noticeRepository.FindOneAsync(n => n.Id == id);
                if (notice == null)
                {
                    return NotFound(new { success = false, message = "Notice not found" });
                }

                if (!string.IsNullOrEmpty(notice.AttachmentUrl))
                {
                    var fileName = Path.GetFileName(notice.AttachmentUrl);
                    var fullPath = Path.Combine(_uploadFolderPath, fileName);
                    if (System.IO.File.Exists(fullPath))
                    {
                        System.IO.File.Delete(fullPath);
                    }
                }

                await _noticeRepository.DeleteAsync(notice);

                return Ok(new { success = true, message = "Notice deleted successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Failed to delete notice", error = ex.Message });
            }
        }

        [HttpPost("upload-attachment")]
        public async Task<IActionResult> UploadAttachment(IFormFile file)
        {
            try
            {
                if (!await IsCallerHrOrAdmin())
                {
                    return Unauthorized(new { success = false, message = "You do not have permission to upload notice attachments" });
                }

                if (file == null || file.Length == 0)
                {
                    return BadRequest(new { success = false, message = "No file uploaded" });
                }

                var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (!_allowedExtensions.Contains(extension))
                {
                    return BadRequest(new { success = false, message = $"Invalid file type: {extension}. Allowed: {string.Join(", ", _allowedExtensions)}" });
                }

                if (file.Length > 10 * 1024 * 1024)
                {
                    return BadRequest(new { success = false, message = "File exceeds the 10MB limit" });
                }

                var uniqueFileName = $"{Guid.NewGuid():N}{extension}";
                var filePath = Path.Combine(_uploadFolderPath, uniqueFileName);

                await using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                var isImage = new[] { ".jpg", ".jpeg", ".png" }.Contains(extension);

                return Ok(new
                {
                    success = true,
                    data = new
                    {
                        url = $"notices/{uniqueFileName}",
                        name = file.FileName,
                        type = isImage ? "image" : "document"
                    }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Attachment upload failed", error = ex.Message });
            }
        }
    }
}
