using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Auth;
using ProBix.Entity.TimeClock;
using Microsoft.AspNetCore.SignalR;
using ProBix.Hubs;

namespace ProBix.Service
{
    /// <summary>
    /// Background service that polls all configured ZkTeco devices every few minutes
    /// to stream attendance data during the active work-day window.
    ///
    /// Rules:
    ///   - Active only 8:00 AM - 5:00 PM local time; idle outside that window.
    ///   - On first punch of the day  → create TimeClock with ClockStartTime only.
    ///   - Subsequent punches during  → ignored (ClockStartTime is never overwritten).
    ///   - At 11:00 PM               → MidnightSyncService handles ClockEndTime.
    ///   - At the day's first run (8 AM) → also catch up any TimeClock left without a
    ///     ClockEndTime (e.g. MidnightSyncService couldn't reach a device all the way
    ///     through its 6 AM retry deadline) by looking up the last device punch on that
    ///     punch-in's date.
    /// </summary>
    public class ZkTecoStreamService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<ZkTecoStreamService> _logger;
        private readonly IHubContext<TimeClockHub> _hub;

        // Poll interval: every 2 minutes during the active window
        private static readonly TimeSpan PollInterval = TimeSpan.FromMinutes(2);

        // Active window: 8:00 AM - 6:00 PM local time
        private static readonly TimeSpan WindowStart = TimeSpan.FromHours(8);
        private static readonly TimeSpan WindowEnd = TimeSpan.FromHours(18);

        private DateTime? _lastCatchUpDate;

        public ZkTecoStreamService(
            IServiceScopeFactory scopeFactory,
            ILogger<ZkTecoStreamService> logger,
            IHubContext<TimeClockHub> hub)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
            _hub = hub;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation(
                "ZkTecoStreamService starting — active {Start}-{End}, polling every {Interval} min.",
                WindowStart, WindowEnd, PollInterval.TotalMinutes);

            // Wait briefly for the app to finish booting
            await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                var now = DateTime.Now;

                if (!IsWithinActiveWindow(now))
                {
                    var nextStart = GetNextWindowStart(now);
                    var wait = nextStart - now;
                    _logger.LogInformation(
                        "ZkTecoStreamService: outside active window ({Start}-{End}). Sleeping until {Next}.",
                        WindowStart, WindowEnd, nextStart);

                    await Task.Delay(wait, stoppingToken);
                    continue;
                }

                // First run of the day's window: catch up any punch-outs MidnightSyncService missed.
                if (_lastCatchUpDate != now.Date)
                {
                    _lastCatchUpDate = now.Date;
                    await RunMissedPunchOutCatchUpAsync(stoppingToken);
                }

                await PollAllDevicesAsync(stoppingToken);

