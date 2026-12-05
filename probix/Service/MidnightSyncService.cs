using Microsoft.AspNetCore.SignalR;
using ProBix.Data;
using ProBix.Entity.TimeClock;
using ProBix.Hubs;

namespace ProBix.Service
{
    public class MidnightSyncService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<MidnightSyncService> _logger;
        private readonly IHubContext<TimeClockHub> _hubContext;

        public MidnightSyncService(
            IServiceScopeFactory scopeFactory,
            ILogger<MidnightSyncService> logger,
            IHubContext<TimeClockHub> hubContext)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
            _hubContext = hubContext;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("MidnightSyncService starting...");

            // Do an immediate catch-up sync for any missed past days
            //await RunEndOfDaySyncAsync(stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                var now = DateTime.Now;

                // Target: 11:00 PM local time
                var target = now.Date.AddHours(23);

                if (now >= target)
                    target = target.AddDays(1);

                var delay = target - now;
                _logger.LogInformation("MidnightSyncService: next run in {Delay}", delay);

                await Task.Delay(delay, stoppingToken);

                if (stoppingToken.IsCancellationRequested) break;

                // Run the sync. If it fails (network/unhandled error), retry every 5 minutes
                // until success or until next-day 6:00 AM.
                bool succeeded = await RunEndOfDaySyncAsync(stoppingToken);

                // Determine retry deadline: next 6:00 AM (if current time is between midnight and 6AM use today's 6AM,
                // otherwise use next day 6AM).
                DateTime runTime = DateTime.Now;
                DateTime retryDeadline;
                var today6am = runTime.Date.AddHours(6);
                if (runTime < today6am)
                    retryDeadline = today6am;
                else
                    retryDeadline = runTime.Date.AddDays(1).AddHours(6);

                while (!succeeded && !stoppingToken.IsCancellationRequested && DateTime.Now < retryDeadline)
                {
                    _logger.LogWarning("MidnightSyncService: End-of-day sync failed. Retrying in 5 minutes (deadline {Deadline})...", retryDeadline);

                    var remaining = retryDeadline - DateTime.Now;
                    if (remaining <= TimeSpan.Zero) break;

                    var wait = remaining < TimeSpan.FromMinutes(5) ? remaining : TimeSpan.FromMinutes(5);

                    try
                    {
                        await Task.Delay(wait, stoppingToken);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }

                    if (stoppingToken.IsCancellationRequested) break;

                    succeeded = await RunEndOfDaySyncAsync(stoppingToken);
                }

                if (!succeeded)
                {
                    _logger.LogWarning("MidnightSyncService: End-of-day sync did not succeed before retry deadline ({Deadline}). Will resume normal schedule.", retryDeadline);
                }
            }
        }

        /// <summary>
        /// Runs the end-of-day sync. Returns true only once every past-day open TimeClock has been
        /// closed out; returns false if a device couldn't be reached, or if some rows are still
        /// waiting on today's date to become "past" (i.e. midnight hasn't passed yet) — either way
        /// the caller keeps retrying every 5 minutes until 6 AM.
        /// </summary>
        private async Task<bool> RunEndOfDaySyncAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("MidnightSyncService: Running end-of-day sync at {Time}", DateTime.Now);

            try
            {
                using var syncScope = _scopeFactory.CreateScope();
                var syncDb = syncScope.ServiceProvider.GetRequiredService<AppDbContext>();

                var settings = await syncDb.Set<TimeClockSettings>().FindAsync([1], stoppingToken);
                var ips = settings?.DeviceIps ?? [];

                var result = await AttendanceCloseOutHelper.CloseOpenTimeClocksAsync(syncDb, ips, _logger, stoppingToken);

                if (!result.Succeeded)
                {
                    _logger.LogError("MidnightSyncService: Failed to read from any configured device. Will retry.");
                    return false;
                }

                if (result.UpdatedRecords.Count > 0)
                {
                    // Broadcast updated attendance records to all SignalR clients so
                    // the Time-Clock UI and Attendance Sheet refresh live.
                    try
                    {
                        await _hubContext.Clients.All.SendAsync("timeclockhub:update", result.UpdatedRecords, stoppingToken);
                        _logger.LogInformation("MidnightSyncService: Broadcast {Count} records to all SignalR clients.", result.UpdatedRecords.Count);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "MidnightSyncService: Failed to broadcast SignalR update.");
                    }
                }

                if (result.PendingTodayCount > 0)
                {
                    _logger.LogInformation(
                        "MidnightSyncService: {Count} shift(s) still dated today — waiting for midnight to pass before closing them out.",
                        result.PendingTodayCount);
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "MidnightSyncService: Unhandled error during end-of-day sync.");
                return false;
            }
        }
    }
}
