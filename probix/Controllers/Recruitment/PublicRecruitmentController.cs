using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Recruitment;
using ProBix.Service.Recruitment;

namespace ProBix.Controllers.Recruitment
{
    /// Anonymous endpoints for the public careers website: browse open circulars and apply.
    /// An application lands in the same candidate list HR works from (source = Website).
    [Route("api/public/recruitment")]
    [ApiController]
    [AllowAnonymous]
    public class PublicRecruitmentController : ControllerBase
    {
        private const long DayMs = 86_400_000;

        private readonly AppDbContext _db;
        private readonly ICandidateIntakeService _intake;

        public PublicRecruitmentController(AppDbContext db, ICandidateIntakeService intake)
        {
            _db = db;
            _intake = intake;
        }

        /// Open = published and its deadline day (stored as UTC midnight) hasn't fully passed.
        private IQueryable<JobCircular> OpenCirculars()
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            return _db.JobCirculars.AsNoTracking()
                .Where(j => j.Status == EJobCircularStatus.Published && (j.Deadline == null || j.Deadline + DayMs > now));
        }

        private static object Shape(JobCircular j) => new
        {
            slug = j.Slug,
            code = j.Code,
            title = j.Title,
            department = j.Department != null ? j.Department.Name : null,
            branch = j.Branch != null ? j.Branch.Name : null,
            location = j.Location,
            employment_type = j.EmploymentType.ToString(),
            vacancy = j.Vacancy,
            experience_min = j.ExperienceMin,
            experience_max = j.ExperienceMax,
            salary_min = j.SalaryMin,
            salary_max = j.SalaryMax,
            is_salary_negotiable = j.IsSalaryNegotiable,
            education = j.Education,
            skills = j.Skills,
            description = j.Description,
            responsibilities = j.Responsibilities,
            requirements = j.Requirements,
            benefits = j.Benefits,
            deadline = j.Deadline,
            published_at = j.PublishedAt
        };

        [HttpGet("jobs")]
        public async Task<IActionResult> GetJobs()
        {
            var jobs = await OpenCirculars().Include(j => j.Department).Include(j => j.Branch)
                .OrderByDescending(j => j.PublishedAt).ToListAsync();
            return Ok(new { success = true, data = jobs.Select(Shape) });
        }

        [HttpGet("jobs/{slug}")]
        public async Task<IActionResult> GetJob(string slug)
        {
            var job = await OpenCirculars().Include(j => j.Department).Include(j => j.Branch).FirstOrDefaultAsync(j => j.Slug == slug);
            return job == null ? NotFound(new { success = false, message = "This position is no longer open." }) : Ok(new { success = true, data = Shape(job) });
        }

        public class ApplyForm
        {
            public string? Name { get; set; }
            public string? Email { get; set; }
            public string? Phone { get; set; }
            public string? CoverLetter { get; set; }
            /// Honeypot: hidden in the form, so humans leave it empty and simple bots fill it.
            public string? Website { get; set; }
            public IFormFile? File { get; set; }
        }

        [HttpPost("jobs/{slug}/apply")]
        [EnableRateLimiting("public-apply")]
        [RequestSizeLimit(CvStorageService.MaxBytes + 1024 * 1024)]
        public async Task<IActionResult> Apply(string slug, [FromForm] ApplyForm form)
        {
            try
            {
                // Pretend success to bots so they don't retry or probe.
                if (!string.IsNullOrEmpty(form.Website)) return Ok(new { success = true, message = "Application received." });

                var job = await OpenCirculars().FirstOrDefaultAsync(j => j.Slug == slug);
                if (job == null) return Ok(new { success = false, message = "Sorry, this position is no longer accepting applications." });

                if (string.IsNullOrWhiteSpace(form.Name)) return Ok(new { success = false, message = "Please enter your name." });
                if (CandidateIntakeService.NormalizeEmail(form.Email) == null) return Ok(new { success = false, message = "Please enter a valid email address." });
                if (form.File == null || form.File.Length == 0) return Ok(new { success = false, message = "Please attach your CV." });

                using var ms = new MemoryStream();
                await form.File.CopyToAsync(ms);

                var result = await _intake.IngestAsync(new IntakeRequest
                {
                    JobCircularId = job.Id,
                    Name = form.Name,
                    Email = form.Email,
                    Phone = form.Phone,
                    CoverLetter = form.CoverLetter is { Length: > 5000 } ? form.CoverLetter[..5000] : form.CoverLetter,
                    Source = ECandidateSource.Website,
                    CvBytes = ms.ToArray(),
                    CvFileName = form.File.FileName
                });

                if (result.Created) return Ok(new { success = true, message = "Application received. Thank you for applying!" });
                if (result.DuplicateOfId != null) return Ok(new { success = false, message = "You have already applied for this position." });
                return Ok(new { success = false, message = result.Message ?? "Could not submit your application." });
            }
            catch (Exception)
            {
                return StatusCode(500, new { success = false, message = "Something went wrong. Please try again." });
            }
        }
    }
}
