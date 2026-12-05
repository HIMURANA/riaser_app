using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Leave;
using System.Globalization;

namespace ProBix.Service
{
    public record LeaveBalanceItem(int BalanceId, int LeaveTypeId, decimal Allocated, decimal Used, decimal Remaining, LeaveType LeaveType);

    /// A day the employee worked on a weekly off day or a public holiday, and the roster credit it earned.
    public record RosterDuty(string Date, int Year, int Month, long InMs, long OutMs, decimal Hours, decimal Credit, string Kind, string? HolidayName, bool InCarryWindow);

    /// One calendar month of the roster ledger.
    /// Earned = credit from duty days in the month; CarriedIn = last-week days brought over from the previous month;
    /// Used = approved + pending roster leave dated in the month; Available = what can still be taken in the month;
    /// Expired = unused days lost at month end; CarriedOut = unused last-week days moving to the next month.
    public record RosterMonth(int Year, int Month, decimal Earned, decimal CarriedIn, decimal Used, decimal Available, decimal Expired, decimal CarriedOut, bool IsCurrent, bool IsPast);

    public class RosterRules
    {
        public bool MonthlyLimit { get; set; }
        public bool CarryLastWeek { get; set; }
        public int CarryDays { get; set; } = 7;
        public decimal HalfDayHours { get; set; } = 4m;
        public decimal FullDayHours { get; set; } = 6m;
    }

    public class RosterLedger
    {
        public RosterRules Rules { get; set; } = new();
        public List<RosterDuty> Duties { get; set; } = new();
        public List<RosterMonth> Months { get; set; } = new();
        public decimal TotalEarned => Duties.Sum(d => d.Credit);
    }

    public record LeaveTakenEntry(int Id, long? StartMs, long? EndMs, decimal Days, string Status, bool IsPartialDay, string? PartialPeriod, string? Reason, long? RequestedAt, long? DecidedAt, string? Note);

    public record LeaveBalanceDetails(LeaveBalanceItem Item, bool IsOverride, List<LeaveTakenEntry> Leaves, decimal PendingDays, RosterLedger? Roster);

    public record RosterRequestCheck(bool Allowed, string? Message, decimal Available);

    /// Leave balances per "leave year". Every year starts fresh: allowances are restored, and only leave taken inside
    /// that year counts as used. One calculation shared by the balance screen and the leave-request check, so what an
    /// employee sees is exactly what is enforced.
    ///
    /// The leave year is the calendar year unless Leave:YearStartMonth says otherwise (e.g. 7 = July–June, labelled by
    /// the year it starts in). A leave that spans the year end counts in the year it starts. No carry-forward, except the
    /// optional roster rule below.
    ///
    /// Roster leave is earned by working on an off day / holiday (see Time Clock Settings for the hours). With
    /// "monthly limit" on, roster days must be used in the month they were earned; with "carry last week" also on, days
    /// earned in the last N days of a month can be used in the next month too. The balance card still shows the whole
    /// year's earned/used so employees can track it; the monthly ledger decides what can actually be requested.
    public interface ILeaveBalanceService
    {
        int LeaveYearOf(DateTime utcDate);

        /// Leave year of a stored leave date (the app stores local-midnight dates as ms, hence the half-day shift
        /// used throughout the leave code to land on the intended calendar date).
        int LeaveYearOfMs(long ms);

        (DateTime Start, DateTime End) Period(int leaveYear);

        Task<List<LeaveBalanceItem>> GetAsync(int userId, int leaveYear);

        /// Roster duty days, monthly earned / carried / used / expired figures for one leave year.
        Task<RosterLedger> GetRosterLedgerAsync(int userId, int leaveYear);

        /// Can this roster leave (dateMs, days) be requested? Always allowed while the monthly limit is off.
        Task<RosterRequestCheck> CheckRosterRequestAsync(int userId, long dateMs, decimal days);

        /// Everything behind one balance card: how the balance is made up, the leaves taken, and the roster ledger.
        Task<LeaveBalanceDetails?> GetDetailsAsync(int userId, int leaveTypeId, int leaveYear);
    }

    public class LeaveBalanceService : ILeaveBalanceService
    {
        private const long HalfDayMs = 43_200_000;

        private readonly AppDbContext _db;
        private readonly IConfiguration _config;

        public LeaveBalanceService(AppDbContext db, IConfiguration config)
        {
            _db = db;
            _config = config;
        }

        private int StartMonth => int.TryParse(_config["Leave:YearStartMonth"], out var m) && m is >= 1 and <= 12 ? m : 1;

