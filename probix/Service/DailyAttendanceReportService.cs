using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ProBix.Data;
using ProBix.Entity.TimeClock;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace ProBix.Service
{
    public class DailyAttendanceReportService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<DailyAttendanceReportService> _logger;

        public DailyAttendanceReportService(IServiceScopeFactory scopeFactory, ILogger<DailyAttendanceReportService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("DailyAttendanceReportService starting...");

            while (!stoppingToken.IsCancellationRequested)
            {
                var now = DateTime.Now;
                var targetHour = 10; // Default

                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                    var settings = await db.Set<WhatsAppReportSettings>().FindAsync(new object[] { 1 }, stoppingToken);
                    if (settings != null)
                    {
                        targetHour = settings.ReportTimeHour;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to read WhatsAppReportSettings for target hour.");
                }

                var target = now.Date.AddHours(targetHour);
                if (now >= target)
                    target = target.AddDays(1);

                var delay = target - now;
                _logger.LogInformation("DailyAttendanceReportService: next run in {Delay}", delay);

                await Task.Delay(delay, stoppingToken);

                if (stoppingToken.IsCancellationRequested) break;

                using (var runScope = _scopeFactory.CreateScope())
                {
                    var orchestrator = runScope.ServiceProvider.GetRequiredService<AttendanceReportOrchestrator>();
                    await orchestrator.RunReportAsync(stoppingToken);
                }
            }
        }
    }
}
