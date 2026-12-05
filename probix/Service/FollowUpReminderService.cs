namespace ProBix.Service
{
    /// <summary>
    /// Daily 10 AM WhatsApp digest: sends each sales/product person their own due-today
    /// lead/property follow-ups. Same scheduling pattern as DailyAttendanceReportService,
    /// just with a fixed hour instead of a DB-configurable one.
    /// </summary>
    public class FollowUpReminderService : BackgroundService
    {
        private const int TargetHour = 10;

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<FollowUpReminderService> _logger;

        public FollowUpReminderService(IServiceScopeFactory scopeFactory, ILogger<FollowUpReminderService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("FollowUpReminderService starting...");

            while (!stoppingToken.IsCancellationRequested)
            {
                var now = DateTime.Now;
                var target = now.Date.AddHours(TargetHour);
                if (now >= target) target = target.AddDays(1);

                var delay = target - now;
                _logger.LogInformation("FollowUpReminderService: next run in {Delay}", delay);

                await Task.Delay(delay, stoppingToken);
                if (stoppingToken.IsCancellationRequested) break;

                using var scope = _scopeFactory.CreateScope();
                var waNotify = scope.ServiceProvider.GetRequiredService<IWhatsAppNotificationService>();
                await waNotify.SendDueFollowUpRemindersAsync(stoppingToken);
            }
        }
    }
}