        /// Hours the office is ahead of UTC (Bangladesh = 6). Punch times are stored as UTC ms; the working day is the local one.
        private double UtcOffsetHours => double.TryParse(_config["Leave:UtcOffsetHours"], NumberStyles.Float, CultureInfo.InvariantCulture, out var h) ? h : 6d;

        private DateTime LocalOf(long utcMs) => DateTimeOffset.FromUnixTimeMilliseconds(utcMs).UtcDateTime.AddHours(UtcOffsetHours);

        public int LeaveYearOf(DateTime utcDate) => utcDate.Month >= StartMonth ? utcDate.Year : utcDate.Year - 1;

        public int LeaveYearOfMs(long ms) => LeaveYearOf(DateTimeOffset.FromUnixTimeMilliseconds(ms + HalfDayMs).UtcDateTime);

        public (DateTime Start, DateTime End) Period(int leaveYear)
        {
            var start = new DateTime(leaveYear, StartMonth, 1, 0, 0, 0, DateTimeKind.Utc);
            return (start, start.AddYears(1));
        }

        public async Task<List<LeaveBalanceItem>> GetAsync(int userId, int leaveYear)
        {
            var (start, end) = Period(leaveYear);
            var startMs = new DateTimeOffset(start).ToUnixTimeMilliseconds();
            var endMs = new DateTimeOffset(end).ToUnixTimeMilliseconds();

            var leaveTypes = await _db.LeaveTypes.AsNoTracking().ToListAsync();

            // Stored balances are overrides for one specific leave year (HR adjustments, pro-rated starting leave).
            var explicitBalances = (await _db.LeaveBalances.AsNoTracking()
                    .Where(b => b.UserId == userId && b.Year == leaveYear)
                    .ToListAsync())
                .GroupBy(b => b.LeaveTypeId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(b => b.Id).First());

            // Approved leave taken in this leave year.
            var usedLeaves = await _db.leaves.AsNoTracking()
                .Where(l => l.UserId == userId && l.Status == ELeaveStatusType.Approved
                            && l.StartDate != null && l.StartDate + HalfDayMs >= startMs && l.StartDate + HalfDayMs < endMs)
                .GroupBy(l => l.LeaveTypeId)
                .Select(g => new { LeaveTypeId = g.Key, UsedDays = g.Sum(l => l.TotalLeaveDurationDays ?? 0) })
                .ToDictionaryAsync(x => x.LeaveTypeId, x => x.UsedDays);

            var specialPunchCredit = leaveTypes.Any(t => t.IsRoaster) ? (await GetRosterLedgerAsync(userId, leaveYear)).TotalEarned : 0m;

            var result = new List<LeaveBalanceItem>();
            foreach (var lt in leaveTypes)
            {
                // Default: the type's yearly maximum (365 when unlimited), restored every leave year.
                decimal allocated = lt.MaxDaysAllowed ?? 365m;

                // Roster leave is earned: its maximum plus credit for hours worked on off-days/holidays this year.
                if (lt.IsRoaster) allocated = (lt.MaxDaysAllowed ?? 0) + specialPunchCredit;

                var balanceId = 0;
                if (explicitBalances.TryGetValue(lt.Id, out var balance))
                {
                    allocated = balance.AllocatedLeaveDays;
                    balanceId = balance.Id;
                }

                var used = usedLeaves.TryGetValue(lt.Id, out var u) ? u : 0m;
                result.Add(new LeaveBalanceItem(balanceId, lt.Id, allocated, used, allocated - used, lt));
            }

            return result;
        }

        // ── Roster ledger ────────────────────────────────────────────────────────────────────────────

        private async Task<RosterRules> LoadRulesAsync()
        {
            var s = await _db.TimeClockSettings.AsNoTracking().FirstOrDefaultAsync();
            var full = s?.RosterFullDayMinHours ?? 6m;
            return new RosterRules
            {
                MonthlyLimit = s?.RosterMonthlyLimit ?? false,
                CarryLastWeek = s?.RosterCarryLastWeek ?? false,
                CarryDays = Math.Clamp(s?.RosterCarryDays ?? 7, 1, 28),
                FullDayHours = full,
                HalfDayHours = Math.Min(s?.RosterHalfDayMinHours ?? 4m, full)
            };
        }

