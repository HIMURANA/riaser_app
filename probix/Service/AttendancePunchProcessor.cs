using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Auth;
using ProBix.Entity.TimeClock;

namespace ProBix.Service
{
    /// <summary>
    /// Shared "first punch of the day" logic, used by both <see cref="ZkTecoStreamService"/>
    /// (pulls from devices over TCP) and <see cref="ProBix.Controllers.IClockController"/>
    /// (receives pushes from devices in ADMS/Cloud mode) so the rule is defined once
    /// regardless of which transport delivered the punch:
    ///   - On first punch of the day  → create TimeClock with ClockStartTime only.
    ///   - Subsequent punches during  → ignored (ClockStartTime is never overwritten).
    ///   - ClockEndTime is set later by AttendanceCloseOutHelper, never here.
    /// </summary>
    internal static class AttendancePunchProcessor
    {
        public class ProcessResult
        {
            public bool AnyUpdates { get; set; }
            public List<TimeClock> TimeSheet { get; set; } = [];
        }

        public static async Task<ProcessResult> ProcessTodayPunchesAsync(
            AppDbContext db,
            IEnumerable<(string EnrollNumber, DateTime RecordTime)> punches,
            ILogger logger,
            string logPrefix,
            CancellationToken stoppingToken = default)
        {
            var result = new ProcessResult();

            var today = DateTime.Now.Date;
            var todayPunches = punches.Where(p => p.RecordTime.Date == today).ToList();
            if (todayPunches.Count == 0) return result;

            var byUser = todayPunches
                .GroupBy(p => p.EnrollNumber)
                .ToList();

            var dayStart = new DateTimeOffset(today).ToUnixTimeMilliseconds();
            var dayEnd = new DateTimeOffset(today.AddDays(1)).ToUnixTimeMilliseconds();

            bool anyUpdates = false;
            foreach (var group in byUser)
            {
                if (stoppingToken.IsCancellationRequested) break;
                try
                {
                    bool updated = await ProcessFirstPunchAsync(db, group.Key, group.Min(p => p.RecordTime), dayStart, dayEnd, logger, logPrefix);
                    if (updated) anyUpdates = true;
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "{Prefix}: Error saving punch for enroll# {EnrollNumber}", logPrefix, group.Key);
                }
            }

            result.AnyUpdates = anyUpdates;
            if (anyUpdates)
            {
                result.TimeSheet = await db.Set<TimeClock>()
                    .Where(tc => tc.ClockStartTime.HasValue && tc.ClockStartTime >= dayStart && tc.ClockStartTime < dayEnd)
                    .Include(tc => tc.TimeClockEvents)
                    .ToListAsync(stoppingToken);
            }

            return result;
        }

        // ── Store first punch only — never overwrite ─────────────────────────

        private static async Task<bool> ProcessFirstPunchAsync(
            AppDbContext db,
            string enrollNumber,
            DateTime firstPunch,
            long dayStart,
            long dayEnd,
            ILogger logger,
            string logPrefix)
        {
            // Find matching user by EmployeeId
            var user = await db.Set<User>().FirstOrDefaultAsync(u =>
                u.EmployeeId == enrollNumber);

            if (user == null)
            {
                logger.LogDebug("{Prefix}: No user for enroll# {EnrollNumber}", logPrefix, enrollNumber);
                return false;
            }

            // Check if TimeClock already exists for today
            var existing = await db.Set<TimeClock>().FirstOrDefaultAsync(tc =>
                tc.UserId == user.Id &&
                tc.ClockStartTime.HasValue &&
                tc.ClockStartTime >= dayStart &&
                tc.ClockStartTime < dayEnd);

            if (existing != null)
            {
                // Already have a clock-in for today — do NOT overwrite
                return false;
            }

            // Any open TimeClock from a past day is left as-is here — AttendanceCloseOutHelper
            // (via MidnightSyncService / the daily catch-up) is responsible for closing those out
            // using real device punch data, and leaves it open rather than guessing if none is found.

            // Cancel any pending ClockIn or PreClockIn requests for today since physical device took over
            var pendingRequests = await db.Set<ManualPunchRequest>()
                .Where(r => r.UserId == user.Id && r.Status == EPunchRequestStatus.Pending && r.RequestTime >= dayStart && r.RequestTime < dayEnd
                            && (r.RequestType == EManualPunchRequestType.ClockIn || r.RequestType == EManualPunchRequestType.PreClockIn))
                .ToListAsync();

            foreach (var req in pendingRequests)
            {
                req.Status = EPunchRequestStatus.Cancelled;
            }

            // First punch of the day — store ClockStartTime only
            var clockStartUnix = new DateTimeOffset(firstPunch).ToUnixTimeMilliseconds();
            var newTimeClock = new TimeClock
            {
                UserId = user.Id,
                ClockStartTime = clockStartUnix,
                ClockEndTime = null,  // Set by MidnightSyncService at 11:00 PM
                TotalClockDuration = null
            };

            await db.Set<TimeClock>().AddAsync(newTimeClock);
            await db.SaveChangesAsync();

            logger.LogInformation(
                "{Prefix}: ✅ Clock-in stored for user {UserId} ({Name}) at {PunchTime}",
                logPrefix, user.Id, user.Name, firstPunch);

            return true;
        }
    }
}
