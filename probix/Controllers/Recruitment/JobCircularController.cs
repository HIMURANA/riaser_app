using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Recruitment;
using ProBix.Model.Recruitment;
using ProBix.Service;
using ProBix.Service.Access;
using System.Text.RegularExpressions;

namespace ProBix.Controllers.Recruitment
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class JobCircularController : ControllerBase
    {
        private const string ContentKey = "job_circular";

        private readonly AppDbContext _db;
        private readonly IMenuPermissionChecker _permissions;

        public JobCircularController(AppDbContext db, IMenuPermissionChecker permissions)
        {
            _db = db;
            _permissions = permissions;
        }

        private static long NowMs() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        private static IQueryable<JobCircularDto> Project(IQueryable<JobCircular> query) =>
            query.Select(x => new JobCircularDto
            {
                Id = x.Id,
                Code = x.Code,
                Title = x.Title,
                Slug = x.Slug,
                DepartmentId = x.DepartmentId,
                DepartmentName = x.Department != null ? x.Department.Name : null,
                BranchId = x.BranchId,
                BranchName = x.Branch != null ? x.Branch.Name : null,
                Location = x.Location,
                EmploymentType = x.EmploymentType,
                Vacancy = x.Vacancy,
                ExperienceMin = x.ExperienceMin,
                ExperienceMax = x.ExperienceMax,
                SalaryMin = x.SalaryMin,
                SalaryMax = x.SalaryMax,
                IsSalaryNegotiable = x.IsSalaryNegotiable,
                Education = x.Education,
                Skills = x.Skills,
                Description = x.Description,
                Responsibilities = x.Responsibilities,
                Requirements = x.Requirements,
                Benefits = x.Benefits,
                Deadline = x.Deadline,
                Status = x.Status,
                PublishedAt = x.PublishedAt,
                CandidateCount = x.Candidates.Count,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt
            });

        /// JC-{year}-{NNN}: next sequence for the current year. The unique index on Code backs this up
        /// if two HR users create a circular at the same instant (the loser gets a clear retry message).
        private async Task<string> GenerateCodeAsync()
        {
            var prefix = $"JC-{DateTime.Now.Year}-";
            var codes = await _db.JobCirculars
                .Where(x => x.Code.StartsWith(prefix))
                .Select(x => x.Code)
                .ToListAsync();

            var max = codes
                .Select(c => int.TryParse(c[prefix.Length..], out var n) ? n : 0)
                .DefaultIfEmpty(0)
                .Max();

            return $"{prefix}{max + 1:D3}";
        }

        private static string BuildSlug(string title, string code)
        {
            var baseSlug = Regex.Replace(title.ToLowerInvariant().Trim(), @"[^a-z0-9]+", "-").Trim('-');
            if (baseSlug.Length > 200) baseSlug = baseSlug[..200].Trim('-');
            // The code makes the slug unique even for identical titles, and stable if the title is edited later.
            return string.IsNullOrEmpty(baseSlug) ? code.ToLowerInvariant() : $"{baseSlug}-{code.ToLowerInvariant()}";
        }

        private static string? ValidateRequest(JobCircularRequest r)
        {
            if (string.IsNullOrWhiteSpace(r.Title)) return "Job title is required.";
            if (r.ExperienceMin.HasValue && r.ExperienceMax.HasValue && r.ExperienceMin > r.ExperienceMax)
                return "Minimum experience cannot be greater than maximum experience.";
            if (r.SalaryMin.HasValue && r.SalaryMax.HasValue && r.SalaryMin > r.SalaryMax)
                return "Minimum salary cannot be greater than maximum salary.";
            return null;
        }

        private static string? ValidatePublishable(JobCircular c)
        {
            if (string.IsNullOrWhiteSpace(c.Description)) return "Add a job description before publishing.";
            if (c.Vacancy < 1) return "Vacancy must be at least 1.";
            // Deadline is a date-only value stored as UTC midnight of that day, so the whole deadline day still counts.
            if (c.Deadline.HasValue && c.Deadline.Value + 86_400_000 <= NowMs()) return "The application deadline is already in the past. Set a future deadline first.";
            return null;
        }

        private static void Apply(JobCircular entity, JobCircularRequest r)
        {
            entity.Title = r.Title.Trim();
            entity.DepartmentId = r.DepartmentId;
            entity.BranchId = r.BranchId;
            entity.Location = r.Location?.Trim();
            entity.EmploymentType = r.EmploymentType;
            entity.Vacancy = r.Vacancy;
            entity.ExperienceMin = r.ExperienceMin;
            entity.ExperienceMax = r.ExperienceMax;
            entity.SalaryMin = r.SalaryMin;
            entity.SalaryMax = r.SalaryMax;
            entity.IsSalaryNegotiable = r.IsSalaryNegotiable;
            entity.Education = r.Education?.Trim();
            entity.Skills = r.Skills?.Trim();
            entity.Description = r.Description;
            entity.Responsibilities = r.Responsibilities;
            entity.Requirements = r.Requirements;
            entity.Benefits = r.Benefits;
            entity.Deadline = r.Deadline;
        }

        [HttpGet]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> GetAll()
        {
            try
            {
                if (!await _permissions.HasAsync(User, ContentKey, EPermissionType.Read))
                    return StatusCode(403, new { success = false, message = "You don't have permission to view job circulars." });

                var items = await Project(_db.JobCirculars.AsNoTracking())
                    .OrderByDescending(x => x.CreatedAt)
                    .ToListAsync();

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
                if (!await _permissions.HasAsync(User, ContentKey, EPermissionType.Read))
                    return StatusCode(403, new { success = false, message = "You don't have permission to view job circulars." });

                var item = await Project(_db.JobCirculars.AsNoTracking().Where(x => x.Id == id)).FirstOrDefaultAsync();
                if (item == null) return Ok(new { success = false, message = "Job circular not found!" });

                return Ok(new { success = true, data = item });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPut]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Add([FromBody] JobCircularRequest request)
        {
            try
            {
                if (!await _permissions.HasAsync(User, ContentKey, EPermissionType.Write))
                    return StatusCode(403, new { success = false, message = "You don't have permission to create job circulars." });

                if (!ModelState.IsValid) return Ok(new { success = false, message = "Invalid request data!" });

                var error = ValidateRequest(request);
                if (error != null) return Ok(new { success = false, message = error });

                var entity = new JobCircular();
                Apply(entity, request);
                entity.Code = await GenerateCodeAsync();
                entity.Slug = BuildSlug(entity.Title, entity.Code);
                entity.Status = EJobCircularStatus.Draft;

                _db.JobCirculars.Add(entity);
                try
                {
                    await _db.SaveChangesAsync();
                }
                catch (DbUpdateException)
                {
                    return Ok(new { success = false, message = "Another circular was created at the same time. Please try again." });
                }

                return Ok(new { success = true, data = new { id = entity.Id, code = entity.Code } });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpPatch]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Update([FromBody] JobCircularRequest request)
        {
            try
            {
                if (!await _permissions.HasAsync(User, ContentKey, EPermissionType.Write))
                    return StatusCode(403, new { success = false, message = "You don't have permission to edit job circulars." });

                if (!ModelState.IsValid || request.Id == null) return Ok(new { success = false, message = "Invalid request data!" });

                var error = ValidateRequest(request);
                if (error != null) return Ok(new { success = false, message = error });

                var entity = await _db.JobCirculars.FirstOrDefaultAsync(x => x.Id == request.Id);
                if (entity == null) return Ok(new { success = false, message = "Job circular not found!" });

                Apply(entity, request);

                // A live circular must stay publishable — otherwise editing could leave a published
                // post with no description or an already-expired deadline.
                if (entity.Status == EJobCircularStatus.Published)
                {
                    var publishError = ValidatePublishable(entity);
                    if (publishError != null) return Ok(new { success = false, message = publishError });
                }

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
        public async Task<IActionResult> SetStatus(int id, [FromBody] JobCircularStatusRequest request)
        {
            try
            {
                if (!await _permissions.HasAsync(User, ContentKey, EPermissionType.Write))
                    return StatusCode(403, new { success = false, message = "You don't have permission to change job circulars." });

                var entity = await _db.JobCirculars.FirstOrDefaultAsync(x => x.Id == id);
                if (entity == null) return Ok(new { success = false, message = "Job circular not found!" });

                if (request.Status == EJobCircularStatus.Published)
                {
                    var error = ValidatePublishable(entity);
                    if (error != null) return Ok(new { success = false, message = error });
                    entity.PublishedAt ??= NowMs();
                }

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
                if (!await _permissions.HasAsync(User, ContentKey, EPermissionType.Delete))
                    return StatusCode(403, new { success = false, message = "You don't have permission to delete job circulars." });

                var entity = await _db.JobCirculars.FirstOrDefaultAsync(x => x.Id == id);
                if (entity == null) return Ok(new { success = false, message = "Job circular not found!" });

                if (await _db.Candidates.AnyAsync(c => c.JobCircularId == id))
                    return Ok(new { success = false, message = "This circular has candidates. Close it instead of deleting it, or remove its candidates first." });

                _db.JobCirculars.Remove(entity);
                await _db.SaveChangesAsync();
                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }
    }
}