        public async Task<RosterLedger> GetRosterLedgerAsync(int userId, int leaveYear)
        {
            var rules = await LoadRulesAsync();
            var settings = await _db.TimeClockSettings.AsNoTracking().FirstOrDefaultAsync();
            var offDays = settings?.OffDay ?? new[] { 5, 6 }; // default Friday, Saturday

            var (yearStart, yearEnd) = Period(leaveYear);
            // Two earlier months are replayed so days carried into the first month of the year are known.
            var warmStart = yearStart.AddMonths(-2);

            // Holidays: recurring ones by (month, day), single ones by date.
            var recurring = new Dictionary<(int Month, int Day), string>();
            var specific = new Dictionary<DateTime, string>();
            foreach (var h in await _db.Holidays.AsNoTracking().ToListAsync())
            {
                var d = DateTimeOffset.FromUnixTimeMilliseconds(h.Date + HalfDayMs).UtcDateTime;
                if (h.IsRecurringYearly) recurring[(d.Month, d.Day)] = h.Name;
                else specific[d.Date] = h.Name;
            }

            // Completed shifts, grouped by the local working day.
            var fromMs = new DateTimeOffset(warmStart).ToUnixTimeMilliseconds() - 86_400_000;
            var toMs = new DateTimeOffset(yearEnd).ToUnixTimeMilliseconds() + 86_400_000;
            var punches = await _db.TimeClock.AsNoTracking()
                .Where(t => t.UserId == userId && t.ClockStartTime.HasValue && t.ClockEndTime.HasValue && t.ClockStartTime >= fromMs && t.ClockStartTime < toMs)
                .Select(t => new { Start = t.ClockStartTime!.Value, End = t.ClockEndTime!.Value })
                .ToListAsync();

            var allDuties = new List<RosterDuty>();
            foreach (var day in punches.Where(p => p.End > p.Start).GroupBy(p => LocalOf(p.Start).Date))
            {
                var date = day.Key;
                if (date < warmStart || date >= yearEnd) continue;

                string? kind = null;
                string? holidayName = null;
                if (offDays.Contains((int)date.DayOfWeek)) kind = "off_day";
                else if (recurring.TryGetValue((date.Month, date.Day), out var rn) || specific.TryGetValue(date, out rn))
                {
                    kind = "holiday";
                    holidayName = rn;
                }
                if (kind == null) continue;

                var hours = day.Sum(p => (p.End - p.Start) / 3_600_000m);
                var credit = hours >= rules.FullDayHours ? 1m : hours >= rules.HalfDayHours ? 0.5m : 0m;
                var inCarryWindow = date.Day > DateTime.DaysInMonth(date.Year, date.Month) - rules.CarryDays;
                allDuties.Add(new RosterDuty(date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), date.Year, date.Month,
                    day.Min(p => p.Start), day.Max(p => p.End), Math.Round(hours, 2), credit, kind, holidayName, inCarryWindow));
            }

            // Roster leave already taken or waiting for approval, by the month of the leave date.
            var leaveRows = await _db.leaves.AsNoTracking()
                .Where(l => l.UserId == userId && l.LeaveType!.IsRoaster
                            && (l.Status == ELeaveStatusType.Approved || l.Status == ELeaveStatusType.Pending)
                            && (l.StartDate ?? l.RoasterDate) != null
                            && (l.StartDate ?? l.RoasterDate) >= fromMs && (l.StartDate ?? l.RoasterDate) < toMs)
                .Select(l => new { Ms = (l.StartDate ?? l.RoasterDate)!.Value, Days = l.TotalLeaveDurationDays ?? 1m })
                .ToListAsync();
            var usedByMonth = leaveRows
                .Select(l => new { D = DateTimeOffset.FromUnixTimeMilliseconds(l.Ms + HalfDayMs).UtcDateTime, l.Days })
                .GroupBy(x => (x.D.Year, x.D.Month))
                .ToDictionary(g => g.Key, g => g.Sum(x => x.Days));

            // Replay month by month.
            var today = LocalOf(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            var months = new List<RosterMonth>();
            decimal carryIn = 0m;
            for (var m = warmStart; m < yearEnd; m = m.AddMonths(1))
            {
                var inMonth = allDuties.Where(d => d.Year == m.Year && d.Month == m.Month).ToList();
                var earned = inMonth.Sum(d => d.Credit);
                var lastWeek = inMonth.Where(d => d.InCarryWindow).Sum(d => d.Credit);
                var normal = earned - lastWeek;
                usedByMonth.TryGetValue((m.Year, m.Month), out var used);
                var isPast = (m.Year, m.Month).CompareTo((today.Year, today.Month)) < 0;
                var isCurrent = m.Year == today.Year && m.Month == today.Month;

                decimal available, expired = 0m, carryOut = 0m;
                if (!rules.MonthlyLimit)
                {
                    carryIn = 0m;
                    available = Math.Max(0m, earned - used);
                }
                else
                {
                    // Spend what expires first: carried-in days, then ordinary days, last the days that could still carry on.
                    var left = used;
                    var fromCarry = Math.Min(left, carryIn); left -= fromCarry;
                    var fromNormal = Math.Min(left, normal); left -= fromNormal;
                    var fromLast = Math.Min(left, lastWeek);
                    available = Math.Max(0m, carryIn + earned - used);

                    var leftLast = lastWeek - fromLast;
                    carryOut = rules.CarryLastWeek ? leftLast : 0m;
                    var leftOver = (carryIn - fromCarry) + (normal - fromNormal) + (rules.CarryLastWeek ? 0m : leftLast);
                    expired = isPast ? leftOver : 0m;
                }

                if (m >= yearStart)
                    months.Add(new RosterMonth(m.Year, m.Month, earned, carryIn, used, available, expired, carryOut, isCurrent, isPast));

                carryIn = rules.MonthlyLimit && rules.CarryLastWeek ? carryOut : 0m;
            }

            return new RosterLedger
            {
                Rules = rules,
                Duties = allDuties.Where(d => new DateTime(d.Year, d.Month, 1) >= yearStart.Date && new DateTime(d.Year, d.Month, 1) < yearEnd.Date).OrderBy(d => d.Date).ToList(),
                Months = months
            };
        }

