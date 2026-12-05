using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Recruitment;
using ProBix.Model.Recruitment;
using ProBix.Service;
using ProBix.Service.Access;
using ProBix.Service.Recruitment;
using System.Text.RegularExpressions;

namespace ProBix.Controllers.Recruitment
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class CandidateController : ControllerBase
    {
        private const string ContentKey = "candidates";
        private static readonly Regex StoredNamePattern = new(@"^[0-9a-f]{32}\.(pdf|docx|png|jpg|jpeg)$", RegexOptions.Compiled);

        private readonly AppDbContext _db;
        private readonly IMenuPermissionChecker _permissions;
        private readonly ICvStorageService _storage;
        private readonly ICvParserService _parser;
        private readonly ICandidateIntakeService _intake;

        public CandidateController(AppDbContext db, IMenuPermissionChecker permissions, ICvStorageService storage, ICvParserService parser, ICandidateIntakeService intake)
        {
            _db = db;
            _permissions = permissions;
            _storage = storage;
            _parser = parser;
            _intake = intake;
        }

        private IActionResult Forbidden(string action) => StatusCode(403, new { success = false, message = $"You don't have permission to {action}." });

        private static IQueryable<CandidateDto> Project(IQueryable<Candidate> query) =>
            query.Select(c => new CandidateDto
            {
                Id = c.Id,
                JobCircularId = c.JobCircularId,
                JobCircularCode = c.JobCircular != null ? c.JobCircular.Code : null,
                JobCircularTitle = c.JobCircular != null ? c.JobCircular.Title : null,
                Name = c.Name,
                Email = c.Email,
                Phone = c.Phone,
                Source = c.Source,
                HasCv = c.CvFile != null,
                CvOriginalName = c.CvOriginalName,
                CurrentCompany = c.CurrentCompany,
                CurrentPosition = c.CurrentPosition,
                ExperienceYears = c.ExperienceYears,
                CurrentSalary = c.CurrentSalary,
                ExpectedSalary = c.ExpectedSalary,
                Education = c.Education,
                Skills = c.Skills,
                Address = c.Address,
                Summary = c.Summary,
                CoverLetter = c.CoverLetter,
                Notes = c.Notes,
                Status = c.Status,
                AiStatus = c.AiStatus,
                UserId = c.UserId,
                CreatedAt = c.CreatedAt,
                UpdatedAt = c.UpdatedAt
            });

        private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

        private static void Apply(Candidate c, CandidateRequest r)
        {
            c.JobCircularId = r.JobCircularId;
            c.Name = r.Name.Trim();
            c.Email = CandidateIntakeService.NormalizeEmail(r.Email);
            c.Phone = Clean(r.Phone);
            c.PhoneKey = CandidateIntakeService.PhoneKey(c.Phone);
            c.CurrentCompany = Clean(r.CurrentCompany);
            c.CurrentPosition = Clean(r.CurrentPosition);
            c.ExperienceYears = r.ExperienceYears;
            c.CurrentSalary = r.CurrentSalary;
            c.ExpectedSalary = r.ExpectedSalary;
            c.Education = Clean(r.Education);
            c.Skills = Clean(r.Skills);
            c.Address = Clean(r.Address);
            c.Summary = Clean(r.Summary);
            c.CoverLetter = Clean(r.CoverLetter);
            c.Notes = Clean(r.Notes);
        }

        private async Task<string?> ValidateAsync(CandidateRequest r)
        {
            if (string.IsNullOrWhiteSpace(r.Name)) return "Candidate name is required.";
            if (!string.IsNullOrWhiteSpace(r.Email) && CandidateIntakeService.NormalizeEmail(r.Email) == null) return "The email address is not valid.";
            if (string.IsNullOrWhiteSpace(r.Email) && CandidateIntakeService.PhoneKey(r.Phone) == null) return "Enter a valid email or phone number so the candidate can be contacted.";
            if (r.JobCircularId.HasValue && !await _db.JobCirculars.AnyAsync(j => j.Id == r.JobCircularId))
                return "The selected job circular no longer exists.";
            return null;
        }

        [HttpGet]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> GetAll([FromQuery(Name = "job_circular_id")] int? jobCircularId)
        {
            try
            {
                if (!await _permissions.HasAsync(User, ContentKey, EPermissionType.Read)) return Forbidden("view candidates");

                var query = _db.Candidates.AsNoTracking();
                if (jobCircularId.HasValue) query = query.Where(c => c.JobCircularId == jobCircularId);

                var items = await Project(query).OrderByDescending(c => c.CreatedAt).ToListAsync();
                return Ok(new { success = true, data = items });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpGet("{id:int}")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> GetById(int id)
        {
            try
            {
                if (!await _permissions.HasAsync(User, ContentKey, EPermissionType.Read)) return Forbidden("view candidates");

                var item = await Project(_db.Candidates.AsNoTracking().Where(c => c.Id == id)).FirstOrDefaultAsync();
                return item == null ? Ok(new { success = false, message = "Candidate not found!" }) : Ok(new { success = true, data = item });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// Manual add. If a CV was uploaded first (POST cv/extract) its stored name arrives in cv_file.
        [HttpPut]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Add([FromBody] CandidateRequest request)
        {
            try
            {
                if (!await _permissions.HasAsync(User, ContentKey, EPermissionType.Write)) return Forbidden("add candidates");
                if (!ModelState.IsValid) return Ok(new { success = false, message = "Invalid request data!" });

                var error = await ValidateAsync(request);
                if (error != null) return Ok(new { success = false, message = error });

                var duplicate = await _intake.FindDuplicateAsync(request.JobCircularId, request.Email, request.Phone);
                if (duplicate != null)
                    return Ok(new { success = false, duplicate_id = duplicate.Id, message = $"{duplicate.Name} has already applied for this position." });

                var entity = new Candidate { Source = ECandidateSource.Manual, Status = ECandidateStatus.Applied };
                Apply(entity, request);

                if (!string.IsNullOrEmpty(request.CvFile))
                {
                    // Only accept a name we generated, that exists, and that no other candidate already owns.
                    if (!StoredNamePattern.IsMatch(request.CvFile) || await _storage.ReadAsync(request.CvFile) == null)
                        return Ok(new { success = false, message = "The uploaded CV could not be found. Please upload it again." });
                    if (await _db.Candidates.AnyAsync(c => c.CvFile == request.CvFile))
                        return Ok(new { success = false, message = "This CV is already attached to another candidate." });

                    entity.CvFile = request.CvFile;
                    entity.CvOriginalName = Clean(request.CvOriginalName);
                    entity.AiStatus = request.AiStatus ?? EAiParseStatus.NotRun;
                }

                _db.Candidates.Add(entity);
                await _db.SaveChangesAsync();
                return Ok(new { success = true, data = new { id = entity.Id } });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPatch]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Update([FromBody] CandidateRequest request)
        {
            try
            {
                if (!await _permissions.HasAsync(User, ContentKey, EPermissionType.Write)) return Forbidden("edit candidates");
                if (!ModelState.IsValid || request.Id == null) return Ok(new { success = false, message = "Invalid request data!" });

                var entity = await _db.Candidates.FirstOrDefaultAsync(c => c.Id == request.Id);
                if (entity == null) return Ok(new { success = false, message = "Candidate not found!" });

                var error = await ValidateAsync(request);
                if (error != null) return Ok(new { success = false, message = error });

                var duplicate = await _intake.FindDuplicateAsync(request.JobCircularId, request.Email, request.Phone, entity.Id);
                if (duplicate != null)
                    return Ok(new { success = false, duplicate_id = duplicate.Id, message = $"{duplicate.Name} has already applied for this position." });

                Apply(entity, request);
                await _db.SaveChangesAsync();
                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPatch("{id:int}/status")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> SetStatus(int id, [FromBody] CandidateStatusRequest request)
        {
            try
            {
                if (!await _permissions.HasAsync(User, ContentKey, EPermissionType.Write)) return Forbidden("change candidates");

                var entity = await _db.Candidates.FirstOrDefaultAsync(c => c.Id == id);
                if (entity == null) return Ok(new { success = false, message = "Candidate not found!" });

                entity.Status = request.Status;
                await _db.SaveChangesAsync();
                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpDelete("{id:int}")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                if (!await _permissions.HasAsync(User, ContentKey, EPermissionType.Delete)) return Forbidden("delete candidates");

                var entity = await _db.Candidates.FirstOrDefaultAsync(c => c.Id == id);
                if (entity == null) return Ok(new { success = false, message = "Candidate not found!" });

                var cvFile = entity.CvFile;
                _db.Candidates.Remove(entity);
                await _db.SaveChangesAsync();
                _storage.Delete(cvFile);
                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// Step 1 of "add with CV": store the file and read it with AI so the form can be pre-filled.
        /// Nothing is saved as a candidate yet — the browser reviews/edits, then calls PUT.
        [HttpPost("cv/extract")]
        [RequestSizeLimit(CvStorageService.MaxBytes + 1024 * 1024)]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> ExtractCv(IFormFile file)
        {
            try
            {
                if (!await _permissions.HasAsync(User, ContentKey, EPermissionType.Write)) return Forbidden("add candidates");
                if (file == null || file.Length == 0) return Ok(new { success = false, message = "Choose a CV file first." });

                using var ms = new MemoryStream();
                await file.CopyToAsync(ms);
                var bytes = ms.ToArray();

                var (cv, error) = await _storage.SaveAsync(bytes, file.FileName);
                if (cv == null) return Ok(new { success = false, message = error });

                CvExtraction? data = null;
                string? parseError = null;
                var aiStatus = EAiParseStatus.NotRun;
                if (_parser.IsConfigured)
                {
                    (data, parseError) = await _parser.ExtractAsync(bytes, cv.Extension);
                    aiStatus = data != null ? EAiParseStatus.Parsed : EAiParseStatus.Failed;
                }
                else
                {
                    parseError = "AI CV reading is not configured. Fill the details manually.";
                }

                return Ok(new
                {
                    success = true,
                    data = new
                    {
                        cv_file = cv.FileName,
                        cv_original_name = cv.OriginalName,
                        ai_status = aiStatus,
                        ai_message = parseError,
                        extracted = data == null ? null : new
                        {
                            name = data.Name,
                            email = data.Email,
                            phone = data.Phone,
                            current_company = data.CurrentCompany,
                            current_position = data.CurrentPosition,
                            experience_years = data.ExperienceYears,
                            current_salary = data.CurrentSalary,
                            expected_salary = data.ExpectedSalary,
                            education = data.Education,
                            skills = data.Skills,
                            address = data.Address,
                            summary = data.Summary
                        }
                    }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// Replace (or add) the CV of an existing candidate; optionally fill empty profile fields from it.
        [HttpPost("{id:int}/cv")]
        [RequestSizeLimit(CvStorageService.MaxBytes + 1024 * 1024)]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> UploadCv(int id, IFormFile file, [FromQuery] bool parse = true)
        {
            try
            {
                if (!await _permissions.HasAsync(User, ContentKey, EPermissionType.Write)) return Forbidden("edit candidates");
                var entity = await _db.Candidates.FirstOrDefaultAsync(c => c.Id == id);
                if (entity == null) return Ok(new { success = false, message = "Candidate not found!" });
                if (file == null || file.Length == 0) return Ok(new { success = false, message = "Choose a CV file first." });

                using var ms = new MemoryStream();
                await file.CopyToAsync(ms);
                var bytes = ms.ToArray();

                var (cv, error) = await _storage.SaveAsync(bytes, file.FileName);
                if (cv == null) return Ok(new { success = false, message = error });

                var oldFile = entity.CvFile;
                entity.CvFile = cv.FileName;
                entity.CvOriginalName = cv.OriginalName;

                string? aiMessage = null;
                if (parse && _parser.IsConfigured)
                {
                    var (data, parseError) = await _parser.ExtractAsync(bytes, cv.Extension);
                    if (data != null)
                    {
                        CandidateIntakeService.FillEmpty(entity, data);
                        entity.AiStatus = EAiParseStatus.Parsed;
                    }
                    else
                    {
                        entity.AiStatus = EAiParseStatus.Failed;
                        aiMessage = parseError;
                    }
                }

                await _db.SaveChangesAsync();
                _storage.Delete(oldFile);
                return Ok(new { success = true, ai_message = aiMessage });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// Re-run AI on the stored CV (e.g. the first attempt failed). Only fills fields that are still empty.
        [HttpPost("{id:int}/reparse")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Reparse(int id)
        {
            try
            {
                if (!await _permissions.HasAsync(User, ContentKey, EPermissionType.Write)) return Forbidden("edit candidates");
                if (!_parser.IsConfigured) return Ok(new { success = false, message = "AI CV reading is not configured." });

                var entity = await _db.Candidates.FirstOrDefaultAsync(c => c.Id == id);
                if (entity == null) return Ok(new { success = false, message = "Candidate not found!" });
                if (entity.CvFile == null) return Ok(new { success = false, message = "This candidate has no CV to read." });

                var bytes = await _storage.ReadAsync(entity.CvFile);
                if (bytes == null) return Ok(new { success = false, message = "The CV file is missing from storage." });

                var (data, error) = await _parser.ExtractAsync(bytes, Path.GetExtension(entity.CvFile));
                if (data == null)
                {
                    entity.AiStatus = EAiParseStatus.Failed;
                    await _db.SaveChangesAsync();
                    return Ok(new { success = false, message = error });
                }

                CandidateIntakeService.FillEmpty(entity, data);
                entity.AiStatus = EAiParseStatus.Parsed;
                await _db.SaveChangesAsync();
                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// Permission-checked CV download (the file is never reachable through a public URL).
        [HttpGet("{id:int}/cv")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> DownloadCv(int id)
        {
            try
            {
                if (!await _permissions.HasAsync(User, ContentKey, EPermissionType.Read)) return Forbidden("view candidates");

                var info = await _db.Candidates.AsNoTracking().Where(c => c.Id == id).Select(c => new { c.CvFile, c.CvOriginalName }).FirstOrDefaultAsync();
                if (info?.CvFile == null) return NotFound(new { success = false, message = "No CV on file." });

                var bytes = await _storage.ReadAsync(info.CvFile);
                if (bytes == null) return NotFound(new { success = false, message = "The CV file is missing from storage." });

                var ext = Path.GetExtension(info.CvFile);
                Response.Headers["X-Content-Type-Options"] = "nosniff";
                return File(bytes, ICvStorageService.ContentTypeFor(ext), info.CvOriginalName ?? info.CvFile);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }
    }
}
