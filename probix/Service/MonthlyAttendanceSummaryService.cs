using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Leave;

namespace ProBix.Service
{
    public class MonthlyAttendanceSummary
    {
        public int CalendarDays { get; set; }
        public int OffDays { get; set; }
        public int HolidayDays { get; set; }
        public int WorkingDays { get; set; }
        public decimal PresentDays { get; set; }
        public decimal PaidLeaveDays { get; set; }
        /// <summary>Approved leave whose LeaveType is unpaid — still leave (not absence) for attendance purposes, but still a no-pay day for payroll.</summary>
        public decimal UnpaidLeaveDays { get; set; }
        /// <summary>Days with no punch and no covering approved leave — true unexplained absence only.</summary>
        public decimal AbsentDays { get; set; }
        public int LateCount { get; set; }
        public decimal LateDeductionDays { get; set; }
        public int EarlyExitCount { get; set; }
        /// <summary>Punched in before office start time.</summary>
        public int EarlyInCount { get; set; }
        /// <summary>Punched out after office end time (+ grace) — the positive counterpart to EarlyExitCount.</summary>
        public int LateExitCount { get; set; }
    }

    /// <summary>
    /// Aggregates TimeClock + Leave + Holiday + TimeClockSettings into a per-employee,
    /// per-month summary. No equivalent server-side aggregation existed before this —
    /// every existing attendance screen reduces raw punch rows client-side, which
    /// doesn't work for a bulk, reproducible, auditable payroll run.
    /// </summary>
    public class MonthlyAttendanceSummaryService
    {
        private readonly AppDbContext _db;

        public MonthlyAttendanceSummaryService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<MonthlyAttendanceSummary> GetSummaryAsync(int userId, int month, int year)
        {
            var summaries = await GetSummaryForUsersAsync(new[] { userId }, month, year);
            return summaries[userId];
        }

