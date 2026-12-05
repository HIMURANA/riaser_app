using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.TimeClock;
using ProBix.Service;
using ProBix.Service.Access;
using ProBix.Service.Reports;
using System.Globalization;

namespace ProBix.Controllers
{
    /// <summary>
    /// Management report: one consolidated view (and PDF) of sales, cost, marketing against leads, attendance, leave, data collectors,
    /// customer care and every employee, for a daily, weekly, monthly or custom period. Needs Read on the "management_report" menu key.
    /// </summary>
    [Route("api/management-report")]
    [ApiController]
    [Authorize]
    public class ManagementReportController : ControllerBase
    {
        public const string Key = "management_report";

        private readonly IManagementReportService _reports;
        private readonly IMenuPermissionChecker _permissions;
        private readonly ILogger<ManagementReportController> _logger;
        private readonly AppDbContext _db;
        private readonly ManagementReportSender _sender;

        public ManagementReportController(IManagementReportService reports, IMenuPermissionChecker permissions, ILogger<ManagementReportController> logger, AppDbContext db, ManagementReportSender sender)
        {
            _db = db;
            _sender = sender;
            _reports = reports;
            _permissions = permissions;
            _logger = logger;
        }

        /// <summary>JSON preview of the report (same data the PDF is drawn from).</summary>
        [HttpGet]
        [PermissionCheckedInCode("CheckAsync: management_report")]
        public async Task<IActionResult> Get([FromQuery] string period = "monthly", [FromQuery] DateTime? fromDate = null, [FromQuery] DateTime? toDate = null,
            [FromQuery] int? branchId = null, [FromQuery] string? sections = null, CancellationToken ct = default)
        {
            var denied = await CheckAsync();
            if (denied != null) return denied;
            if (!TryPeriod(period, out var p)) return BadRequest(new { success = false, message = "period must be daily, weekly, monthly or custom." });
            try
            {
                var data = await _reports.BuildAsync(p, fromDate, toDate, branchId, SplitSections(sections), ct);
                return Ok(new { success = true, data });
            }
            catch (ReportRequestException ex) { return BadRequest(new { success = false, message = ex.Message }); }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Management report preview failed");
                return StatusCode(500, new { success = false, message = "Could not build the report." });
            }
        }

        /// <summary>Consolidated PDF; <paramref name="sections"/> (comma separated keys) limits it, default is every section.</summary>
        [HttpGet("pdf")]
        [RequirePermission("management_report", EPermissionType.Read)]
        public Task<IActionResult> Pdf([FromQuery] string period = "monthly", [FromQuery] DateTime? fromDate = null, [FromQuery] DateTime? toDate = null,
            [FromQuery] int? branchId = null, [FromQuery] string? sections = null, CancellationToken ct = default)
            => PdfAsync(period, fromDate, toDate, branchId, SplitSections(sections), includeSummary: true, ct);

        /// <summary>PDF of one module only (sales, cost, marketing, leads, owners, attendance, leave, collectors, care, scorecard).</summary>
        [HttpGet("pdf/{module}")]
        [PermissionCheckedInCode("CheckAsync: management_report")]
        public Task<IActionResult> ModulePdf(string module, [FromQuery] string period = "monthly", [FromQuery] DateTime? fromDate = null, [FromQuery] DateTime? toDate = null,
            [FromQuery] int? branchId = null, CancellationToken ct = default)
        {
            var key = module.Trim().ToLowerInvariant();
            if (key == ReportSections.Summary || !ReportSections.All.Contains(key))
                return Task.FromResult<IActionResult>(BadRequest(new { success = false, message = $"Unknown module '{module}'. Use one of: {string.Join(", ", ReportSections.All.Where(s => s != ReportSections.Summary))}." }));
            return PdfAsync(period, fromDate, toDate, branchId, new[] { key }, includeSummary: false, ct);
        }

