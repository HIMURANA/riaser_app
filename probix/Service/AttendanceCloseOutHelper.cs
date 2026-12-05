using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Auth;
using ProBix.Entity.TimeClock;

namespace ProBix.Service
{
    /// <summary>
    /// Shared by MidnightSyncService (11 PM - 6 AM retry) and ZkTecoStreamService (8 AM catch-up):
    /// finds TimeClock rows with a ClockStartTime but no ClockEndTime whose punch-in date is
    /// strictly before today, and — for each one — looks up the last device punch on that date to
    /// use as the punch-out. Rows with no matching device punch are left open (no default/guessed
    /// time is ever set). Today's own shift is never touched here — an employee may still punch out
    /// before midnight, so it's only eligible for close-out once its date has become "past".
    ///
    /// Punches come from two sources, merged before matching: pulled from <paramref name="deviceIps"/>
    /// over TCP, and DevicePunchLog (punches received via ADMS push, for devices in Cloud/ADMS mode
    /// that never accept an inbound pull — see IClockController).
    /// </summary>
    internal static class AttendanceCloseOutHelper
    {
        public class CloseOutResult
        {
            public bool Succeeded { get; set; }
            public List<TimeClock> UpdatedRecords { get; set; } = [];

            /// <summary>Open rows left untouched because their punch-in date is still today.</summary>
            public int PendingTodayCount { get; set; }
        }

        public static async Task<CloseOutResult> CloseOpenTimeClocksAsync(
            AppDbContext db,
            string[] deviceIps,
            ILogger logger,
            CancellationToken stoppingToken)
        {
            var result = new CloseOutResult();

            var timeClocksToFix = await db.Set<TimeClock>()
                .Where(tc => tc.ClockStartTime.HasValue && !tc.ClockEndTime.HasValue)
                .ToListAsync(stoppingToken);

            if (timeClocksToFix.Count == 0)
            {
                logger.LogInformation("AttendanceCloseOut: No open time clocks to close out.");
                result.Succeeded = true;
                return result;
            }

            var datesToSync = timeClocksToFix
                .Select(tc => DateTimeOffset.FromUnixTimeMilliseconds(tc.ClockStartTime!.Value).ToLocalTime().Date)
                .Distinct()
                .ToList();

            var allPunches = new List<(string EnrollNumber, DateTime RecordTime)>();

            // No pull devices configured isn't itself a failure — an ADMS-only setup is valid,
            // and whether the run "succeeded" then depends solely on whether pushed data covers it.
            bool anyDeviceSuccess = deviceIps.Length == 0;

            foreach (var ip in deviceIps)
            {
                try
                {
                    ZkTecoDeviceClient NewClock()
                    {
                        var c = new ZkTecoDeviceClient(ip);
                        c.NotifyCommandError += message =>
                            logger.LogWarning("AttendanceCloseOut: Device {Ip} reported: {Message}", ip, message);
                        return c;
                    }

                    var clock = NewClock();
                    bool connected = clock.Connect();
                    if (!connected)
                    {
                        logger.LogWarning("AttendanceCloseOut: Could not connect to {Ip}", ip);
                        continue;
                    }

                    anyDeviceSuccess = true;

                    bool refreshed = false;
                    try { refreshed = clock.RefreshData(); } catch { }

                    if (!refreshed)
                    {
                        try { clock.Disconnect(); } catch { }
                        await Task.Delay(500, stoppingToken);

                        // Disconnect() closes the underlying socket, which .NET cannot reconnect —
                        // a fresh ZkTeco instance (and socket) is required for the retry.
                        clock = NewClock();
                        if (clock.Connect())
                            try { refreshed = clock.RefreshData(); } catch { }
                    }

                    var attendance = clock.GetAttendance();
                    if (attendance != null)
                    {
                        foreach (var item in attendance)
                        {
                            var enrollNumber = item.UserId;
                            if (string.IsNullOrEmpty(enrollNumber)) continue;

                            var recordTime = item.Timestamp;
                            if (datesToSync.Contains(recordTime.Date))
                                allPunches.Add((enrollNumber, recordTime));
                        }
                    }

                    try { clock.Disconnect(); } catch { }
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "AttendanceCloseOut: Error reading from device {Ip}", ip);
                }
            }

