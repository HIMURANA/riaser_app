using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProBix.Entity.Recruitment;
using ProBix.Model.Recruitment;
using ProBix.Service.Recruitment;
using System.Security.Cryptography;
using System.Text;

namespace ProBix.Controllers.Recruitment
{
    /// Receiver for application emails that arrive by webhook rather than by the mailbox poller: an inbound-parse
    /// service (Postmark/Mailgun/SES), an automation tool (n8n/Zapier) … all POST the same normalised JSON here,
    /// authenticated by a shared secret (Recruitment:IntakeKey). Zoho/IMAP mail doesn't use this — see ImapIntakeService.
    [Route("api/recruitment/intake")]
    [ApiController]
    [AllowAnonymous]
    public class RecruitmentIntakeController : ControllerBase
    {
        private readonly IConfiguration _config;
        private readonly IEmailApplicationService _applications;
        private readonly ILogger<RecruitmentIntakeController> _logger;

        public RecruitmentIntakeController(IConfiguration config, IEmailApplicationService applications, ILogger<RecruitmentIntakeController> logger)
        {
            _config = config;
            _applications = applications;
            _logger = logger;
        }

        private bool KeyMatches(string? supplied)
        {
            var expected = _config["Recruitment:IntakeKey"];
            if (string.IsNullOrWhiteSpace(expected) || string.IsNullOrEmpty(supplied)) return false;
            return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(supplied));
        }

        [HttpPost("email")]
        [RequestSizeLimit(15 * 1024 * 1024)]
        public async Task<IActionResult> Email([FromBody] EmailIntakeRequest request, [FromHeader(Name = "X-Intake-Key")] string? intakeKey)
        {
            if (string.IsNullOrWhiteSpace(_config["Recruitment:IntakeKey"]))
                return StatusCode(503, new { success = false, message = "Email intake is not configured." });
            if (!KeyMatches(intakeKey))
                return Unauthorized(new { success = false, message = "Invalid intake key." });

            try
            {
                var input = new EmailApplicationInput
                {
                    MessageId = request.MessageId,
                    FromEmail = request.FromEmail,
                    FromName = request.FromName,
                    To = request.To,
                    Subject = request.Subject,
                    Text = request.Text
                };

                foreach (var a in request.Attachments ?? new())
                {
                    if (string.IsNullOrEmpty(a.ContentBase64) || string.IsNullOrWhiteSpace(a.FileName)) continue;
                    try
                    {
                        input.Attachments.Add((a.FileName, Convert.FromBase64String(a.ContentBase64)));
                    }
                    catch (FormatException) { /* skip malformed attachment */ }
                }

                var result = await _applications.ProcessAsync(input);

                switch (result.Outcome)
                {
                    case EEmailIntakeOutcome.Imported:
                        return Ok(new { success = true, created = true, candidate_id = result.CandidateId, matched_circular = result.MatchedCircular });
                    // Duplicates are expected (retries, re-applications) — report as handled so the sender doesn't keep retrying.
                    case EEmailIntakeOutcome.Duplicate:
                        return Ok(new { success = true, created = false, duplicate_of = result.CandidateId, message = result.Message });
                    default:
                        _logger.LogInformation("Email application not imported: {Reason}", result.Message);
                        return Ok(new { success = false, created = false, message = result.Message });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Email intake failed");
                return StatusCode(500, new { success = false, message = "Intake failed." });
            }
        }
    }
}