        private async Task<IActionResult> PdfAsync(string period, DateTime? from, DateTime? to, int? branchId, IReadOnlyCollection<string>? sections, bool includeSummary, CancellationToken ct)
        {
            var denied = await CheckAsync();
            if (denied != null) return denied;
            if (!TryPeriod(period, out var p)) return BadRequest(new { success = false, message = "period must be daily, weekly, monthly or custom." });
            try
            {
                var data = await _reports.BuildAsync(p, from, to, branchId, sections, ct);
                var bytes = new ManagementReportPdfGenerator().Generate(data, includeSummary);
                var scope = includeSummary ? "Management" : sections!.First();
                var name = $"{scope}_Report_{p}_{data.From:yyyy-MM-dd}" + (data.From == data.To ? "" : $"_to_{data.To:yyyy-MM-dd}") + ".pdf";
                return File(bytes, "application/pdf", name);
            }
            catch (ReportRequestException ex) { return BadRequest(new { success = false, message = ex.Message }); }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Management report PDF failed");
                return StatusCode(500, new { success = false, message = "Could not generate the PDF." });
            }
        }


        // ------------------------------------------------------------------ WhatsApp delivery schedule

        public sealed class ScheduleRequest
        {
            public bool DailyEnabled { get; set; }
            public bool WeeklyEnabled { get; set; }
            public bool MonthlyEnabled { get; set; }
            public int Hour { get; set; } = 9;
            public int WeeklyDay { get; set; }
            public string? MdWhatsAppNumber { get; set; }
            public string? ChairmanWhatsAppNumber { get; set; }
            public string? AdditionalNumbers { get; set; }
        }

        /// <summary>When the report is sent on WhatsApp and to which numbers (the same numbers the daily attendance report uses).</summary>
        [HttpGet("schedule")]
        [PermissionCheckedInCode("CheckAsync: management_report")]
        public async Task<IActionResult> GetSchedule()
        {
            var denied = await CheckAsync();
            if (denied != null) return denied;
            var s = await _db.WhatsAppReportSettings.AsNoTracking().FirstOrDefaultAsync();
            return Ok(new
            {
                success = true,
                data = new
                {
                    dailyEnabled = s?.ManagementDailyEnabled ?? false,
                    weeklyEnabled = s?.ManagementWeeklyEnabled ?? false,
                    monthlyEnabled = s?.ManagementMonthlyEnabled ?? false,
                    hour = s?.ManagementReportHour ?? 9,
                    weeklyDay = s?.ManagementWeeklyDay ?? 0,
                    mdWhatsAppNumber = s?.MdWhatsAppNumber,
                    chairmanWhatsAppNumber = s?.ChairmanWhatsAppNumber,
                    additionalNumbers = s?.AdditionalNumbers
                }
            });
        }

        /// <summary>Changing the schedule needs Write on management_report.</summary>
        [HttpPut("schedule")]
        [PermissionCheckedInCode("CheckAsync: management_report")]
        public async Task<IActionResult> SaveSchedule([FromBody] ScheduleRequest request)
        {
            var denied = await CheckAsync(EPermissionType.Write);
            if (denied != null) return denied;
            if (request.Hour is < 0 or > 23) return BadRequest(new { success = false, message = "Hour must be between 0 and 23." });
            if (request.WeeklyDay is < 0 or > 6) return BadRequest(new { success = false, message = "Weekly day must be between 0 (Sunday) and 6 (Saturday)." });

            var s = await _db.WhatsAppReportSettings.FirstOrDefaultAsync();
            if (s == null)
            {
                s = new WhatsAppReportSettings();
                _db.WhatsAppReportSettings.Add(s);
            }
            s.ManagementDailyEnabled = request.DailyEnabled;
            s.ManagementWeeklyEnabled = request.WeeklyEnabled;
            s.ManagementMonthlyEnabled = request.MonthlyEnabled;
            s.ManagementReportHour = request.Hour;
            s.ManagementWeeklyDay = request.WeeklyDay;
            if (request.MdWhatsAppNumber != null) s.MdWhatsAppNumber = request.MdWhatsAppNumber.Trim();
            if (request.ChairmanWhatsAppNumber != null) s.ChairmanWhatsAppNumber = request.ChairmanWhatsAppNumber.Trim();
            if (request.AdditionalNumbers != null) s.AdditionalNumbers = request.AdditionalNumbers.Trim();
            await _db.SaveChangesAsync();
            return Ok(new { success = true, message = "Schedule saved." });
        }

        /// <summary>Sends the report for the chosen period to the configured WhatsApp numbers right now (a test or a one-off).</summary>
        [HttpPost("send-now")]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> SendNow([FromQuery] string period = "daily", [FromQuery] DateTime? fromDate = null, [FromQuery] DateTime? toDate = null, CancellationToken ct = default)
        {
            var denied = await CheckAsync(EPermissionType.Write);
            if (denied != null) return denied;
            if (!TryPeriod(period, out var p)) return BadRequest(new { success = false, message = "period must be daily, weekly, monthly or custom." });
            try
            {
                var sent = await _sender.SendAsync(p, fromDate, toDate, ct);
                return sent > 0
                    ? Ok(new { success = true, message = $"Sent to {sent} number(s)." })
                    : Ok(new { success = false, message = "Nothing was sent. Check the WhatsApp numbers and the WhatsApp settings." });
            }
            catch (ReportRequestException ex) { return BadRequest(new { success = false, message = ex.Message }); }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Management report send failed");
                return StatusCode(500, new { success = false, message = "Could not send the report." });
            }
        }

        private async Task<IActionResult?> CheckAsync(EPermissionType type = EPermissionType.Read) =>
            await _permissions.HasAsync(User, Key, type)
                ? null
                : StatusCode(403, new { success = false, message = "You don't have permission to view the management report." });

        private static bool TryPeriod(string value, out ReportPeriod period) => Enum.TryParse(value, true, out period) && Enum.IsDefined(period);

        private static string[]? SplitSections(string? sections) =>
            string.IsNullOrWhiteSpace(sections) ? null : sections.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }
}