            int pushedPunchCount = await AddPushedPunchesAsync(db, datesToSync, allPunches, stoppingToken);

            // Had rows to fix but couldn't connect/read from any device, and no pushed data covers
            // the needed dates either — treat as a failed run.
            if (!anyDeviceSuccess && pushedPunchCount == 0)
            {
                logger.LogError("AttendanceCloseOut: Failed to read from any configured device and no pushed punches found.");
                result.Succeeded = false;
                return result;
            }

            var grouped = allPunches
                .GroupBy(p => p.EnrollNumber)
                .ToDictionary(g => g.Key, g => g.ToList());

            int updated = 0, skipped = 0, pendingToday = 0;
            var today = DateTime.Now.Date;

            foreach (var timeClock in timeClocksToFix)
            {
                var user = await db.Set<User>().FindAsync([timeClock.UserId], stoppingToken);
                if (user == null)
                {
                    skipped++;
                    continue;
                }

                var tcDate = DateTimeOffset.FromUnixTimeMilliseconds(timeClock.ClockStartTime!.Value).ToLocalTime().Date;

                // Only close out shifts from a past day — today's shift is left open (the employee
                // may still punch out before midnight); it becomes eligible once its date is past.
                if (tcDate >= today)
                {
                    pendingToday++;
                    continue;
                }

                long? lastPunchUnix = null;

                if (grouped.TryGetValue(user.EmployeeId ?? string.Empty, out var userPunches))
                {
                    var dayPunches = userPunches.Where(p => p.RecordTime.Date == tcDate).ToList();
                    if (dayPunches.Count > 0)
                    {
                        var lastPunch = dayPunches.Max(p => p.RecordTime);
                        var candidate = new DateTimeOffset(lastPunch).ToUnixTimeMilliseconds();

                        // A punch older than the recorded clock-in isn't a usable punch-out.
                        if (candidate >= timeClock.ClockStartTime.Value)
                            lastPunchUnix = candidate;
                    }
                }

                if (lastPunchUnix.HasValue)
                {
                    timeClock.ClockEndTime = lastPunchUnix.Value;
                    timeClock.TotalClockDuration = (int?)(lastPunchUnix.Value - timeClock.ClockStartTime.Value);
                    updated++;
                    result.UpdatedRecords.Add(timeClock);
                }
                else
                {
                    // No matching device punch found for this date — leave it open rather than guessing.
                    skipped++;
                }
            }

            if (updated > 0)
                await db.SaveChangesAsync(stoppingToken);

            result.PendingTodayCount = pendingToday;

            logger.LogInformation(
                "AttendanceCloseOut: Complete. Updated={Updated}, PendingToday={PendingToday}, Skipped(no user/no matching punch)={Skipped}",
                updated, pendingToday, skipped);

            result.Succeeded = true;
            return result;
        }

        /// <summary>Merges DevicePunchLog rows (ADMS-pushed punches) covering <paramref name="datesToSync"/> into <paramref name="allPunches"/>. Returns how many matched.</summary>
        private static async Task<int> AddPushedPunchesAsync(
            AppDbContext db,
            List<DateTime> datesToSync,
            List<(string EnrollNumber, DateTime RecordTime)> allPunches,
            CancellationToken stoppingToken)
        {
            if (datesToSync.Count == 0) return 0;

            var rangeStart = new DateTimeOffset(datesToSync.Min()).ToUnixTimeMilliseconds();
            var rangeEnd = new DateTimeOffset(datesToSync.Max().AddDays(1)).ToUnixTimeMilliseconds();

            var pushed = await db.Set<DevicePunchLog>()
                .Where(p => p.PunchTime >= rangeStart && p.PunchTime < rangeEnd)
                .ToListAsync(stoppingToken);

            int matched = 0;
            foreach (var p in pushed)
            {
                var recordTime = DateTimeOffset.FromUnixTimeMilliseconds(p.PunchTime).ToLocalTime().DateTime;
                if (!datesToSync.Contains(recordTime.Date)) continue;

                allPunches.Add((p.EnrollNumber, recordTime));
                matched++;
            }
            return matched;
        }
    }
}