        /// <summary>
        /// Same per-day rules as <see cref="GetSummaryAsync"/>, but for many users at once: settings
        /// and holidays are loaded once, and TimeClock/Leave rows for all requested users are fetched
        /// in two bulk queries instead of one query pair per user — needed for report/payroll screens
        /// that show every employee for a month rather than a single employee's page.
        /// </summary>
        public async Task<Dictionary<int, MonthlyAttendanceSummary>> GetSummaryForUsersAsync(IReadOnlyCollection<int> userIds, int month, int year)
        {
            var calendarDays = DateTime.DaysInMonth(year, month);

            var settings = await _db.TimeClockSettings.FirstOrDefaultAsync();
            var offDays = settings?.OffDay ?? new[] { 5, 6 };
            var officeStartMinutes = (int)(settings?.OfficeStartTime ?? 0);
            var lateGraceMinutes = settings?.LateGraceTime ?? 0;
            var allowedMinutes = officeStartMinutes + lateGraceMinutes;
            var officeEndMinutes = settings?.OfficeEndTime.HasValue == true ? (int)settings.OfficeEndTime.Value : (int?)null;
            var earlyExitGraceMinutes = settings?.EarlyExitGraceTime ?? 0;
            var earlyExitCutoffMinutes = officeEndMinutes.HasValue ? officeEndMinutes.Value - earlyExitGraceMinutes : (int?)null;
            var lateExitGraceMinutes = settings?.LateExitGraceTime ?? 0;
            var lateExitCutoffMinutes = officeEndMinutes.HasValue ? officeEndMinutes.Value + lateExitGraceMinutes : (int?)null;

            // Holidays — same recurring-vs-exact-date matching convention used by HolidayController/LeaveController.
            var allHolidays = await _db.Holidays.ToListAsync();
            var recurringHolidayDays = allHolidays
                .Where(h => h.IsRecurringYearly)
                .Select(h => DateTimeOffset.FromUnixTimeMilliseconds(h.Date).UtcDateTime)
                .Select(d => (d.Month, d.Day))
                .ToHashSet();

            var yearStart = new DateTimeOffset(year, 1, 1, 0, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds();
            var yearEnd = new DateTimeOffset(year + 1, 1, 1, 0, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds();
            var specificHolidayDates = allHolidays
                .Where(h => !h.IsRecurringYearly && h.Date >= yearStart && h.Date < yearEnd)
                .Select(h => DateTimeOffset.FromUnixTimeMilliseconds(h.Date).UtcDateTime.Date)
                .ToHashSet();

            // TimeClock punches are stored as true UTC instants (DateTimeOffset.UtcNow / server-local-offset
            // conversions), unlike Holiday/Leave dates which use a naive TimeSpan.Zero convention — so month
            // boundaries here must be anchored to local wall-clock midnight, not UTC midnight.
            var monthStartMs = new DateTimeOffset(new DateTime(year, month, 1)).ToUnixTimeMilliseconds();
            var monthEndMs = new DateTimeOffset(new DateTime(year, month, calendarDays)).ToUnixTimeMilliseconds() + 86_400_000L;

            // All requested users' punches for the month, grouped by user then keyed by local date
            // (one row per calendar day per user).
            var timeClocks = await _db.TimeClock
                .Where(t => userIds.Contains(t.UserId)
                    && ((t.ClockStartTime.HasValue && t.ClockStartTime >= monthStartMs && t.ClockStartTime < monthEndMs)
                     || (t.PreClockTime.HasValue && t.PreClockTime >= monthStartMs && t.PreClockTime < monthEndMs)))
                .ToListAsync();

            var presentDatesByUser = new Dictionary<int, Dictionary<DateTime, ProBix.Entity.TimeClock.TimeClock>>();
            foreach (var tc in timeClocks)
            {
                var punchMs = tc.ClockStartTime ?? tc.PreClockTime;
                if (!punchMs.HasValue) continue;
                var localPunch = DateTimeOffset.FromUnixTimeMilliseconds(punchMs.Value).LocalDateTime;
                if (!presentDatesByUser.TryGetValue(tc.UserId, out var byDate))
                    presentDatesByUser[tc.UserId] = byDate = new Dictionary<DateTime, ProBix.Entity.TimeClock.TimeClock>();
                byDate[localPunch.Date] = tc;
            }

            // Approved leave overlapping the month, joined to LeaveType.IsUnPaid — LeaveController.GetAllLeaves's
            // month/year filters are dead code, so this queries fresh rather than reusing that endpoint's logic.
            var overlappingLeaves = await _db.leaves
                .Include(l => l.LeaveType)
                .Where(l => userIds.Contains(l.UserId)
                    && l.Status == ELeaveStatusType.Approved
                    && l.StartDate.HasValue && l.EndDate.HasValue
                    && l.StartDate < monthEndMs && l.EndDate >= monthStartMs)
                .ToListAsync();
            var leavesByUser = overlappingLeaves.GroupBy(l => l.UserId).ToDictionary(g => g.Key, g => g.ToList());

            // A day that hasn't happened yet has no attendance to report — without this, every
            // remaining day of the current (in-progress) or a future month would fall through to
            // "no punch, no leave" and get counted as Absent, wildly inflating the count. Payroll
            // only ever runs for a fully completed past month, so this never affected it — the bug
            // only surfaced once the Attendance Report exposed Monthly Summary for the current month.
            var today = DateTime.Today;

            var results = new Dictionary<int, MonthlyAttendanceSummary>();

            foreach (var userId in userIds)
            {
                var presentDates = presentDatesByUser.GetValueOrDefault(userId, new Dictionary<DateTime, ProBix.Entity.TimeClock.TimeClock>());
                var userLeaves = leavesByUser.GetValueOrDefault(userId, new List<ProBix.Entity.Leave.Leave>());

                var summary = new MonthlyAttendanceSummary { CalendarDays = calendarDays };

                for (var day = 1; day <= calendarDays; day++)
                {
                    var date = new DateTime(year, month, day);
                    if (date > today) continue;

                    var isOffDay = offDays.Contains((int)date.DayOfWeek);
                    var isHoliday = !isOffDay && (recurringHolidayDays.Contains((date.Month, date.Day)) || specificHolidayDates.Contains(date));

                    if (isOffDay) { summary.OffDays++; continue; }
                    if (isHoliday) { summary.HolidayDays++; continue; }

                    summary.WorkingDays++;

                    // Bug fix: unlike Holiday dates (created via an explicit UTC-midnight helper, see
                    // calendar-date.util.ts), Leave start/end dates are saved from the browser's raw
                    // local Date.getTime() (leave-request.ts's dateToMs) — i.e. local-midnight instants,
                    // the same convention TimeClock punches use here (.LocalDateTime). Reading them back
                    // via .UtcDateTime.Date silently shifted every leave a day earlier in any timezone
                    // ahead of UTC, so the leave's real last day fell out of coverage and was miscounted
                    // as Absent instead of Leave.
                    var coveringLeave = userLeaves.FirstOrDefault(l =>
                        DateTimeOffset.FromUnixTimeMilliseconds(l.StartDate!.Value).LocalDateTime.Date <= date
                        && DateTimeOffset.FromUnixTimeMilliseconds(l.EndDate!.Value).LocalDateTime.Date >= date);

                    // A half-day leave means only one half of the day is "covered" — a morning leave
                    // means a later-than-usual punch-in is expected (not late); an afternoon leave
                    // means an earlier-than-usual punch-out is expected (not an early exit).
                    var morningLeaveCoversDay = coveringLeave != null && coveringLeave.IsPartialDay && coveringLeave.PartialDayPeriod == EPartialDayPeriod.Morning;
                    var afternoonLeaveCoversDay = coveringLeave != null && coveringLeave.IsPartialDay && coveringLeave.PartialDayPeriod == EPartialDayPeriod.Afternoon;

                    if (presentDates.TryGetValue(date, out var tc))
                    {
                        summary.PresentDays++;
                        var punchMs = tc.ClockStartTime ?? tc.PreClockTime!.Value;
                        var localPunch = DateTimeOffset.FromUnixTimeMilliseconds(punchMs).LocalDateTime;
                        var punchInMinutes = localPunch.Hour * 60 + localPunch.Minute;
                        if (punchInMinutes > allowedMinutes && !morningLeaveCoversDay) summary.LateCount++;
                        if (punchInMinutes < officeStartMinutes) summary.EarlyInCount++;

                        if (tc.ClockEndTime.HasValue)
                        {
                            var localPunchOut = DateTimeOffset.FromUnixTimeMilliseconds(tc.ClockEndTime.Value).LocalDateTime;
                            var punchOutMinutes = localPunchOut.Hour * 60 + localPunchOut.Minute;
                            if (earlyExitCutoffMinutes.HasValue && !afternoonLeaveCoversDay && punchOutMinutes < earlyExitCutoffMinutes.Value) summary.EarlyExitCount++;
                            if (lateExitCutoffMinutes.HasValue && punchOutMinutes > lateExitCutoffMinutes.Value) summary.LateExitCount++;
                        }

                        continue;
                    }

                    if (coveringLeave != null && coveringLeave.LeaveType?.IsUnPaid == false)
                    {
                        summary.PaidLeaveDays++;
                    }
                    else if (coveringLeave != null)
                    {
                        // Bug fix: an approved leave — even an unpaid-type one — is still authorized leave,
                        // not an unexplained absence. It still costs the employee a day's pay (see
                        // PayrollCalculationService, which folds this into the same deduction as AbsentDays),
                        // but must not be reported/flagged as "Absent" on the Attendance Report.
                        summary.UnpaidLeaveDays++;
                    }
                    else
                    {
                        summary.AbsentDays++;
                    }
                }

                var lateCountPerDeductionDay = settings?.LateCountPerDeductionDay ?? 3;
                summary.LateDeductionDays = Math.Floor(summary.LateCount / (decimal)lateCountPerDeductionDay);
                results[userId] = summary;
            }

            return results;
        }
    }
}
