using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ProBix.Data;
using ProBix.Entity.TimeClock;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ProBix.Service
{
    public class AttendanceReportOrchestrator
    {
        private readonly AppDbContext _db;
        private readonly IWhatsAppService _whatsAppService;
        private readonly ISignedLinkService _signedLinkService;
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<AttendanceReportOrchestrator> _logger;

        public AttendanceReportOrchestrator(
            AppDbContext db,
            IWhatsAppService whatsAppService,
            ISignedLinkService signedLinkService,
            IWebHostEnvironment environment,
            ILogger<AttendanceReportOrchestrator> logger)
        {
            _db = db;
            _whatsAppService = whatsAppService;
            _signedLinkService = signedLinkService;
            _environment = environment;
            _logger = logger;
            Directory.CreateDirectory(AttendanceReportStorage.GetFolderPath(_environment));
        }

        public async Task<bool> RunReportAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                var settings = await _db.Set<WhatsAppReportSettings>().FindAsync(new object[] { 1 }, cancellationToken);
                if (settings == null || !settings.ReportEnabled)
                {
                    _logger.LogInformation("WhatsApp report is disabled or settings not found. Skipping.");
                    return false;
                }

                var todayStart = new DateTimeOffset(DateTime.Now.Date).ToUnixTimeMilliseconds();
                var todayEnd = new DateTimeOffset(DateTime.Now.Date.AddDays(1)).ToUnixTimeMilliseconds();

                var todayClocks = await _db.TimeClock
                    .Include(tc => tc.User)
                    .Where(tc =>
                        (tc.ClockStartTime.HasValue && tc.ClockStartTime >= todayStart && tc.ClockStartTime < todayEnd) ||
                        (tc.PreClockTime.HasValue && tc.PreClockTime >= todayStart && tc.PreClockTime < todayEnd))
                    .ToListAsync(cancellationToken);

                var allActiveUsers = await _db.Users
                    .Where(u => u.IsActive != false && u.IsSuper != true)
                    .ToListAsync(cancellationToken);

                var clockSettings = await _db.Set<TimeClockSettings>().FindAsync(new object[] { 1 }, cancellationToken);
                var officeStartMinutes = (int)(clockSettings?.OfficeStartTime ?? 0);
                var lateGraceMinutes = clockSettings?.LateGraceTime ?? 0;
                var allowedMinutes = officeStartMinutes + lateGraceMinutes;

                var reportData = new AttendanceReportData
                {
                    CompanyName = settings.CompanyName ?? "ProBix",
                    CompanyLogoUrl = settings.CompanyLogoUrl,
                    ReportDate = DateTime.Now,
                    TotalEmployees = allActiveUsers.Count
                };

                var lateList = new List<string>();
                var absentList = new List<string>();
                var onLeaveList = new List<string>();

                // Load today's approved leaves
                var todayLeaves = await _db.leaves
                    .Where(l =>
                        (l.Status == ProBix.Entity.Leave.ELeaveStatusType.Approved || l.IsApproved) &&
                        l.StartDate.HasValue && l.EndDate.HasValue &&
                        l.StartDate.Value <= todayEnd && l.EndDate.Value >= todayStart)
                    .ToListAsync(cancellationToken);

                foreach (var user in allActiveUsers)
                {
                    var clock = todayClocks.FirstOrDefault(c => c.UserId == user.Id);
                    var row = new AttendanceReportRow
                    {
                        Name = user.Name ?? "Unknown",
                        EmployeeId = user.EmployeeId,
                        Designation = "", // Could load if available
                        Branch = "" // Could load if available
                    };

                    if (clock != null)
                    {
                        var punchInUnix = clock.ClockStartTime ?? clock.PreClockTime;
                        if (punchInUnix.HasValue)
                        {
                            var punchInDateTime = DateTimeOffset.FromUnixTimeMilliseconds(punchInUnix.Value).ToLocalTime();
                            row.PunchIn = punchInDateTime.ToString("hh:mm tt");
                            
                            var punchInMinutes = punchInDateTime.Hour * 60 + punchInDateTime.Minute;
                            if (punchInMinutes > allowedMinutes)
                            {
                                row.Status = "Late";
                                reportData.Late++;
                                lateList.Add($"• {row.Name} — {row.PunchIn}");
                            }
                            else
                            {
                                row.Status = "On Time";
                                reportData.OnTime++;
                            }

                            if (clock.ClockEndTime.HasValue)
                            {
                                var punchOutDateTime = DateTimeOffset.FromUnixTimeMilliseconds(clock.ClockEndTime.Value).ToLocalTime();
                                row.PunchOut = punchOutDateTime.ToString("hh:mm tt");
                            }
                        }
                    }
                    else
                    {
                        // Check if on leave today
                        bool onLeave = todayLeaves.Any(l => l.UserId == user.Id);
                        if (onLeave)
                        {
                            row.Status = "On Leave";
                            reportData.OnLeave++;
                            onLeaveList.Add($"• {row.Name}");
                        }
                        else
                        {
                            row.Status = "Absent";
                            reportData.Absent++;
                            absentList.Add($"• {row.Name}");
                        }
                    }

                    reportData.Rows.Add(row);
                }

                // Render the full report to PDF and save it privately so the signed link below
                // can serve it on demand — never placed under uploads/ (publicly served).
                string? pdfLink = null;
                try
                {
                    var pdfBytes = new AttendancePdfGenerator().GeneratePdf(reportData);
                    var dateKey = DateTime.Now.ToString("yyyy-MM-dd");
                    var pdfPath = AttendanceReportStorage.GetFilePath(_environment, dateKey);
                    await File.WriteAllBytesAsync(pdfPath, pdfBytes, cancellationToken);
                    pdfLink = _signedLinkService.BuildAttendanceReportPdfLink(DateTime.Now.Date);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to generate attendance report PDF; continuing with text-only report.");
                }

                // Build WhatsApp message
                int total = reportData.TotalEmployees;
                int onTimePct = total > 0 ? (reportData.OnTime * 100) / total : 0;
                int latePct = total > 0 ? (reportData.Late * 100) / total : 0;
                int leavePct = total > 0 ? (reportData.OnLeave * 100) / total : 0;
                int absentPct = total > 0 ? (reportData.Absent * 100) / total : 0;

                // Template variables must be single-line: lists are comma-joined, bullets dropped.
                static string Flat(List<string> list) =>
                    list.Count > 0 ? string.Join(", ", list.Select(x => x.TrimStart('•', ' ').Replace(" — ", " "))) : "None";

                var reportParams = new[]
                {
                    $"{DateTime.Now:dddd, MMM dd, yyyy}",
                    $"{DateTime.Now:hh:mm tt}",
                    total.ToString(),
                    $"{reportData.OnTime} ({onTimePct}%)",
                    $"{reportData.Late} ({latePct}%)",
                    $"{reportData.OnLeave} ({leavePct}%)",
                    $"{reportData.Absent} ({absentPct}%)",
                    Flat(lateList),
                    Flat(onLeaveList),
                    Flat(absentList)
                };

                // Get Recipients
                var recipients = new List<string>();
                if (!string.IsNullOrEmpty(settings.MdWhatsAppNumber)) recipients.Add(settings.MdWhatsAppNumber.Trim());
                if (!string.IsNullOrEmpty(settings.ChairmanWhatsAppNumber)) recipients.Add(settings.ChairmanWhatsAppNumber.Trim());
                if (!string.IsNullOrEmpty(settings.AdditionalNumbers))
                {
                    var extra = settings.AdditionalNumbers.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                    foreach (var num in extra)
                    {
                        if (!string.IsNullOrWhiteSpace(num)) recipients.Add(num.Trim());
                    }
                }
                
                recipients = recipients
                    .Select(PhoneNumberHelper.ToBangladeshiMsisdn)
                    .Where(n => n != null)
                    .Distinct()
                    .ToList()!;

                foreach (var to in recipients)
                {
                    _logger.LogInformation("Sending WhatsApp report to {To}", to);

                    // With a PDF: template with a DOCUMENT header (report attached, works outside the 24h
                    // window). Without one (PDF generation failed): summary-only template.
                    if (pdfLink != null)
                    {
                        await _whatsAppService.SendTemplateAsync(
                            to, "probix_attendance_report_v2", reportParams,
                            documentUrl: pdfLink, documentFilename: $"Attendance_Report_{DateTime.Now:yyyy-MM-dd}.pdf");
                    }
                    else
                    {
                        await _whatsAppService.SendTemplateAsync(to, "probix_attendance_summary_v2", reportParams);
                    }
                }

                _logger.LogInformation("Daily attendance report sent successfully.");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to run attendance report");
                return false;
            }
        }
    }
}
