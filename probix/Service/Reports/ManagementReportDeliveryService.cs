using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.TimeClock;
using System.Globalization;

namespace ProBix.Service.Reports
{
    /// <summary>
    /// Single source of truth for where generated management-report PDFs live on disk. Deliberately outside wwwroot/uploads
    /// (publicly served): these PDFs hold every employee's numbers and are only reachable through the signed-link endpoint.
    /// </summary>
    public static class ManagementReportStorage
    {
        public static string GetFolderPath(IWebHostEnvironment environment) =>
            Path.Combine(environment.ContentRootPath, "private-storage", "management-reports");

        public static string GetFilePath(IWebHostEnvironment environment, string key) =>
            Path.Combine(GetFolderPath(environment), $"{key}.pdf");
    }

    /// <summary>Builds the PDF for a period and sends it to the management WhatsApp numbers.</summary>
    public class ManagementReportSender
    {
        private readonly AppDbContext _db;
        private readonly IManagementReportService _reports;
        private readonly IWhatsAppService _whatsApp;
        private readonly ISignedLinkService _links;
        private readonly IWebHostEnvironment _environment;
        private readonly IConfiguration _config;
        private readonly ILogger<ManagementReportSender> _logger;

        public ManagementReportSender(AppDbContext db, IManagementReportService reports, IWhatsAppService whatsApp, ISignedLinkService links,
            IWebHostEnvironment environment, IConfiguration config, ILogger<ManagementReportSender> logger)
        {
            _db = db; _reports = reports; _whatsApp = whatsApp; _links = links; _environment = environment; _config = config; _logger = logger;
        }

        /// <returns>How many recipients got the report; 0 when nothing was sent.</returns>
        public async Task<int> SendAsync(ReportPeriod period, DateTime? from, DateTime? to, CancellationToken ct = default)
        {
            var settings = await _db.WhatsAppReportSettings.AsNoTracking().FirstOrDefaultAsync(ct);
            var recipients = Recipients(settings);
            if (recipients.Count == 0)
            {
                _logger.LogWarning("Management report not sent: no WhatsApp numbers are configured.");
                return 0;
            }

            var data = await _reports.BuildAsync(period, from, to, null, null, ct);
            var bytes = new ManagementReportPdfGenerator().Generate(data);

            var key = $"{period.ToString().ToLowerInvariant()}-{data.From:yyyy-MM-dd}" + (data.From == data.To ? "" : $"_{data.To:yyyy-MM-dd}");
            Directory.CreateDirectory(ManagementReportStorage.GetFolderPath(_environment));
            await File.WriteAllBytesAsync(ManagementReportStorage.GetFilePath(_environment, key), bytes, ct);
            var link = _links.BuildManagementReportPdfLink(key);
            var fileName = $"Management_Report_{key}.pdf";

            var summary = data.Sections.FirstOrDefault(s => s.Key == ReportSections.Summary);
            string Tile(string label) => summary?.Tiles.FirstOrDefault(t => t.Label == label)?.Value ?? "-";
            // Template variables must be single-line: period, deals, commission, attendance, leads.
            var parameters = new[]
            {
                data.PeriodLabel,
                Tile("Confirmed deals"),
                Tile("Total commission"),
                Tile("Attendance rate"),
                Tile("Leads entered")
            };

            var template = _config["WhatsAppCloud:ManagementReportTemplate"] ?? "probix_management_report_v1";
            var sent = 0;
            foreach (var to2 in recipients)
            {
                // A template (works outside the 24 h window) first; the plain document message is the fallback.
                var (ok, error) = await _whatsApp.SendTemplateDetailedAsync(to2, template, parameters, documentUrl: link, documentFilename: fileName);
                if (!ok)
                {
                    _logger.LogWarning("Management report template send to {To} failed ({Error}); trying a plain document message.", to2, error);
                    ok = await _whatsApp.SendDocumentAsync(to2, link, data.PeriodLabel, fileName);
                }
                if (ok) sent++;
            }
            _logger.LogInformation("Management report {Key} sent to {Sent}/{Total} recipients.", key, sent, recipients.Count);
            return sent;
        }

        private static List<string> Recipients(WhatsAppReportSettings? s)
        {
            if (s == null) return new();
            var all = new List<string>();
            if (!string.IsNullOrWhiteSpace(s.MdWhatsAppNumber)) all.Add(s.MdWhatsAppNumber.Trim());
            if (!string.IsNullOrWhiteSpace(s.ChairmanWhatsAppNumber)) all.Add(s.ChairmanWhatsAppNumber.Trim());
            if (!string.IsNullOrWhiteSpace(s.AdditionalNumbers))
                all.AddRange(s.AdditionalNumbers.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
            return all.Select(PhoneNumberHelper.ToBangladeshiMsisdn).Where(n => n != null).Select(n => n!).Distinct().ToList();
        }
    }

    /// <summary>
    /// Sends the management report on schedule, once a day at the configured hour (same pattern as DailyAttendanceReportService):
    /// daily = yesterday; weekly = the 7 days before today, on the chosen weekday; monthly = the previous month, on the 1st.
    /// A restart after the hour waits for the next day, so a report is never sent twice.
    /// </summary>
    public class ManagementReportDeliveryService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<ManagementReportDeliveryService> _logger;

        public ManagementReportDeliveryService(IServiceScopeFactory scopeFactory, ILogger<ManagementReportDeliveryService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("ManagementReportDeliveryService starting...");
            while (!stoppingToken.IsCancellationRequested)
            {
                var hour = 9;
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var s = await scope.ServiceProvider.GetRequiredService<AppDbContext>().WhatsAppReportSettings.AsNoTracking().FirstOrDefaultAsync(stoppingToken);
                    if (s != null) hour = Math.Clamp(s.ManagementReportHour, 0, 23);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogWarning(ex, "Could not read the management report schedule; using {Hour}:00.", hour);
                }

                var now = DateTime.Now;
                var target = now.Date.AddHours(hour);
                if (now >= target) target = target.AddDays(1);
                await Task.Delay(target - now, stoppingToken);
                if (stoppingToken.IsCancellationRequested) break;

                try { await RunAsync(stoppingToken); }
                catch (Exception ex) when (ex is not OperationCanceledException) { _logger.LogError(ex, "Management report delivery failed."); }
            }
        }

        private async Task RunAsync(CancellationToken ct)
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var s = await db.WhatsAppReportSettings.AsNoTracking().FirstOrDefaultAsync(ct);
            if (s == null) return;

            var sender = scope.ServiceProvider.GetRequiredService<ManagementReportSender>();
            var today = DateTime.Today;
            if (s.ManagementDailyEnabled)
                await sender.SendAsync(ReportPeriod.Daily, today.AddDays(-1), null, ct);
            if (s.ManagementWeeklyEnabled && (int)today.DayOfWeek == s.ManagementWeeklyDay)
                await sender.SendAsync(ReportPeriod.Weekly, null, today.AddDays(-1), ct);
            if (s.ManagementMonthlyEnabled && today.Day == 1)
                await sender.SendAsync(ReportPeriod.Monthly, today.AddMonths(-1), null, ct);
        }
    }
}
