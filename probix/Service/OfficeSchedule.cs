using Microsoft.EntityFrameworkCore;
using ProBix.Data;

namespace ProBix.Service
{
    /// <summary>
    /// Office-time arithmetic driven by the Time Clock settings (office start/end, weekly off days)
    /// and the Holiday table. All wall-clock values are server-local time, like the other
    /// time-clock services. Only minutes that fall inside office hours on a working day count.
    /// </summary>
    public class OfficeSchedule
    {
        private const int MaxScanDays = 400;

        private readonly int _openMinute;
        private readonly int _closeMinute;
        private readonly HashSet<int> _offDays;
        private readonly HashSet<(int Month, int Day)> _recurringHolidays;
        private readonly HashSet<DateTime> _fixedHolidays;

        public double LeadFollowUpHours { get; }
        public double QueryFollowUpHours { get; }

        public OfficeSchedule(int openMinute, int closeMinute, IEnumerable<int> offDays,
            IEnumerable<(int Month, int Day)> recurringHolidays, IEnumerable<DateTime> fixedHolidays,
            double leadFollowUpHours, double queryFollowUpHours = 2)
        {
            // Unconfigured / inverted hours fall back to a full day so nothing ever loops forever.
            if (closeMinute <= openMinute) { openMinute = 0; closeMinute = 24 * 60; }
            _openMinute = openMinute;
            _closeMinute = closeMinute;
            _offDays = offDays.ToHashSet();
            _recurringHolidays = recurringHolidays.ToHashSet();
            _fixedHolidays = fixedHolidays.Select(d => d.Date).ToHashSet();
            LeadFollowUpHours = leadFollowUpHours;
            QueryFollowUpHours = queryFollowUpHours;
        }

        public static async Task<OfficeSchedule> LoadAsync(AppDbContext db, CancellationToken ct = default)
        {
            var settings = await db.TimeClockSettings.AsNoTracking().FirstOrDefaultAsync(ct);
            var holidays = await db.Holidays.AsNoTracking().ToListAsync(ct);

            // Holiday.Date uses the naive "UTC midnight == that calendar date" convention.
            var holidayDates = holidays
                .Select(h => (h.IsRecurringYearly, Date: DateTimeOffset.FromUnixTimeMilliseconds(h.Date).UtcDateTime.Date))
                .ToList();

            var hours = settings?.LeadFollowUpHours is > 0 ? settings.LeadFollowUpHours.Value : 3;

            return new OfficeSchedule(
                (int)(settings?.OfficeStartTime ?? 0),
                (int)(settings?.OfficeEndTime ?? 0),
                settings?.OffDay ?? new[] { 5, 6 },
                holidayDates.Where(h => h.IsRecurringYearly).Select(h => (h.Date.Month, h.Date.Day)),
                holidayDates.Where(h => !h.IsRecurringYearly).Select(h => h.Date),
                hours,
                settings?.QueryFollowUpHours is > 0 ? settings.QueryFollowUpHours.Value : 2);
        }

        public bool IsWorkingDay(DateTime date)
        {
            if (_offDays.Contains((int)date.DayOfWeek)) return false;
            if (_recurringHolidays.Contains((date.Month, date.Day))) return false;
            return !_fixedHolidays.Contains(date.Date);
        }

        private DateTime Open(DateTime day) => day.Date.AddMinutes(_openMinute);
        private DateTime Close(DateTime day) => day.Date.AddMinutes(_closeMinute);

        private DateTime NextWorkingOpen(DateTime afterDay)
        {
            var day = afterDay.Date.AddDays(1);
            for (var i = 0; i < MaxScanDays && !IsWorkingDay(day); i++) day = day.AddDays(1);
            return Open(day);
        }

        /// <summary>Office opening time on the first working day after <paramref name="day"/> (skips off days and holidays).</summary>
        public DateTime NextWorkingDayOpen(DateTime day) => NextWorkingOpen(day);

        /// <summary>Earliest moment at/after <paramref name="t"/> that lies inside office hours.</summary>
        public DateTime ClampToOfficeTime(DateTime t)
        {
            if (!IsWorkingDay(t)) return NextWorkingOpen(t);
            if (t < Open(t)) return Open(t);
            if (t >= Close(t)) return NextWorkingOpen(t);
            return t;
        }

        /// <summary>The instant that is <paramref name="minutes"/> office-minutes after <paramref name="start"/>.</summary>
        public DateTime AddOfficeMinutes(DateTime start, double minutes)
        {
            var cur = ClampToOfficeTime(start);
            var remaining = minutes;

            for (var i = 0; i < MaxScanDays; i++)
            {
                var available = (Close(cur) - cur).TotalMinutes;
                if (remaining <= available) return cur.AddMinutes(remaining);
                remaining -= available;
                cur = NextWorkingOpen(cur);
            }
            return cur;
        }

        /// <summary>Office-minutes elapsed between two instants (0 when <paramref name="to"/> is not after <paramref name="from"/>).</summary>
        public double OfficeMinutesBetween(DateTime from, DateTime to)
        {
            if (to <= from) return 0;

            double total = 0;
            var day = from.Date;
            for (var i = 0; i < MaxScanDays && day <= to.Date; i++, day = day.AddDays(1))
            {
                if (!IsWorkingDay(day)) continue;
                var s = Max(Open(day), from);
                var e = Min(Close(day), to);
                if (e > s) total += (e - s).TotalMinutes;
            }
            return total;
        }

        private static DateTime Max(DateTime a, DateTime b) => a > b ? a : b;
        private static DateTime Min(DateTime a, DateTime b) => a < b ? a : b;
    }
}
