using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Service;
using ProBix.Service.Access;
using ProBix.Service.Recruitment;

namespace ProBix.Controllers.Recruitment
{
    /// Status of the mailbox (IMAP) intake, what it has recently done, and a "check now" button.
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class EmailIntakeController : ControllerBase
    {
        private const string ContentKey = "email_intake";

        private readonly AppDbContext _db;
        private readonly IMenuPermissionChecker _permissions;
        private readonly IImapIntakeRunner _runner;

        public EmailIntakeController(AppDbContext db, IMenuPermissionChecker permissions, IImapIntakeRunner runner)
        {
            _db = db;
            _permissions = permissions;
            _runner = runner;
        }

        private IActionResult Forbidden(string action) => StatusCode(403, new { success = false, message = $"You don't have permission to {action}." });

        private async Task<object> BuildAsync()
        {
            var s = _runner.State;
            // Only mail that became a candidate (Imported) or needs attention (Failed) is shown. Ignored mail and people who had already applied are recorded internally so it
            // is never examined twice, but it is not shown: this list is only mail that matched a job circular.
            var recent = await _db.EmailIntakeLogs.AsNoTracking()
                .Where(l => l.Outcome == Entity.Recruitment.EEmailIntakeOutcome.Imported || l.Outcome == Entity.Recruitment.EEmailIntakeOutcome.Failed)
                .OrderByDescending(l => l.CreatedAt).ThenByDescending(l => l.Id)
                .Take(60)
                .Select(l => new { id = l.Id, from_email = l.FromEmail, subject = l.Subject, outcome = l.Outcome, detail = l.Detail, candidate_id = l.CandidateId, created_at = l.CreatedAt })
                .ToListAsync();

            // Show who each application became (name and the job it was linked to), not just the sender address.
            var candidateIds = recent.Where(r => r.candidate_id != null).Select(r => r.candidate_id!.Value).Distinct().ToList();
            var candidates = await _db.Candidates.AsNoTracking()
                .Where(c => candidateIds.Contains(c.Id))
                .Select(c => new { c.Id, c.Name, Code = c.JobCircular != null ? c.JobCircular.Code : null, Title = c.JobCircular != null ? c.JobCircular.Title : null })
                .ToDictionaryAsync(c => c.Id);

            var startedAt = s.LastRunStartedAt;
            var items = recent.Select(r =>
            {
                var cand = r.candidate_id != null && candidates.TryGetValue(r.candidate_id.Value, out var c) ? c : null;
                return new
                {
                    r.id,
                    r.from_email,
                    r.subject,
                    r.outcome,
                    r.detail,
                    r.candidate_id,
                    candidate_name = cand?.Name,
                    job_circular_code = cand?.Code,
                    job_circular_title = cand?.Title,
                    r.created_at,
                    // Belongs to the most recent mailbox check (so the page can highlight what that check just did).
                    in_last_check = startedAt != null && r.created_at >= startedAt
                };
            }).ToList();

            return new
            {
                enabled = s.Enabled,
                configured = s.Configured,
                is_running = s.IsRunning,
                mailbox = s.Mailbox,
                last_run_at = s.LastRunAt,
                last_success_at = s.LastSuccessAt,
                last_error = s.LastError,
                lookback_days = s.LookbackDays,
                last_run = s.LastRun == null ? null : new { scanned = s.LastRun.Scanned, examined = s.LastRun.Examined, imported = s.LastRun.Imported, duplicates = s.LastRun.Duplicates, failed = s.LastRun.Failed },
                recent = items
            };
        }

        [HttpGet("status")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Status()
        {
            try
            {
                if (!await _permissions.HasAsync(User, ContentKey, EPermissionType.Read)) return Forbidden("view email intake");
                return Ok(new { success = true, data = await BuildAsync() });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// Reads the mailbox right now (works even while automatic checking is switched off — handy for testing the login).
        [HttpPost("run")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Run()
        {
            try
            {
                if (!await _permissions.HasAsync(User, ContentKey, EPermissionType.Write)) return Forbidden("check the mailbox");

                var summary = await _runner.RunOnceAsync(HttpContext.RequestAborted);
                return Ok(new { success = summary.Error == null, message = summary.Error, data = await BuildAsync() });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// Wipes the intake history shown on the page. Candidates are never touched, and mail that was already imported
        /// is not imported again (each candidate remembers the email it came from). Recent mail that was only ignored
        /// is simply looked at afresh on the next check.
        [HttpDelete("history")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> ClearHistory()
        {
            try
            {
                if (!await _permissions.HasAsync(User, ContentKey, EPermissionType.Delete)) return Forbidden("clear the email intake history");

                var removed = await _db.EmailIntakeLogs.ExecuteDeleteAsync();

                var s = _runner.State;
                s.LastRun = null;
                s.LastRunAt = null;
                s.LastRunStartedAt = null;
                s.LastSuccessAt = null;
                s.LastError = null;

                return Ok(new { success = true, removed, data = await BuildAsync() });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }
    }
}
