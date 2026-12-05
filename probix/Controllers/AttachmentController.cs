
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualBasic.FileIO;
using ProBix.Entity.Product;
using ProBix.Model;
using ProBix.Model.Product;
using ProBix.Repository;
using System.Security.Claims;

using ProBix.Service;
using ProBix.Service.Access;

namespace Probix.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AttachmentController : ControllerBase
    {
        private string[] allowedExtensions = new[] { ".jpg", ".png", ".jpeg", ".pdf", ".doc", ".docx" };
        private long maxFileSize = 5 * 1024 * 1024; // 5 MB
        private readonly string _folderPath;

        private readonly IWebHostEnvironment _environment;

        private readonly IRepository<ProductImageVideo> _productImageVideoRepository;
        private readonly IRepository<ProductOnboardActivity> _productOnboardActivityRepository;
        private readonly ProBix.Service.Media.IMediaWorkflowService _mediaWorkflow;
        public AttachmentController(IWebHostEnvironment environment,
            IRepository<ProductImageVideo> productImageVideoRepository,
            IRepository<ProductOnboardActivity> productOnboardActivityRepository,
            ProBix.Service.Media.IMediaWorkflowService mediaWorkflow)
        {
            _environment = environment;
            _folderPath = Path.Combine(_environment.ContentRootPath, "uploads");

            _productImageVideoRepository = productImageVideoRepository;
            _productOnboardActivityRepository = productOnboardActivityRepository;
            _mediaWorkflow = mediaWorkflow;

            // Ensure the folder exists when the controller is initialized
            if (!Directory.Exists(_folderPath))
            {
                Directory.CreateDirectory(_folderPath);
            }
        }

        [HttpPost("fake-upload")]
        [SelfService("generic file upload / download used by many forms")]
        public async Task<IActionResult> FakeUpload()
        {
            return Ok(new
            {
                success = true,

            });
        }


        [HttpPost("upload")]
        [Authorize]
        [SelfService("generic file upload / download used by many forms")]
        public async Task<IActionResult> UploadFile([FromForm] FileUploadRequest fileUploadRequest)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var usereRoleId = User.Claims.FirstOrDefault(c => c.Type == "user_role_id")?.Value;

            if (usereRoleId == null || userId == null)
            {
                return Unauthorized(new { success = false, message = "Unauthorized User" });
            }

            if (fileUploadRequest.Files == null || fileUploadRequest.Files.Length == 0)
                return BadRequest(new { success = false, message = "No file uploaded." });

            var savedFilePaths = new List<string>();

            try
            {
                await _productImageVideoRepository.ExecuteInTransactionAsync(async () =>
                {
                    var exitingFiles = await _productImageVideoRepository.FindAsync(p => p.PropertyId == fileUploadRequest.PropertyId && p.MediaType == fileUploadRequest.FileType);

                    if (exitingFiles.Count() > 0)
                    {
                        await _productImageVideoRepository.DeleteManyAsync(exitingFiles);

                        foreach (var file in exitingFiles)
                        {
                            string filePath = Path.Combine(_folderPath, $"{file.Url}");

                            if (System.IO.File.Exists(filePath))
                            {
                                System.IO.File.Delete(filePath);
                            }
                        }
                    }
                    else
                    {
                        if (fileUploadRequest.FileType == FileType.MouFile)
                        {
                            var activity = new ProductOnboardActivity()
                            {
                                ProductId = fileUploadRequest.PropertyId,
                                Status = ProductOnboardStatus.MouDone,
                            };

                            var activityResponse = await _productOnboardActivityRepository.AddAsync(activity);

                            if (activityResponse == null) throw new Exception("Activity Add failed!");
                        }
                    }
                    foreach (var file in fileUploadRequest.Files)
                    {
                        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
                        if (!allowedExtensions.Contains(extension))
                            throw new InvalidOperationException($"Invalid file type: {extension}. Only .jpg, .jpeg, .png are allowed.");

                        if (file.Length > maxFileSize)
                            throw new InvalidOperationException($"File '{file.FileName}' exceeds the 5MB limit.");

                        // Ensure upload directory exists
                        if (!Directory.Exists(_folderPath))
                            Directory.CreateDirectory(_folderPath);

                        var uniqueFileName = $"{Guid.NewGuid():N}{extension}";
                        var filePath = Path.Combine(_folderPath, uniqueFileName);

                        // Save file to disk
                        await using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await file.CopyToAsync(stream);
                        }

                        savedFilePaths.Add(filePath);

                        // Relative file URL
                        var fileUrl = uniqueFileName;

                        var entity = new ProductImageVideo
                        {
                            PropertyId = fileUploadRequest.PropertyId,
                            MediaType = fileUploadRequest.FileType,
                            Url = fileUrl,
                            Sort = fileUploadRequest.Sort
                        };

                        // Add entity (no SaveChangesAsync inside AddAsync)
                        await _productImageVideoRepository.AddAsync(entity);
                    }

                    // After all adds, call SaveChanges once
                    await _productImageVideoRepository.SaveChangesAsync();
                });

                return Ok(new
                {
                    success = true,
                    message = "Files uploaded and saved successfully.",
                });
            }
            catch (Exception ex)
            {
                // Cleanup: delete saved files from disk
                foreach (var path in savedFilePaths)
                {
                    if (System.IO.File.Exists(path))
                        System.IO.File.Delete(path);
                }

                return StatusCode(500, new { success = false, message = $"Upload failed and rolled back: {ex.Message}" });
            }
        }


        [HttpPost("upload/ImageVideo")]
        [Authorize]
        [SelfService("generic file upload / download used by many forms")]
        public async Task<IActionResult> UploadImageVideo([FromForm] ImageVideoUploadRequest request)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var userRoleId = User.Claims.FirstOrDefault(c => c.Type == "user_role_id")?.Value;

            if (userRoleId == null || userId == null)
                return Unauthorized(new { success = false, message = "Unauthorized User" });

            // ── Pre-validate all files BEFORE touching DB or disk ─────────────────
            foreach (var file in request.Files)
            {
                var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (!allowedExtensions.Contains(ext))
                    return BadRequest(new { success = false, message = $"Invalid file type: {ext}" });
                if (file.Length > maxFileSize)
                    return BadRequest(new { success = false, message = $"File '{file.FileName}' exceeds the 5 MB limit." });
            }

            if (request.Files.Length > 0 && request.FileTypes.Length != request.Files.Length)
                return BadRequest(new { success = false, message = "FileTypes count mismatch with Files." });

            var newFilePaths = new List<string>(); // cleanup on DB failure
            var oldFilePaths = new List<string>(); // deleted AFTER DB commit

            try
            {
                // ── Save new files to disk BEFORE DB transaction ───────────────────
                // If DB fails we just delete the new files; old files are never touched yet.
                if (!Directory.Exists(_folderPath))
                    Directory.CreateDirectory(_folderPath);

                var newFileNames = new List<string>();

                foreach (var file in request.Files)
                {
                    var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                    var guid = $"{Guid.NewGuid():N}{ext}";
                    var path = Path.Combine(_folderPath, guid);

                    await using var stream = new FileStream(path, FileMode.Create);
                    await file.CopyToAsync(stream);

                    newFilePaths.Add(path);
                    newFileNames.Add(guid);
                }

                // ── DB transaction ─────────────────────────────────────────────────
                await _productImageVideoRepository.ExecuteInTransactionAsync(async () =>
                {
                    // Load ALL existing media for this property
                    var allExisting = (await _productImageVideoRepository.FindAsync(p =>
                        p.PropertyId == request.PropertyId &&
                        (p.MediaType == FileType.Thumbnail ||
                         p.MediaType == FileType.FloorPlan ||
                         p.MediaType == FileType.Image ||
                         p.MediaType == FileType.Video))).ToList();

                    bool isFirstUpload = !allExisting.Any();

                    // ── Build the set of filenames that must be KEPT ──────────────
                    var keepFilenames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                    // FIX: use index-based Any() — standard LINQ Any(Func<T,bool>) has no index
                    bool hasNewThumbnail = Enumerable.Range(0, request.Files.Length)
                        .Any(i => request.FileTypes[i] == FileType.Thumbnail);

                    bool hasNewFloorPlan = Enumerable.Range(0, request.Files.Length)
                        .Any(i => request.FileTypes[i] == FileType.FloorPlan);

                    // Keep existing thumbnail if no new one was uploaded
                    if (!hasNewThumbnail && !string.IsNullOrWhiteSpace(request.ExistingThumbnail))
                        keepFilenames.Add(request.ExistingThumbnail);

                    // Keep existing floor plan if no new one was uploaded
                    if (!hasNewFloorPlan && !string.IsNullOrWhiteSpace(request.ExistingFloorPlan))
                        keepFilenames.Add(request.ExistingFloorPlan);

                    // Keep only the images the frontend explicitly listed
                    // (omitted = user removed it → will be deleted)
                    foreach (var fn in request.ExistingImages)
                        keepFilenames.Add(fn);

                    // ── Delete records NOT in keepFilenames ───────────────────────
                    var toDelete = allExisting
                        .Where(f => f.MediaType != FileType.Video && !keepFilenames.Contains(f.Url))
                        .ToList();

                    // Always replace all video URL records (they are plain strings, not files)
                    toDelete.AddRange(allExisting.Where(f => f.MediaType == FileType.Video));

                    if (toDelete.Any())
                    {
                        await _productImageVideoRepository.DeleteManyAsync(toDelete);

                        // Collect old disk paths — deleted AFTER commit (step below)
                        foreach (var f in toDelete.Where(f => f.MediaType != FileType.Video))
                        {
                            var diskPath = Path.Combine(_folderPath, f.Url);
                            if (System.IO.File.Exists(diskPath))
                                oldFilePaths.Add(diskPath);
                        }
                    }

                    // ── Insert new file records ───────────────────────────────────
                    for (int i = 0; i < request.Files.Length; i++)
                    {
                        await _productImageVideoRepository.AddAsync(new ProductImageVideo
                        {
                            PropertyId = request.PropertyId,
                            MediaType = request.FileTypes[i],
                            Url = newFileNames[i],
                            Sort = request.Sorts.ElementAtOrDefault(i)
                        });
                    }

                    // ── Insert video URL records ──────────────────────────────────
                    var videoUrls = new[] { request.vedioUrl1, request.vedioUrl2, request.vedioUrl3 }
                        .Select((url, idx) => (url, sort: idx + 1))
                        .Where(v => !string.IsNullOrWhiteSpace(v.url))
                        .ToList();

                    foreach (var v in videoUrls)
                    {
                        await _productImageVideoRepository.AddAsync(new ProductImageVideo
                        {
                            PropertyId = request.PropertyId,
                            MediaType = FileType.Video,
                            Url = v.url!,
                            Sort = v.sort
                        });
                    }

                    // ── Add VisualDone activity only on the very first upload ─────
                    if (isFirstUpload)
                    {
                        var activity = new ProductOnboardActivity
                        {
                            ProductId = request.PropertyId,
                            Status = ProductOnboardStatus.VisualDone,
                        };
                        var result = await _productOnboardActivityRepository.AddAsync(activity);
                        if (result == null) throw new Exception("VisualDone activity insert failed.");
                    }

                    await _productImageVideoRepository.SaveChangesAsync();
                });

                // DB committed → now safe to delete old physical files
                foreach (var path in oldFilePaths)
                {
                    try { System.IO.File.Delete(path); }
                    catch { /* non-fatal: file will be an orphan, log if needed */ }
                }

                // Media workflow: finishing the upload after editing moves the shoot request on. Must never fail the upload.
                try { await _mediaWorkflow.OnMediaUploadedAsync(request.PropertyId); } catch { /* workflow hook is best-effort */ }

                return Ok(new { success = true, message = "Files uploaded successfully." });
            }
            catch (Exception ex)
            {
                // DB rolled back → delete any new files we wrote to disk in step 1
                foreach (var path in newFilePaths)
                {
                    try { System.IO.File.Delete(path); } catch { }
                }

                return StatusCode(500, new { success = false, message = $"Upload failed: {ex.Message}" });
            }
        }


        [HttpGet("Download/{fileName}")]
        [Authorize]
        [SelfService("generic file upload / download used by many forms")]
        public IActionResult DownloadFile(string fileName)
        {

            var BusinessId = User.Claims.FirstOrDefault(c => c.Type == "business_id")?.Value;

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (BusinessId == null || userId == null)
            {
                return Unauthorized(new { success = false, message = "Unauthorized User" });
            }

            string filePath = Path.Combine(_folderPath, $"{fileName}");

            if (!System.IO.File.Exists(filePath))
            {
                return NotFound("File not found.");
            }

            try
            {
                // Read the file's binary content and return it as a byte array
                byte[] fileBytes = System.IO.File.ReadAllBytes(filePath);
                string file = Path.GetFileName(filePath); // Get the actual file name with the extension
                return File(fileBytes, "application/octet-stream", file);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpDelete("Delete/{fileName}")]
        [Authorize]
        [RequirePermission(AccessKeys.MasterData, EPermissionType.Delete)] // was open to anyone; deleting files by name is an admin action
        public IActionResult DeleteFile(string fileName)
        {
            var BusinessId = User.Claims.FirstOrDefault(c => c.Type == "business_id")?.Value;

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (BusinessId == null || userId == null)
            {
                return Unauthorized(new { success = false, message = "Unauthorized User" });
            }

            string filePath = Path.Combine(_folderPath, $"{fileName}");

            if (!System.IO.File.Exists(filePath))
            {
                return NotFound("File not found.");
            }

            try
            {
                // Delete the file
                System.IO.File.Delete(filePath);
                return Ok(new { success = true, message = "File deleted successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

    }
}
