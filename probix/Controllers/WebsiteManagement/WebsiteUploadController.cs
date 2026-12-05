using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using ProBix.Service;
using ProBix.Service.Access;

namespace ProBix.Controllers.WebsiteManagement
{
    [Route("api/website-upload")]
    [ApiController]
    [Authorize]
    [RequirePermission(AccessKeys.WebsiteUpload, EPermissionType.Write)]
    public class WebsiteUploadController : ControllerBase
    {
        private readonly IWebHostEnvironment _environment;
        private readonly string _uploadFolderPath;
        private readonly string[] _allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp", ".gif", ".mp4", ".pdf" };
        private const long MaxFileSize = 10 * 1024 * 1024;

        public WebsiteUploadController(IWebHostEnvironment environment)
        {
            _environment = environment;
            _uploadFolderPath = Path.Combine(_environment.ContentRootPath, "uploads", "website");

            if (!Directory.Exists(_uploadFolderPath))
            {
                Directory.CreateDirectory(_uploadFolderPath);
            }
        }

        [HttpPost()]
        public async Task<IActionResult> Upload(IFormFile file)
        {
            try
            {
                if (file == null || file.Length == 0)
                    return BadRequest(new { success = false, message = "No file uploaded" });

                var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (!_allowedExtensions.Contains(extension))
                    return BadRequest(new { success = false, message = $"Invalid file type: {extension}. Allowed: {string.Join(", ", _allowedExtensions)}" });

                if (file.Length > MaxFileSize)
                    return BadRequest(new { success = false, message = "File exceeds the 10MB limit" });

                var uniqueFileName = $"{Guid.NewGuid():N}{extension}";
                var filePath = Path.Combine(_uploadFolderPath, uniqueFileName);

                await using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                var isVideo = extension == ".mp4";

                return Ok(new
                {
                    success = true,
                    data = new
                    {
                        url = $"website/{uniqueFileName}",
                        name = file.FileName,
                        type = isVideo ? "video" : "image"
                    }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Upload failed", error = ex.Message });
            }
        }

        [HttpDelete("{fileName}")]
        public IActionResult Delete(string fileName)
        {
            try
            {
                var safeFileName = Path.GetFileName(fileName);
                var filePath = Path.Combine(_uploadFolderPath, safeFileName);
                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                }
                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Delete failed", error = ex.Message });
            }
        }
    }
}