        public async Task<RosterRequestCheck> CheckRosterRequestAsync(int userId, long dateMs, decimal days)
        {
            var rules = await LoadRulesAsync();
            if (!rules.MonthlyLimit) return new RosterRequestCheck(true, null, 0m);

            var d = DateTimeOffset.FromUnixTimeMilliseconds(dateMs + HalfDayMs).UtcDateTime;
            var ledger = await GetRosterLedgerAsync(userId, LeaveYearOf(d));
            var month = ledger.Months.FirstOrDefault(x => x.Year == d.Year && x.Month == d.Month);
            var label = new DateTime(d.Year, d.Month, 1).ToString("MMMM yyyy", CultureInfo.InvariantCulture);
            var carryNote = rules.CarryLastWeek ? $" Days earned in the last {rules.CarryDays} days of a month can also be used in the next month." : string.Empty;

            if (month != null && month.IsPast)
                return new RosterRequestCheck(false, $"{label} has ended. Roster days must be used in the month they are earned, so its unused days have expired.{carryNote}", 0m);

            var available = month?.Available ?? 0m;
            if (days > available)
                return new RosterRequestCheck(false, $"Not enough roster balance for {label}. Roster days must be used in the month they are earned.{carryNote} Available for {label}: {available} day(s); requested {days} day(s).", available);

            return new RosterRequestCheck(true, null, available);
        }

        // ── Details for one leave type ───────────────────────────────────────────────────────────────

        public async Task<LeaveBalanceDetails?> GetDetailsAsync(int userId, int leaveTypeId, int leaveYear)
        {
            var item = (await GetAsync(userId, leaveYear)).FirstOrDefault(i => i.LeaveTypeId == leaveTypeId);
            if (item == null) return null;

            var (start, end) = Period(leaveYear);
            var startMs = new DateTimeOffset(start).ToUnixTimeMilliseconds();
            var endMs = new DateTimeOffset(end).ToUnixTimeMilliseconds();

            var rows = await _db.leaves.AsNoTracking()
                .Where(l => l.UserId == userId && l.LeaveTypeId == leaveTypeId
                            && (l.StartDate ?? l.RoasterDate) != null
                            && (l.StartDate ?? l.RoasterDate) + HalfDayMs >= startMs && (l.StartDate ?? l.RoasterDate) + HalfDayMs < endMs)
                .OrderByDescending(l => l.StartDate ?? l.RoasterDate)
                .ToListAsync();

            var leaves = rows.Select(l => new LeaveTakenEntry(
                l.Id, l.StartDate ?? l.RoasterDate, l.EndDate ?? l.RoasterDate, l.TotalLeaveDurationDays ?? 0m, l.Status.ToString(),
                l.IsPartialDay, l.PartialDayPeriod?.ToString(), l.Reason, l.CreatedAt,
                l.Status == ELeaveStatusType.Approved ? l.ApprovedAt : l.Status == ELeaveStatusType.Rejected ? l.RejectedAt : null,
                l.Status == ELeaveStatusType.Approved ? l.ApprovedNote : l.Status == ELeaveStatusType.Rejected ? l.RejectedNote : null)).ToList();

            var pending = rows.Where(l => l.Status == ELeaveStatusType.Pending).Sum(l => l.TotalLeaveDurationDays ?? 0m);
            var roster = item.LeaveType.IsRoaster ? await GetRosterLedgerAsync(userId, leaveYear) : null;

            return new LeaveBalanceDetails(item, item.BalanceId > 0, leaves, pending, roster);
        }
    }
}
