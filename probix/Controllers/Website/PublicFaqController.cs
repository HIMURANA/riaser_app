using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;

namespace ProBix.Controllers.Website
{
    /// Public FAQs for the new website. The admin chooses, per FAQ, which pages show it (`pages`: "home", "properties"),
    /// the order (`serial_no`) and whether it is active. Answers may contain tokens ({heading}, {count}, {min}, {max}, {areas})
    /// that the listing page fills with live numbers.
    [Route("api/public/faqs")]
    [ApiController]
    [AllowAnonymous]
    public class PublicFaqController : ControllerBase
    {
        private static readonly string[] Pages = { "home", "properties", "loan", "guides", "home-loan", "interior", "land" };
        private readonly AppDbContext _db;

        public PublicFaqController(AppDbContext db) => _db = db;

        [HttpGet]
        [EnableRateLimiting("public-read")]
        public async Task<IActionResult> Get([FromQuery] string? page)
        {
            var key = (page ?? "").Trim().ToLowerInvariant();
            if (!Pages.Contains(key)) return BadRequest(new { success = false, message = "Unknown page." });

            var rows = await _db.Faqs.AsNoTracking().Where(f => f.Status && f.Pages != null).OrderBy(f => f.SerialNo).ThenBy(f => f.Id).ToListAsync();
            var items = rows
                .Where(f => f.Pages!.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Contains(key))
                .Select(f => new
                {
                    id = f.Id,
                    question = new { en = f.QuestionEn, bn = f.QuestionBn },
                    answer = new { en = f.AnswerEn, bn = f.AnswerBn },
                });

            Response.Headers.CacheControl = "public, max-age=60";
            return Ok(new { success = true, data = items });
        }
    }
}
