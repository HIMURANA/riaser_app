namespace ProBix.Service
{
    /// <summary>
    /// Daily 8 AM WhatsApp digest: birthday/work-anniversary wishes and a reminder the day
    /// before an upcoming holiday. Same scheduling pattern as DailyAttendanceReportService.
    /// </summary>
    public class HrDailyWhatsAppDigestService : BackgroundService
    {
        private const int TargetHour = 8;

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<HrDailyWhatsAppDigestService> _logger;

        public HrDailyWhatsAppDigestService(IServiceScopeFactory scopeFactory, ILogger<HrDailyWhatsAppDigestService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("HrDailyWhatsAppDigestService starting...");

            while (!stoppingToken.IsCancellationRequested)
            {
                var now = DateTime.Now;
                var target = now.Date.AddHours(TargetHour);
                if (now >= target) target = target.AddDays(1);

                var delay = target - now;
                _logger.LogInformation("HrDailyWhatsAppDigestService: next run in {Delay}", delay);

                await Task.Delay(delay, stoppingToken);
                if (stoppingToken.IsCancellationRequested) break;

                using var scope = _scopeFactory.CreateScope();
                var waNotify = scope.ServiceProvider.GetRequiredService<IWhatsAppNotificationService>();
                await waNotify.SendBirthdayAndAnniversaryWishesAsync(stoppingToken);
                await waNotify.SendUpcomingHolidayReminderAsync(stoppingToken);
            }
        }
    }
}