                // Wait for the next poll cycle (or until the service stops)
                await Task.Delay(PollInterval, stoppingToken);
            }
        }

        private static bool IsWithinActiveWindow(DateTime now) =>
            now.TimeOfDay >= WindowStart && now.TimeOfDay <= WindowEnd;

        private static DateTime GetNextWindowStart(DateTime now)
        {
            var todayStart = now.Date + WindowStart;
            return now.TimeOfDay < WindowStart ? todayStart : todayStart.AddDays(1);
        }

        // ── 8 AM catch-up: close out any TimeClock still missing a punch-out ──────

        private async Task RunMissedPunchOutCatchUpAsync(CancellationToken stoppingToken)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                var settings = await db.Set<TimeClockSettings>().FindAsync([1], stoppingToken);
                var ips = settings?.DeviceIps ?? [];

                var result = await AttendanceCloseOutHelper.CloseOpenTimeClocksAsync(db, ips, _logger, stoppingToken);

                if (result.UpdatedRecords.Count > 0)
                {
                    await _hub.Clients.All.SendAsync("timeclockhub:update", result.UpdatedRecords, stoppingToken);
                    _logger.LogInformation(
                        "ZkTecoStreamService: Catch-up closed out {Count} missed punch-out(s).",
                        result.UpdatedRecords.Count);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "ZkTecoStreamService: Error during missed punch-out catch-up.");
            }
        }

        // ── Poll all devices ─────────────────────────────────────────────────

        private async Task PollAllDevicesAsync(CancellationToken stoppingToken)
        {
            string[] ips;
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var settings = await db.Set<TimeClockSettings>().FindAsync([1], stoppingToken);
                ips = settings?.DeviceIps ?? [];
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "ZkTecoStreamService: Failed to read device IPs from settings.");
                return;
            }

            if (ips.Length == 0)
            {
                _logger.LogDebug("ZkTecoStreamService: No device IPs configured, skipping poll.");
                return;
            }

            var today = DateTime.Now.Date;
            var todayPunches = new List<(string EnrollNumber, DateTime RecordTime)>();

            foreach (var ip in ips)
            {
                if (stoppingToken.IsCancellationRequested) break;
                try
                {
                    var punches = FetchTodayPunchesFromDevice(ip, today);
                    todayPunches.AddRange(punches);
                    _logger.LogDebug("ZkTecoStreamService: Fetched {Count} punches from {Ip}", punches.Count, ip);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "ZkTecoStreamService: Error reading from device {Ip}", ip);
                }
            }

            if (todayPunches.Count == 0) return;

            using var saveScope = _scopeFactory.CreateScope();
            var saveDb = saveScope.ServiceProvider.GetRequiredService<AppDbContext>();

            var result = await AttendancePunchProcessor.ProcessTodayPunchesAsync(
                saveDb, todayPunches, _logger, "ZkTecoStreamService", stoppingToken);

            if (result.AnyUpdates)
            {
                await _hub.Clients.All.SendAsync("timeclockhub:update", result.TimeSheet, cancellationToken: stoppingToken);
                _logger.LogInformation("ZkTecoStreamService: Broadcasted updated timesheet to all clients via SignalR.");
            }
        }

        // ── Connect, pull today's records, disconnect ─────────────────────────

        private List<(string EnrollNumber, DateTime RecordTime)> FetchTodayPunchesFromDevice(string ip, DateTime today)
        {
            var results = new List<(string, DateTime)>();

            ZkTecoDeviceClient NewClock()
            {
                var c = new ZkTecoDeviceClient(ip);
                c.NotifyCommandError += message =>
                    _logger.LogWarning("ZkTecoStreamService: Device {Ip} reported: {Message}", ip, message);
                return c;
            }

            var clock = NewClock();
            bool connected = clock.Connect();
            if (!connected)
            {
                _logger.LogWarning("ZkTecoStreamService: Could not connect to {Ip}", ip);
                return results;
            }

            try
            {
                bool refreshed = false;
                try { refreshed = clock.RefreshData(); } catch { }

                if (!refreshed)
                {
                    try { clock.Disconnect(); } catch { }
                    Thread.Sleep(500);

                    // Disconnect() closes the underlying socket, which .NET cannot reconnect —
                    // a fresh ZkTeco instance (and socket) is required for the retry.
                    clock = NewClock();
                    if (!clock.Connect()) return results;
                    try { clock.RefreshData(); } catch { }
                }

                var attendance = clock.GetAttendance();                               
                if (attendance == null) return results;

                foreach (var item in attendance)
                {
                    string? enrollNumber = item.UserId;
                    string? dateTimeStr  = item.Timestamp.ToString();

                    if (string.IsNullOrEmpty(enrollNumber)) continue;
                    if (!DateTime.TryParse(dateTimeStr, out DateTime recordTime)) continue;
                    if (recordTime.Date != today) continue;  // Only today's records

                    results.Add((enrollNumber, recordTime));
                }
            }
            finally
            {
                try { clock.Disconnect(); } catch { }
            }

            return results;
        }
    }
}
