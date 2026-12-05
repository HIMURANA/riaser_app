using ProBix.Service.Reports;
using Microsoft.AspNetCore.Mvc;
using ProBix.Service;
using System.Text.RegularExpressions;

namespace ProBix.Controllers
{
    /// <summary>
    /// Unauthenticated document endpoints reachable only via an HMAC-signed, time-limited link
    /// (see ISignedLinkService) — the WhatsApp Cloud API fetches document messages server-side
    /// with no auth header, so these can't sit behind the normal JWT [Authorize]. Public by
    /// design, same posture as WhatsAppWebhookController: trust comes from the signature/expiry
    /// in the query string, not from the caller's identity.
    /// </summary>
    [Route("api/public/documents")]
    [ApiController]
    [Microsoft.AspNetCore.Authorization.AllowAnonymous] // public by design: called by an external service (signature/token checked inside), not by a logged-in user
    public class PublicDocumentController : ControllerBase
    {
        private readonly ISignedLinkService _signedLinkService;
        private readonly PayslipDocumentService _payslipDocumentService;
        private readonly ProBix.Service.Recruitment.LetterDocumentService _letterDocumentService;
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<PublicDocumentController> _logger;

        public PublicDocumentController(
            ISignedLinkService signedLinkService,
            PayslipDocumentService payslipDocumentService,
            ProBix.Service.Recruitment.LetterDocumentService letterDocumentService,
            IWebHostEnvironment environment,
            ILogger<PublicDocumentController> logger)
        {
            _signedLinkService = signedLinkService;
            _payslipDocumentService = payslipDocumentService;
            _letterDocumentService = letterDocumentService;
            _environment = environment;
            _logger = logger;
        }

        [HttpGet("payslip/{payslipId}/pdf")]
        public async Task<IActionResult> PayslipPdf(int payslipId, [FromQuery] long exp, [FromQuery] string sig)
        {
            if (!_signedLinkService.ValidatePayslipToken(payslipId, exp, sig))
                return Unauthorized();

            var result = await _payslipDocumentService.BuildPdfAsync(payslipId);
            if (result == null) return NotFound();

            return File(result.Bytes, "application/pdf", result.FileName);
        }

        /// Candidate-facing offer / appointment letter. Drafts and withdrawn letters are never served.
        [HttpGet("letter/{letterId}/pdf")]
        public async Task<IActionResult> LetterPdf(int letterId, [FromQuery] long exp, [FromQuery] string sig)
        {
            if (!_signedLinkService.ValidateLetterToken(letterId, exp, sig))
                return Unauthorized();

            var result = await _letterDocumentService.BuildPdfAsync(letterId);
            if (result == null || result.Status is ProBix.Entity.Recruitment.ELetterStatus.Draft or ProBix.Entity.Recruitment.ELetterStatus.Withdrawn)
                return NotFound();

            return File(result.Bytes, "application/pdf", result.FileName);
        }

        [HttpGet("management-report/{key}/pdf")]
        public IActionResult ManagementReportPdf(string key, [FromQuery] long exp, [FromQuery] string sig)
        {
            // keys look like daily-2026-11-08 or custom-2026-11-01_2026-11-09; keep the shape strict before touching disk
            if (!Regex.IsMatch(key, @"^[a-z]+-[0-9]{4}-[0-9]{2}-[0-9]{2}(_[0-9]{4}-[0-9]{2}-[0-9]{2})?$"))
                return NotFound();

            if (!_signedLinkService.ValidateManagementReportToken(key, exp, sig))
                return Unauthorized();

            var path = ManagementReportStorage.GetFilePath(_environment, key);
            if (!System.IO.File.Exists(path))
            {
                _logger.LogWarning("Management report PDF requested but not found on disk: {Key}", key);
                return NotFound();
            }

            return File(System.IO.File.ReadAllBytes(path), "application/pdf", $"Management_Report_{key}.pdf");
        }

        [HttpGet("attendance-report/{date}/pdf")]
        public IActionResult AttendanceReportPdf(string date, [FromQuery] long exp, [FromQuery] string sig)
        {
            // Belt-and-braces before this touches the filesystem — the signature check below
            // already makes an arbitrary dateKey unforgeable, but keep the shape strict anyway.
            if (!Regex.IsMatch(date, @"^\d{4}-\d{2}-\d{2}$"))
                return NotFound();

            if (!_signedLinkService.ValidateAttendanceReportToken(date, exp, sig))
                return Unauthorized();

            var path = AttendanceReportStorage.GetFilePath(_environment, date);
            if (!System.IO.File.Exists(path))
            {
                _logger.LogWarning("Attendance report PDF requested but not found on disk: {Date}", date);
                return NotFound();
            }

            var bytes = System.IO.File.ReadAllBytes(path);
            return File(bytes, "application/pdf", $"Attendance_Report_{date}.pdf");
        }
    }
}
