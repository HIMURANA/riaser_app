using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Notification;
using ProBix.Entity.Submission;

namespace ProBix.Service.Submission
{
    /// Every 10 minutes: tells the call-center person (once per deadline) that a public property submission
    /// they must call back is overdue. Rescheduling the next call re-arms the alert (OverdueNotified is reset there).
    public class SubmissionOverdueService : BackgroundService
    {
        private static readonly ESubmissionStatus[] Open = { ESubmissionStatus.New, ESubmissionStatus.Contacted, ESubmissionStatus.InformationCollection };

        private readonly IServiceProvider _services;
        private readonly ILogger<SubmissionOverdueService> _logger;

        public SubmissionOverdueService(IServiceProvider services, ILogger<SubmissionOverdueService> logger)
        {
            _services = services;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await Task.Delay(TimeSpan.FromMinutes(4), stoppingToken);
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _services.CreateScope();
                    var n = await NotifyOverdueAsync(scope.ServiceProvider, stoppingToken);
                    if (n > 0) _logger.LogInformation("{Count} property submission follow-up(s) overdue.", n);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Overdue submission check failed.");
                }
                await Task.Delay(TimeSpan.FromMinutes(10), stoppingToken);
            }
        }

        private static async Task<int> NotifyOverdueAsync(IServiceProvider sp, CancellationToken ct)
        {
            var db = sp.GetRequiredService<AppDbContext>();
            var notifications = sp.GetRequiredService<INotificationService>();
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            var overdue = await db.PropertySubmissions
                .Where(s => Open.Contains(s.Status) && s.AssignedTo != null && s.NextActionAt != null && s.NextActionAt < now && !s.OverdueNotified)
                .ToListAsync(ct);
            foreach (var s in overdue)
            {
                s.OverdueNotified = true;
                await notifications.NotifyUserAsync(s.AssignedTo!.Value, ENotificationType.PropertySubmissionOverdue, "Owner call-back overdue",
                    $"{s.Name} ({s.Phone}) was due {DateTimeOffset.FromUnixTimeMilliseconds(s.NextActionAt!.Value).ToOffset(TimeSpan.FromHours(6)):dd MMM, h:mm tt}.",
                    link: $"/product/submission-follow-up?open={s.Id}", relatedId: s.Id);
            }
            if (overdue.Count > 0) await db.SaveChangesAsync(ct);
            return overdue.Count;
        }
    }
}
