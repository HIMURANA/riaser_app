using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.TimeClock;
using ProBix.Model.TimeClock;
using ProBix.Service;
using ProBix.Service.Access;

namespace ProBix.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    [RequirePermission(AccessKeys.AttendanceSheet)] // attendance sheet widget settings
    public class WhatsAppReportController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly AttendanceReportOrchestrator _orchestrator;

        public WhatsAppReportController(AppDbContext db, AttendanceReportOrchestrator orchestrator)
        {
            _db = db;
            _orchestrator = orchestrator;
        }

        [HttpGet("settings")]
        public async Task<IActionResult> GetSettings()
        {
            var settings = await _db.WhatsAppReportSettings.FirstOrDefaultAsync();
            return Ok(new { success = true, data = settings });
        }

        [HttpPatch("settings")]
        public async Task<IActionResult> UpdateSettings([FromBody] WhatsAppSettingsRequest request)
        {
            var settings = await _db.WhatsAppReportSettings.FirstOrDefaultAsync();
            if (settings == null)
            {
                settings = new WhatsAppReportSettings();
                _db.WhatsAppReportSettings.Add(settings);
            }

            if (request.CompanyName != null) settings.CompanyName = request.CompanyName;
            if (request.CompanyLogoUrl != null) settings.CompanyLogoUrl = request.CompanyLogoUrl;
            if (request.MdWhatsAppNumber != null) settings.MdWhatsAppNumber = request.MdWhatsAppNumber;
            if (request.ChairmanWhatsAppNumber != null) settings.ChairmanWhatsAppNumber = request.ChairmanWhatsAppNumber;
            if (request.AdditionalNumbers != null) settings.AdditionalNumbers = request.AdditionalNumbers;
            if (request.ReportEnabled.HasValue) settings.ReportEnabled = request.ReportEnabled.Value;
            if (request.ReportTimeHour.HasValue) settings.ReportTimeHour = request.ReportTimeHour.Value;

            await _db.SaveChangesAsync();
            return Ok(new { success = true, data = settings });
        }

        /// <summary>
        /// Triggers the daily attendance report message immediately.
        /// </summary>
        [HttpPost("send-now")]
        public async Task<IActionResult> SendNow(CancellationToken cancellationToken)
        {
            var result = await _orchestrator.RunReportAsync(cancellationToken);

            if (result)
                return Ok(new { success = true, message = "Report sent successfully." });

            return Ok(new { success = false, message = "Failed to send report. Check server logs and WhatsApp settings." });
        }
    }
}

