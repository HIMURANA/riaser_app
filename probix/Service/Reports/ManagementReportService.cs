using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Lead;
using ProBix.Entity.Leave;
using ProBix.Entity.Payroll;
using ProBix.Entity.Product;
using ProBix.Entity.Sale;
using ProBix.Entity.Submission;
using ProBix.Entity.TimeClock;
using ProBix.Service.Access;
using System.Globalization;

namespace ProBix.Service.Reports
{
    public interface IManagementReportService
    {
        Task<ManagementReportData> BuildAsync(ReportPeriod period, DateTime? from, DateTime? to, int? branchId, IReadOnlyCollection<string>? sections, CancellationToken ct = default);
    }

    /// <summary>
    /// Builds the management report: one pass over the database for a period, shaped as generic sections (tiles + tables)
    /// that the PDF generator and the on-screen preview both render. It reads the database directly and does not call the
    /// report controllers, so those stay untouched. Every section is built each time because the executive summary and the
    /// employee scorecard combine numbers from all of them; the requested sections are filtered at the end.
    /// </summary>
    public class ManagementReportService : IManagementReportService
    {
        private const int MaxRangeDays = 366;
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        private readonly AppDbContext _db;

        public ManagementReportService(AppDbContext db) => _db = db;

        // ---------------------------------------------------------------- period + context

        public static (DateTime From, DateTime To, string Label) ResolvePeriod(ReportPeriod period, DateTime? from, DateTime? to)
        {
            var today = DateTime.Today;
            DateTime f, t;
            switch (period)
            {
                case ReportPeriod.Daily:
                    f = t = (from ?? to ?? today).Date;
                    break;
                case ReportPeriod.Weekly:
                    t = (to ?? from ?? today).Date;
                    f = t.AddDays(-6);
                    break;
                case ReportPeriod.Monthly:
                    var anchor = (from ?? to ?? today).Date;
                    f = new DateTime(anchor.Year, anchor.Month, 1);
                    t = f.AddMonths(1).AddDays(-1);
                    if (t > today) t = today;
                    break;
                default:
                    if (from == null) throw new ReportRequestException("Start date is required for a custom range.");
                    f = from.Value.Date;
                    t = (to ?? today).Date;
                    break;
            }
            if (f > t) throw new ReportRequestException("Start date cannot be after end date.");
            if (t > today) throw new ReportRequestException("End date cannot be in the future.");
            if ((t - f).TotalDays > MaxRangeDays) throw new ReportRequestException($"Date range cannot be longer than {MaxRangeDays} days.");

            string D(DateTime d) => d.ToString("dd MMM yyyy", Inv);
            var label = period switch
            {
                ReportPeriod.Daily => $"Daily report - {f.ToString("dddd, dd MMM yyyy", Inv)}",
                ReportPeriod.Weekly => $"Weekly report - {D(f)} to {D(t)}",
                ReportPeriod.Monthly => $"Monthly report - {f.ToString("MMMM yyyy", Inv)}" + (t < f.AddMonths(1).AddDays(-1) ? " (month to date)" : ""),
                _ => f == t ? $"Custom report - {D(f)}" : $"Custom report - {D(f)} to {D(t)}"
            };
            return (f, t, label);
        }

        private sealed class Emp
        {
            public int Id; public string Name = ""; public string? Code; public int? BranchId; public int RoleId;
            public string Role = ""; public int? Dept; public int Level; public long? Joining;
        }

        private sealed class AttRow
        {
            public int WorkingDays, Present, Late, Absent, Leave, EarlyExit;
            public string? In, Out;
        }

        private sealed class Ctx
        {
            public DateTime From, To, PrevFrom, PrevTo;
            public long FromMs, ToMs, PrevFromMs, PrevToMs, NowMs;
            public int? BranchId;
            public Dictionary<int, Emp> Emps = new();
            // Role ids of the user pools the sections are built on (Access Rules in the Role Permission screen).
            public HashSet<int> SalesRoles = new(), ProductRoles = new(), CareRoles = new();
            public Dictionary<int, string> Branches = new();
            public Dictionary<int, string> Depts = new();
            public bool IsSingleDay => From == To;
            public int Days => (int)(To - From).TotalDays + 1;

            // facts shared between sections (filled by the section builders, read by the scorecard and the summary)
            public Dictionary<int, AttRow> Att = new();
            public Dictionary<int, decimal> LeaveDays = new();
            public Dictionary<int, (int Deals, decimal Commission)> SalesBy = new();
            public Dictionary<int, int> LeadsAssigned = new();
            public Dictionary<int, int> FollowUpsDone = new();
            public Dictionary<int, int> Listings = new();
            public Dictionary<int, int> QueriesHandled = new();
            public Dictionary<int, int> QueriesConverted = new();

            public string BranchName(int? id) => id.HasValue && Branches.TryGetValue(id.Value, out var n) ? n : "-";
            public string EmpName(int? id) => id.HasValue && Emps.TryGetValue(id.Value, out var e) ? e.Name : id.HasValue ? $"User {id}" : "Unassigned";
        }

        private static long Ms(DateTime local) => new DateTimeOffset(local).ToUnixTimeMilliseconds();
        private static DateTime Local(long ms) => DateTimeOffset.FromUnixTimeMilliseconds(ms).LocalDateTime;

        // ---------------------------------------------------------------- formatting

        private static string N(decimal v) => v.ToString("N0", Inv);
        private static string N(long v) => v.ToString("N0", Inv);
        private static string N(int v) => v.ToString("N0", Inv);
        private static string Money(decimal v) => "BDT " + v.ToString("N0", Inv);
        private static string Usd(decimal v) => "USD " + v.ToString("N2", Inv);
        private static string Dec(double? v, string unit = "") => v.HasValue ? v.Value.ToString("0.#", Inv) + unit : "-";
        private static string Pct(double part, double whole) => whole > 0 ? (part * 100.0 / whole).ToString("0.#", Inv) + "%" : "-";
        private static string Pct(int part, int whole) => Pct((double)part, (double)whole);
        private static double? Avg(IEnumerable<double> v) { var l = v.ToList(); return l.Count > 0 ? Math.Round(l.Average(), 1) : null; }

        private static string Mins(double? m)
        {
            if (!m.HasValue) return "-";
            if (m.Value < 90) return m.Value.ToString("0", Inv) + " min";
            if (m.Value < 60 * 36) return (m.Value / 60).ToString("0.#", Inv) + " h";
            return (m.Value / 1440).ToString("0.#", Inv) + " d";
        }

        /// <summary>"+12.5% vs previous period" and a tone (higher is better unless <paramref name="lowerIsBetter"/>).</summary>
        private static (string Note, string Tone) Vs(decimal cur, decimal prev, bool lowerIsBetter = false)
        {
            if (prev == 0) return cur == 0 ? ("No change vs previous period", "neutral") : ("New - none in previous period", "neutral");
            var pct = (cur - prev) / prev * 100m;
            if (Math.Abs(pct) < 0.05m) return ("No change vs previous period", "neutral");
            var up = pct > 0;
            var tone = up != lowerIsBetter ? "good" : "bad";
            return ($"{(up ? "+" : "")}{pct.ToString("0.#", Inv)}% vs previous period", tone);
        }

        private static string[] Row(params object?[] cells) => cells.Select(c => c?.ToString() ?? "-").ToArray();

        // ---------------------------------------------------------------- entry point

        public async Task<ManagementReportData> BuildAsync(ReportPeriod period, DateTime? from, DateTime? to, int? branchId,
            IReadOnlyCollection<string>? sections, CancellationToken ct = default)
        {
            var (f, t, label) = ResolvePeriod(period, from, to);
            var len = (t - f).Days + 1;
            var prevTo = f.AddDays(-1);
            var prevFrom = prevTo.AddDays(-(len - 1));

            var c = new Ctx
            {
                From = f, To = t, PrevFrom = prevFrom, PrevTo = prevTo, BranchId = branchId,
                FromMs = Ms(f), ToMs = Ms(t.AddDays(1)), PrevFromMs = Ms(prevFrom), PrevToMs = Ms(prevTo.AddDays(1)),
                NowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            };

            c.Branches = await _db.Branches.AsNoTracking().ToDictionaryAsync(b => b.Id, b => b.Name ?? $"Branch {b.Id}", ct);
            c.Depts = await _db.Departments.AsNoTracking().ToDictionaryAsync(d => d.Id, d => d.Name ?? $"Dept {d.Id}", ct);
            await LoadEmployeesAsync(c, ct);

            // only the company columns: keeps the report working even before the schedule columns are migrated
            var settings = await _db.Set<WhatsAppReportSettings>().AsNoTracking().Select(x => new { x.CompanyName, x.CompanyLogoUrl }).FirstOrDefaultAsync(ct);

            // order matters: attendance + leave first (the scorecard needs them), summary last (it needs everything)
            var attendance = await AttendanceAsync(c, ct);
            var leave = await LeaveAsync(c, ct);
            var sales = await SalesAsync(c, ct);
            var cost = await CostAsync(c, ct);
            var marketing = await MarketingAsync(c, ct);
            var leads = await LeadsAsync(c, ct);
            var owners = await OwnersAsync(c, ct);
            var collectors = await CollectorsAsync(c, ct);
            var care = await CustomerCareAsync(c, ct);
            var scorecard = ScorecardSection(c);
            var summary = SummarySection(c, sales, cost, marketing, leads, owners, attendance, leave, collectors, care);

            var all = new List<ReportSection> { summary, sales, cost, marketing, leads, owners, attendance, leave, collectors, care, scorecard };
            var wanted = sections is { Count: > 0 } ? sections.Select(s => s.Trim().ToLowerInvariant()).ToHashSet() : null;
            var picked = all.Where(s => s.Key == ReportSections.Summary || wanted == null || wanted.Contains(s.Key)).ToList();

            return new ManagementReportData
            {
                CompanyName = string.IsNullOrWhiteSpace(settings?.CompanyName) ? "ProBix" : settings!.CompanyName!,
                CompanyLogoUrl = settings?.CompanyLogoUrl,
                Period = period, PeriodLabel = label, From = f, To = t, PrevFrom = prevFrom, PrevTo = prevTo,
                BranchName = branchId.HasValue ? c.BranchName(branchId) : "All branches",
                GeneratedAt = DateTime.Now,
                Sections = picked
            };
        }

        private async Task LoadEmployeesAsync(Ctx c, CancellationToken ct)
        {
            var rows = await (from ur in _db.UserRoles.AsNoTracking()
                              where ur.User!.IsActive != false && ur.User.IsSuper != true
                              select new
                              {
                                  ur.UserId, ur.User.Name, Code = ur.User.EmployeeId, ur.BranchId, ur.RoleId,
                                  RoleName = ur.Role!.Name, Dept = ur.Role.DepartmentId, Level = ur.Role.AccessLevel, ur.User.JoiningDate
                              }).ToListAsync(ct);

            async Task<HashSet<int>> PoolAsync(params string[] keys) =>
                (await _db.MenuPermissions.AsNoTracking().Where(p => p.IsRead && keys.Contains(p.Menu!.ContentKey!)).Select(p => p.RoleId).ToListAsync(ct)).ToHashSet();
            c.SalesRoles = await PoolAsync(AccessKeys.PoolSalesAdvisor);
            c.ProductRoles = await PoolAsync(AccessKeys.PoolProductTeam);
            c.CareRoles = await PoolAsync(AccessKeys.PoolCustomerCare, AccessKeys.PoolQcSupervisor);

            foreach (var g in rows.GroupBy(r => r.UserId))
            {
                if (c.BranchId.HasValue && !g.Any(r => r.BranchId == c.BranchId)) continue;
                var r = g.OrderByDescending(x => x.Level).First();
                c.Emps[g.Key] = new Emp
                {
                    Id = g.Key, Name = r.Name ?? $"User {g.Key}", Code = r.Code,
                    BranchId = c.BranchId ?? r.BranchId, RoleId = r.RoleId, Role = r.RoleName ?? "-", Dept = r.Dept, Level = r.Level,
                    Joining = r.JoiningDate
                };
            }
        }

        private bool InScope(Ctx c, int? userId) => userId.HasValue && c.Emps.ContainsKey(userId.Value);

        // ---------------------------------------------------------------- attendance

        private async Task<ReportSection> AttendanceAsync(Ctx c, CancellationToken ct)
        {
            var ids = c.Emps.Keys.ToList();
            var settings = await _db.TimeClockSettings.AsNoTracking().FirstOrDefaultAsync(ct);
            var offDays = settings?.OffDay ?? new[] { 5, 6 };
            var startMin = (int)(settings?.OfficeStartTime ?? 0);
            var allowed = startMin + (settings?.LateGraceTime ?? 0);
            var endMin = settings?.OfficeEndTime.HasValue == true ? (int)settings.OfficeEndTime.Value : (int?)null;
            var earlyCut = endMin.HasValue ? endMin.Value - (settings?.EarlyExitGraceTime ?? 0) : (int?)null;

            var holidays = await _db.Holidays.AsNoTracking().ToListAsync(ct);
            var recurring = holidays.Where(h => h.IsRecurringYearly).Select(h => DateTimeOffset.FromUnixTimeMilliseconds(h.Date).UtcDateTime).Select(d => (d.Month, d.Day)).ToHashSet();
            var specific = holidays.Where(h => !h.IsRecurringYearly).Select(h => DateTimeOffset.FromUnixTimeMilliseconds(h.Date).UtcDateTime.Date).ToHashSet();

            var clocks = await _db.TimeClock.AsNoTracking()
                .Where(x => ids.Contains(x.UserId) &&
                    ((x.ClockStartTime.HasValue && x.ClockStartTime >= c.FromMs && x.ClockStartTime < c.ToMs) ||
                     (x.PreClockTime.HasValue && x.PreClockTime >= c.FromMs && x.PreClockTime < c.ToMs)))
                .ToListAsync(ct);
            var punches = new Dictionary<int, Dictionary<DateTime, TimeClock>>();
            foreach (var tc in clocks)
            {
                var ms = tc.ClockStartTime ?? tc.PreClockTime;
                if (!ms.HasValue) continue;
                if (!punches.TryGetValue(tc.UserId, out var byDate)) punches[tc.UserId] = byDate = new();
                byDate[Local(ms.Value).Date] = tc;
            }

            var leaves = await _db.leaves.AsNoTracking().Include(l => l.LeaveType)
                .Where(l => ids.Contains(l.UserId) && l.Status == ELeaveStatusType.Approved && l.StartDate.HasValue && l.EndDate.HasValue
                            && l.StartDate < c.ToMs && l.EndDate >= c.FromMs)
                .ToListAsync(ct);
            var leavesBy = leaves.GroupBy(l => l.UserId).ToDictionary(g => g.Key, g => g.ToList());

            var today = DateTime.Today;
            // Before the first punch ever recorded there is no attendance data, so those days must not read as absences.
            // A stray old punch must not count: tracking starts on the first day at least 3 different people punched.
            var early = await _db.TimeClock.AsNoTracking().Where(x => x.ClockStartTime != null || x.PreClockTime != null)
                .OrderBy(x => x.ClockStartTime ?? x.PreClockTime).Select(x => new { x.UserId, Ms = x.ClockStartTime ?? x.PreClockTime }).Take(3000).ToListAsync(ct);
            var trackingStart = early.GroupBy(x => Local(x.Ms!.Value).Date).OrderBy(g => g.Key).Where(g => g.Select(x => x.UserId).Distinct().Count() >= 3).Select(g => g.Key).FirstOrDefault();
            if (trackingStart == default) trackingStart = DateTime.MinValue;
            foreach (var e in c.Emps.Values)
            {
                var row = new AttRow();
                var joined = e.Joining.HasValue ? Local(e.Joining.Value < 10_000_000_000 ? e.Joining.Value * 1000 : e.Joining.Value).Date : (DateTime?)null;
                punches.TryGetValue(e.Id, out var mine);
                leavesBy.TryGetValue(e.Id, out var myLeaves);
                for (var d = c.From; d <= c.To && d <= today; d = d.AddDays(1))
                {
                    if (joined.HasValue && d < joined.Value) continue;
                    if (d < trackingStart) continue;
                    if (offDays.Contains((int)d.DayOfWeek)) continue;
                    if (recurring.Contains((d.Month, d.Day)) || specific.Contains(d)) continue;
                    row.WorkingDays++;

                    var cover = myLeaves?.FirstOrDefault(l => Local(l.StartDate!.Value).Date <= d && Local(l.EndDate!.Value).Date >= d);
                    var morningLeave = cover != null && cover.IsPartialDay && cover.PartialDayPeriod == EPartialDayPeriod.Morning;
                    var afternoonLeave = cover != null && cover.IsPartialDay && cover.PartialDayPeriod == EPartialDayPeriod.Afternoon;

                    if (mine != null && mine.TryGetValue(d, out var tc))
                    {
                        row.Present++;
                        var p = Local((tc.ClockStartTime ?? tc.PreClockTime)!.Value);
                        if (p.Hour * 60 + p.Minute > allowed && !morningLeave) row.Late++;
                        if (c.IsSingleDay) row.In = p.ToString("hh:mm tt", Inv);
                        if (tc.ClockEndTime.HasValue)
                        {
                            var o = Local(tc.ClockEndTime.Value);
                            if (earlyCut.HasValue && !afternoonLeave && o.Hour * 60 + o.Minute < earlyCut.Value) row.EarlyExit++;
                            if (c.IsSingleDay) row.Out = o.ToString("hh:mm tt", Inv);
                        }
                    }
                    else if (cover != null && !cover.IsPartialDay) row.Leave++;
                    else row.Absent++;
                }
                c.Att[e.Id] = row;
            }

            // leave days inside the period (working days only; a half day counts 0.5)
            foreach (var l in leaves)
            {
                var days = 0m;
                var s = Local(l.StartDate!.Value).Date; var en = Local(l.EndDate!.Value).Date;
                for (var d = s < c.From ? c.From : s; d <= en && d <= c.To; d = d.AddDays(1))
                {
                    if (offDays.Contains((int)d.DayOfWeek) || recurring.Contains((d.Month, d.Day)) || specific.Contains(d)) continue;
                    days += l.IsPartialDay ? 0.5m : 1m;
                }
                c.LeaveDays[l.UserId] = c.LeaveDays.GetValueOrDefault(l.UserId) + days;
            }

            var sec = new ReportSection { Key = ReportSections.Attendance, Title = "Attendance" };
            var all = c.Att.Values.ToList();
            var emps = c.Emps.Count;
            var wd = all.Count > 0 ? all.Max(a => a.WorkingDays) : 0;
            var present = all.Sum(a => a.Present); var late = all.Sum(a => a.Late); var absent = all.Sum(a => a.Absent); var onLeave = all.Sum(a => a.Leave);
            var possible = all.Sum(a => a.WorkingDays - a.Leave);
            var rate = possible > 0 ? present * 100.0 / possible : (double?)null;

            sec.Intro = $"{emps} active employees, {wd} working day(s) in the period. Late = first punch after office start + grace time. Absent = no punch and no approved leave.";
            sec.Tiles.Add(new ReportTile("Employees", N(emps)));
            sec.Tiles.Add(new ReportTile("Attendance rate", rate.HasValue ? rate.Value.ToString("0.#", Inv) + "%" : "-", "Present / (working days - leave)", rate >= 90 ? "good" : rate >= 75 ? "warn" : "bad"));
            sec.Tiles.Add(new ReportTile(c.IsSingleDay ? "Present today" : "Present days", N(present)));
            sec.Tiles.Add(new ReportTile(c.IsSingleDay ? "Late" : "Late arrivals", N(late), null, late > 0 ? "warn" : "good"));
            sec.Tiles.Add(new ReportTile(c.IsSingleDay ? "Absent" : "Absent days", N(absent), null, absent > 0 ? "bad" : "good"));
            sec.Tiles.Add(new ReportTile(c.IsSingleDay ? "On leave" : "Leave days", N(onLeave)));

            // by department
            sec.Tables.Add(new ReportTable
            {
                Title = "By department",
                Columns = new[] { "Department", "Employees", "Present", "Late", "Absent", "Leave", "Attendance %" },
                Rows = c.Emps.Values.GroupBy(e => e.Dept).OrderBy(g => g.Key).Select(g =>
                {
                    var a = g.Select(e => c.Att[e.Id]).ToList();
                    var pos = a.Sum(x => x.WorkingDays - x.Leave);
                    return Row(g.Key.HasValue ? c.Depts.GetValueOrDefault(g.Key.Value, "-") : "No department", g.Count(), a.Sum(x => x.Present), a.Sum(x => x.Late), a.Sum(x => x.Absent), a.Sum(x => x.Leave), Pct(a.Sum(x => x.Present), pos));
                }).ToList()
            });

            // by employee, exceptions first
            if (c.IsSingleDay)
            {
                sec.Tables.Add(new ReportTable
                {
                    Title = "Every employee today", TextColumns = 4, Note = "Status: On time, Late, On leave, Absent.",
                    Columns = new[] { "Employee", "Role", "Branch", "Status", "Punch in", "Punch out" },
                    Rows = c.Emps.Values.OrderBy(e => StatusRank(c.Att[e.Id])).ThenBy(e => e.Name)
                        .Select(e => { var a = c.Att[e.Id]; return Row(e.Name, e.Role, c.BranchName(e.BranchId), DayStatus(a), a.In ?? "-", a.Out ?? "-"); }).ToList()
                });
            }
            else
            {
                sec.Tables.Add(new ReportTable
                {
                    Title = "Every employee (most exceptions first)", TextColumns = 3,
                    Columns = new[] { "Employee", "Role", "Branch", "Working days", "Present", "Late", "Absent", "Leave", "Early exit", "Attendance %" },
                    Rows = c.Emps.Values.OrderByDescending(e => c.Att[e.Id].Absent * 3 + c.Att[e.Id].Late).ThenBy(e => e.Name)
                        .Select(e => { var a = c.Att[e.Id]; return Row(e.Name, e.Role, c.BranchName(e.BranchId), a.WorkingDays, a.Present, a.Late, a.Absent, a.Leave, a.EarlyExit, Pct(a.Present, a.WorkingDays - a.Leave)); }).ToList()
                });
            }

            var worstLate = c.Emps.Values.Where(e => c.Att[e.Id].Late > 0).OrderByDescending(e => c.Att[e.Id].Late).Take(3).ToList();
            if (worstLate.Count > 0) sec.Highlights.Add("Most late arrivals: " + string.Join(", ", worstLate.Select(e => $"{e.Name} ({c.Att[e.Id].Late})")) + ".");
            var worstAbs = c.Emps.Values.Where(e => c.Att[e.Id].Absent > 0).OrderByDescending(e => c.Att[e.Id].Absent).Take(3).ToList();
            if (worstAbs.Count > 0) sec.Highlights.Add("Most absent days: " + string.Join(", ", worstAbs.Select(e => $"{e.Name} ({c.Att[e.Id].Absent})")) + ".");
            if (c.To >= DateTime.Today) sec.Notes.Add("Days that have not happened yet are not counted.");
            if (trackingStart > c.From) sec.Notes.Add($"Attendance records start on {trackingStart:dd MMM yyyy}; earlier days are not counted.");
            return sec;
        }

        private static int StatusRank(AttRow a) => a.Absent > 0 ? 0 : a.Late > 0 ? 1 : a.Leave > 0 ? 2 : 3;
        private static string DayStatus(AttRow a) => a.WorkingDays == 0 ? "Off day" : a.Present > 0 ? (a.Late > 0 ? "Late" : "On time") : a.Leave > 0 ? "On leave" : "Absent";

        // ---------------------------------------------------------------- leave

        private async Task<ReportSection> LeaveAsync(Ctx c, CancellationToken ct)
        {
            var ids = c.Emps.Keys.ToList();
            var types = await _db.LeaveTypes.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Name ?? $"Type {x.Id}", ct);
            var rows = await _db.leaves.AsNoTracking()
                .Where(l => ids.Contains(l.UserId) && l.StartDate.HasValue && l.EndDate.HasValue && l.StartDate < c.ToMs && l.EndDate >= c.FromMs)
                .Select(l => new { l.UserId, l.LeaveTypeId, l.Status, l.StartDate, l.EndDate, l.IsPartialDay, l.TotalLeaveDurationDays, l.Reason }).ToListAsync(ct);

            var approved = rows.Where(r => r.Status == ELeaveStatusType.Approved).ToList();
            var pending = rows.Where(r => r.Status == ELeaveStatusType.Pending || r.Status == ELeaveStatusType.Requested).ToList();
            var rejected = rows.Count(r => r.Status == ELeaveStatusType.Rejected);

            var sec = new ReportSection { Key = ReportSections.Leave, Title = "Leave" };
            var totalDays = c.LeaveDays.Values.Sum();
            sec.Intro = "Leave that overlaps the period. Days count working days inside the period only (off days and holidays excluded; a half day = 0.5).";
            sec.Tiles.Add(new ReportTile("Employees on leave", N(approved.Select(a => a.UserId).Distinct().Count())));
            sec.Tiles.Add(new ReportTile("Approved leave days", totalDays.ToString("0.#", Inv)));
            sec.Tiles.Add(new ReportTile("Approved requests", N(approved.Count)));
            sec.Tiles.Add(new ReportTile("Waiting for approval", N(pending.Count), null, pending.Count > 0 ? "warn" : "good"));
            sec.Tiles.Add(new ReportTile("Rejected", N(rejected)));

            // days per type per user require the per-day walk; use overlap of calendar days scaled to the stored duration instead
            decimal DaysIn(long s, long e, bool half)
            {
                var a = Local(s).Date; var b = Local(e).Date;
                var from = a < c.From ? c.From : a; var to = b > c.To ? c.To : b;
                var n = (decimal)((to - from).TotalDays + 1);
                return half ? 0.5m : n;
            }

            sec.Tables.Add(new ReportTable
            {
                Title = "By leave type",
                Columns = new[] { "Leave type", "Approved requests", "Employees", "Calendar days in period" },
                Rows = approved.GroupBy(a => a.LeaveTypeId).OrderByDescending(g => g.Count()).Select(g =>
                    Row(types.GetValueOrDefault(g.Key, "-"), g.Count(), g.Select(x => x.UserId).Distinct().Count(), g.Sum(x => DaysIn(x.StartDate!.Value, x.EndDate!.Value, x.IsPartialDay)).ToString("0.#", Inv))).ToList()
            });
            sec.Tables.Add(new ReportTable
            {
                Title = "Approved leave by employee", TextColumns = 3,
                Columns = new[] { "Employee", "Role", "Branch", "Requests", "Working days on leave", "Leave types" },
                Rows = approved.GroupBy(a => a.UserId).OrderByDescending(g => c.LeaveDays.GetValueOrDefault(g.Key)).Select(g =>
                    Row(c.EmpName(g.Key), c.Emps[g.Key].Role, c.BranchName(c.Emps[g.Key].BranchId), g.Count(), c.LeaveDays.GetValueOrDefault(g.Key).ToString("0.#", Inv),
                        string.Join(", ", g.Select(x => types.GetValueOrDefault(x.LeaveTypeId, "-")).Distinct()))).ToList()
            });
            if (pending.Count > 0)
                sec.Tables.Add(new ReportTable
                {
                    Title = "Requests waiting for a decision", TextColumns = 4,
                    Columns = new[] { "Employee", "Leave type", "From", "To", "Reason" },
                    Rows = pending.OrderBy(p => p.StartDate).Select(p =>
                        Row(c.EmpName(p.UserId), types.GetValueOrDefault(p.LeaveTypeId, "-"), Local(p.StartDate!.Value).ToString("dd MMM yyyy", Inv), Local(p.EndDate!.Value).ToString("dd MMM yyyy", Inv), Trim(p.Reason, 60))).ToList()
                });

            // balances for the year of the period end
            var year = c.To.Year;
            var bal = await _db.LeaveBalances.AsNoTracking().Where(b => b.Year == year && ids.Contains(b.UserId)).ToListAsync(ct);
            if (bal.Count > 0)
                sec.Tables.Add(new ReportTable
                {
                    Title = $"Leave balance {year} (all active employees)",
                    Columns = new[] { "Leave type", "Allocated days", "Remaining days", "Used" },
                    Rows = bal.GroupBy(b => b.LeaveTypeId).Select(g => Row(types.GetValueOrDefault(g.Key, "-"), g.Sum(x => x.AllocatedLeaveDays).ToString("0.#", Inv), g.Sum(x => x.RemainingLeaveDays).ToString("0.#", Inv), Pct((double)(g.Sum(x => x.AllocatedLeaveDays) - g.Sum(x => x.RemainingLeaveDays)), (double)g.Sum(x => x.AllocatedLeaveDays)))).ToList()
                });

            var top = c.LeaveDays.OrderByDescending(x => x.Value).Take(3).Where(x => x.Value > 0).ToList();
            if (top.Count > 0) sec.Highlights.Add("Most leave taken: " + string.Join(", ", top.Select(x => $"{c.EmpName(x.Key)} ({x.Value.ToString("0.#", Inv)} d)")) + ".");
            if (pending.Count > 0) sec.Highlights.Add($"{pending.Count} leave request(s) still need a decision.");
            return sec;
        }

        private static string Trim(string? s, int max) => string.IsNullOrWhiteSpace(s) ? "-" : s.Length <= max ? s.Trim() : s[..(max - 1)].Trim() + "...";

        // ---------------------------------------------------------------- sales

        private sealed class SaleRow
        {
            public int Id, BranchId, SalePersonId, ProductId; public ESaleStatus Status; public decimal Total, Net;
            public PurposeType? Purpose; public int? DataCollectorId;
        }

        private List<SaleRow>? _confirmed;
        private decimal _salesTotalCommission, _salesNetCommission, _prevCommission;
        private int _salesDeals, _prevDeals, _salesDrafts;

        private async Task<ReportSection> SalesAsync(Ctx c, CancellationToken ct)
        {
            var sales = await _db.Sales.AsNoTracking()
                .Where(s => s.SaleDate >= c.FromMs && s.SaleDate < c.ToMs && (!c.BranchId.HasValue || s.BranchId == c.BranchId.Value))
                .Select(s => new SaleRow
                {
                    Id = s.Id, Status = s.Status, BranchId = s.BranchId, SalePersonId = s.SalePersonId, ProductId = s.ProductId,
                    Total = s.TotalCommission, Net = s.NetCommission, Purpose = s.Product!.Purpose, DataCollectorId = s.DataCollectorId
                }).ToListAsync(ct);
            var confirmed = sales.Where(s => s.Status == ESaleStatus.Confirmed).ToList();
            _confirmed = confirmed;

            var prev = await _db.Sales.AsNoTracking()
                .Where(s => s.Status == ESaleStatus.Confirmed && s.SaleDate >= c.PrevFromMs && s.SaleDate < c.PrevToMs && (!c.BranchId.HasValue || s.BranchId == c.BranchId.Value))
                .Select(s => s.TotalCommission).ToListAsync(ct);
            _prevDeals = prev.Count; _prevCommission = prev.Sum();

            var productIds = sales.Select(s => s.ProductId).Distinct().ToList();
            var offer = (await _db.ProductPrice.AsNoTracking().Where(p => productIds.Contains(p.PropertyId))
                    .Select(p => new { p.PropertyId, p.OfferPrice, p.Id }).ToListAsync(ct))
                .GroupBy(p => p.PropertyId).ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.Id).First().OfferPrice);

            var confirmedIds = confirmed.Select(s => s.Id).ToList();
            var personal = (await _db.SaleCommissionEntries.AsNoTracking().Where(e => confirmedIds.Contains(e.SaleId))
                    .Select(e => new { e.UserId, e.Amount }).ToListAsync(ct))
                .GroupBy(e => e.UserId).ToDictionary(g => g.Key, g => g.Sum(e => e.Amount));

            // leads assigned in the period, per advisor (fills the shared fact used by the scorecard)
            var assigned = (await _db.LeadActivities.AsNoTracking()
                    .Where(a => a.AssignTo != null && a.CreatedAt >= c.FromMs && a.CreatedAt < c.ToMs && (a.Status == LeadActivityStatus.Assign || a.Status == LeadActivityStatus.Transfer))
                    .Select(a => new { a.LeadId, AssignTo = a.AssignTo!.Value }).ToListAsync(ct))
                .GroupBy(a => a.AssignTo).ToDictionary(g => g.Key, g => g.Select(x => x.LeadId).Distinct().Count());
            c.LeadsAssigned = assigned;

            _salesDeals = confirmed.Count;
            _salesTotalCommission = confirmed.Sum(s => s.Total);
            _salesNetCommission = confirmed.Sum(s => s.Net);
            _salesDrafts = sales.Count - confirmed.Count;
            var dealValue = confirmed.Sum(s => offer.GetValueOrDefault(s.ProductId));

            foreach (var g in confirmed.GroupBy(s => s.SalePersonId))
                c.SalesBy[g.Key] = (g.Count(), g.Sum(s => s.Total));

            // targets (same rule as the Sales report: latest active target per branch and purpose, prorated for the months touched)
            var months = new List<(int Y, int M)>();
            for (var d = new DateTime(c.From.Year, c.From.Month, 1); d <= c.To; d = d.AddMonths(1)) months.Add((d.Year, d.Month));
            var targets = await _db.MonthlyTargets.AsNoTracking().Where(t => t.IsActive).ToListAsync(ct);
            var branchIds = c.BranchId.HasValue ? new List<int> { c.BranchId.Value } : c.Branches.Keys.ToList();
            decimal Prorated(int branch)
            {
                decimal total = 0;
                foreach (var (y, m) in months)
                {
                    var monthEnd = Ms(new DateTime(y, m, 1).AddMonths(1));
                    foreach (var purpose in Enum.GetValues<PurposeType>())
                    {
                        var t = targets.Where(x => x.Purpose == purpose && x.EffectiveFrom < monthEnd && (x.BranchId == branch || x.BranchId == null))
                            .OrderByDescending(x => x.BranchId == null ? 0 : 1).ThenByDescending(x => x.EffectiveFrom).FirstOrDefault();
                        if (t == null) continue;
                        var ms = new DateTime(y, m, 1); var me = ms.AddMonths(1).AddDays(-1);
                        var os = c.From > ms ? c.From : ms; var oe = c.To < me ? c.To : me;
                        total += t.TargetAmount * (decimal)(((oe - os).TotalDays + 1) / DateTime.DaysInMonth(y, m));
                    }
                }
                return total;
            }

            var sec = new ReportSection { Key = ReportSections.Sales, Title = "Sales" };
            sec.Intro = "Confirmed deals in the period (by sale date). Commission is the company's gross commission on the deal; deal value is the property's offer price.";
            var (dn, dt) = Vs(confirmed.Count, _prevDeals); var (cn, ct2) = Vs(_salesTotalCommission, _prevCommission);
            sec.Tiles.Add(new ReportTile("Confirmed deals", N(confirmed.Count), dn, dt));
            sec.Tiles.Add(new ReportTile("Total deal value", Money(dealValue)));
            sec.Tiles.Add(new ReportTile("Total commission", Money(_salesTotalCommission), cn, ct2));
            sec.Tiles.Add(new ReportTile("Net commission", Money(_salesNetCommission), "After deal expenses"));
            sec.Tiles.Add(new ReportTile("Draft sales", N(_salesDrafts), "Not confirmed yet", _salesDrafts > 0 ? "warn" : "good"));

            sec.Tables.Add(new ReportTable
            {
                Title = "By purpose",
                Columns = new[] { "Purpose", "Deals", "Deal value", "Total commission", "Net commission" },
                Rows = Enum.GetValues<PurposeType>().Select(p =>
                {
                    var x = confirmed.Where(s => s.Purpose == p).ToList();
                    return Row(p, x.Count, N(x.Sum(s => offer.GetValueOrDefault(s.ProductId))), N(x.Sum(s => s.Total)), N(x.Sum(s => s.Net)));
                }).ToList()
            });

            var branchRows = branchIds.Select(b =>
            {
                var x = confirmed.Where(s => s.BranchId == b).ToList();
                var target = Prorated(b); var ach = x.Sum(s => s.Total);
                return (b, x, target, ach);
            }).Where(r => r.x.Count > 0 || r.target > 0).ToList();
            sec.Tables.Add(new ReportTable
            {
                Title = "By branch against target", Note = "Target is the monthly commission target, prorated for the days in the period. Achieved = total commission of confirmed deals.",
                Columns = new[] { "Branch", "Deals", "Deal value", "Total commission", "Net commission", "Target", "Achieved %" },
                Rows = branchRows.OrderByDescending(r => r.ach).Select(r => Row(c.BranchName(r.b), r.x.Count, N(r.x.Sum(s => offer.GetValueOrDefault(s.ProductId))), N(r.ach), N(r.x.Sum(s => s.Net)), r.target > 0 ? N(r.target) : "-", r.target > 0 ? Pct((double)r.ach, (double)r.target) : "-")).ToList()
            });

            var sellers = c.Emps.Values.Where(e => c.SalesRoles.Contains(e.RoleId)).Select(e => e.Id).Union(confirmed.Select(s => s.SalePersonId)).Distinct().ToList();
            var advisorRows = sellers.Select(id =>
            {
                var x = confirmed.Where(s => s.SalePersonId == id).ToList();
                var leads = assigned.GetValueOrDefault(id);
                return new { id, x, comm = x.Sum(s => s.Total), leads };
            }).OrderByDescending(r => r.comm).ThenByDescending(r => r.x.Count).ToList();
            sec.Tables.Add(new ReportTable
            {
                Title = "Sales team performance", TextColumns = 3, Note = "Conversion = deals / leads assigned in the period.",
                Columns = new[] { "Name", "Role", "Branch", "Deals", "Sell", "Rent", "Land", "Deal value", "Total commission", "Own commission", "Leads assigned", "Conversion" },
                Rows = advisorRows.Select(r => Row(c.EmpName(r.id), c.Emps.TryGetValue(r.id, out var e) ? e.Role : "-", c.BranchName(e?.BranchId), r.x.Count,
                    r.x.Count(s => s.Purpose == PurposeType.Sell), r.x.Count(s => s.Purpose == PurposeType.Rent), r.x.Count(s => s.Purpose == PurposeType.Land),
                    N(r.x.Sum(s => offer.GetValueOrDefault(s.ProductId))), N(r.comm), N(personal.GetValueOrDefault(r.id)), r.leads, r.leads > 0 ? Pct(r.x.Count, r.leads) : "-")).ToList()
            });

            var best = advisorRows.Where(r => r.x.Count > 0).Take(3).ToList();
            if (best.Count > 0) sec.Highlights.Add("Top sellers by commission: " + string.Join(", ", best.Select(r => $"{c.EmpName(r.id)} ({r.x.Count} deals, {Money(r.comm)})")) + ".");
            var idle = advisorRows.Count(r => r.x.Count == 0 && c.Emps.TryGetValue(r.id, out var e) && c.SalesRoles.Contains(e.RoleId));
            if (idle > 0) sec.Highlights.Add($"{idle} sales advisor(s) closed no deal in this period.");
            return sec;
        }

        // ---------------------------------------------------------------- cost

        private decimal _payrollNet, _commissionPaid, _saleExpenses, _adSpendUsd;
        private bool _payrollMissing;

        private async Task<ReportSection> CostAsync(Ctx c, CancellationToken ct)
        {
            var sec = new ReportSection { Key = ReportSections.Cost, Title = "Cost" };
            var months = new List<(int Y, int M)>();
            for (var d = new DateTime(c.From.Year, c.From.Month, 1); d <= c.To; d = d.AddMonths(1)) months.Add((d.Year, d.Month));

            // payroll: finalized payslips of the months touched by the period (monthly figure, not prorated)
            var slips = (await _db.Payslips.AsNoTracking()
                    .Where(p => p.Year >= c.From.Year && p.Year <= c.To.Year && p.Status == EPayrollRunStatus.Finalized)
                    .Select(p => new { p.UserId, p.Year, p.Month, p.GrossSalary, p.TotalEarnings, p.TotalDeductions, p.NetPay }).ToListAsync(ct))
                .Where(p => months.Contains((p.Year, p.Month)) && (!c.BranchId.HasValue || c.Emps.ContainsKey(p.UserId))).ToList();
            var missingMonths = months.Where(m => !slips.Any(s => s.Year == m.Y && s.Month == m.M)).ToList();
            _payrollMissing = missingMonths.Count > 0;
            _payrollNet = slips.Sum(s => s.NetPay);

            // commission paid out to staff on confirmed deals, and deal expenses
            var confirmedIds = (_confirmed ?? new()).Select(s => s.Id).ToList();
            var entries = await _db.SaleCommissionEntries.AsNoTracking().Where(e => confirmedIds.Contains(e.SaleId)).Select(e => new { e.ParticipantType, e.Amount }).ToListAsync(ct);
            _commissionPaid = entries.Sum(e => e.Amount);
            var expenses = await _db.SaleExpenses.AsNoTracking().Where(e => confirmedIds.Contains(e.SaleId)).Select(e => new { e.Label, e.Amount }).ToListAsync(ct);
            _saleExpenses = expenses.Sum(e => e.Amount);

            var fromY = Ymd(c.From); var toY = Ymd(c.To);
            var spend = await _db.AdPerformanceDaily.AsNoTracking().Where(p => p.Date >= fromY && p.Date <= toY).SumAsync(p => (decimal?)p.Spend, ct) ?? 0m;
            _adSpendUsd = spend;

            sec.Intro = "Money going out. Payroll is a monthly figure for every month the period touches (not prorated). Ad spend is in USD as reported by Meta and is not added to the BDT totals.";
            sec.Tiles.Add(new ReportTile("Payroll (net pay)", Money(_payrollNet), _payrollMissing ? "Not finalised for: " + string.Join(", ", missingMonths.Select(m => new DateTime(m.Y, m.M, 1).ToString("MMM yyyy", Inv))) : "Finalised payroll", _payrollMissing ? "warn" : "neutral"));
            sec.Tiles.Add(new ReportTile("Staff commission paid", Money(_commissionPaid), "On confirmed deals in the period"));
            sec.Tiles.Add(new ReportTile("Deal expenses", Money(_saleExpenses)));
            sec.Tiles.Add(new ReportTile("Ad spend", Usd(spend), "Meta, as reported"));
            sec.Tiles.Add(new ReportTile("Net commission earned", Money(_salesNetCommission), "Income side, for comparison"));

            sec.Tables.Add(new ReportTable
            {
                Title = "Cost summary",
                Columns = new[] { "Cost head", "Basis", "Amount" },
                TextColumns = 2,
                Rows = new List<string[]>
                {
                    Row("Payroll - net pay", "Finalised payslips, whole month", Money(_payrollNet)),
                    Row("Payroll - gross salary", "Before deductions", Money(slips.Sum(s => s.GrossSalary))),
                    Row("Payroll - deductions", "Absent, late, penalties, advances", Money(slips.Sum(s => s.TotalDeductions))),
                    Row("Staff commission", "Confirmed deals in period", Money(_commissionPaid)),
                    Row("Deal expenses", "Confirmed deals in period", Money(_saleExpenses)),
                    Row("Marketing (Meta ads)", "Daily spend in period", Usd(spend))
                }
            });

            if (entries.Count > 0)
                sec.Tables.Add(new ReportTable
                {
                    Title = "Staff commission by role in the deal",
                    Columns = new[] { "Role in deal", "Entries", "Amount" },
                    Rows = entries.GroupBy(e => e.ParticipantType).OrderByDescending(g => g.Sum(x => x.Amount)).Select(g => Row(g.Key, g.Count(), N(g.Sum(x => x.Amount)))).ToList()
                });
            if (expenses.Count > 0)
                sec.Tables.Add(new ReportTable
                {
                    Title = "Deal expenses by label",
                    Columns = new[] { "Expense", "Count", "Amount" },
                    Rows = expenses.GroupBy(e => (e.Label ?? "").Trim().ToLowerInvariant()).OrderByDescending(g => g.Sum(x => x.Amount)).Take(15)
                        .Select(g => Row(string.IsNullOrEmpty(g.Key) ? "(no label)" : g.First().Label, g.Count(), N(g.Sum(x => x.Amount)))).ToList()
                });
            if (slips.Count > 0)
                sec.Tables.Add(new ReportTable
                {
                    Title = "Payroll by department",
                    Columns = new[] { "Department", "Payslips", "Gross salary", "Deductions", "Net pay" },
                    Rows = slips.GroupBy(s => c.Emps.TryGetValue(s.UserId, out var e) ? e.Dept : null).OrderBy(g => g.Key).Select(g =>
                        Row(g.Key.HasValue ? c.Depts.GetValueOrDefault(g.Key.Value, "-") : "Other / former staff", g.Count(), N(g.Sum(x => x.GrossSalary)), N(g.Sum(x => x.TotalDeductions)), N(g.Sum(x => x.NetPay)))).ToList()
                });

            if (_payrollMissing) sec.Notes.Add("Payroll for some months in this period is not finalised yet, so the payroll figure is incomplete.");
            return sec;
        }

        private static int Ymd(DateTime d) => d.Year * 10000 + d.Month * 100 + d.Day;

        // ---------------------------------------------------------------- marketing against leads


        private async Task<ReportSection> MarketingAsync(Ctx c, CancellationToken ct)
        {
            var fromY = Ymd(c.From); var toY = Ymd(c.To);
            var perf = await _db.AdPerformanceDaily.AsNoTracking().Where(p => p.Date >= fromY && p.Date <= toY)
                .GroupBy(p => p.CampaignId)
                .Select(g => new { CampaignId = g.Key, Spend = g.Sum(p => p.Spend), Impr = g.Sum(p => p.Impressions), Clicks = g.Sum(p => p.Clicks), Leads = g.Sum(p => p.Leads) }).ToListAsync(ct);
            var queries = await _db.AdQueries.AsNoTracking()
                .Where(q => q.AdCampaignId != null && q.Status != AdQueryStatus.Moved && q.ReceivedAt >= c.FromMs && q.ReceivedAt < c.ToMs)
                .GroupBy(q => q.AdCampaignId!.Value)
                .Select(g => new { CampaignId = g.Key, Total = g.Count(), Junk = g.Count(q => q.Status == AdQueryStatus.Junk), Conv = g.Count(q => q.Status == AdQueryStatus.Converted) }).ToListAsync(ct);
            var owners = await _db.PropertySubmissions.AsNoTracking()
                .Where(s => s.AdCampaignId != null && s.CreatedAt >= c.FromMs && s.CreatedAt < c.ToMs)
                .GroupBy(s => s.AdCampaignId!.Value)
                .Select(g => new { CampaignId = g.Key, Total = g.Count(), Conv = g.Count(s => s.Status == ESubmissionStatus.Converted) }).ToListAsync(ct);
            var registered = await _db.Leads.AsNoTracking().Where(l => l.AdCampaignId != null && l.CreatedAt >= c.FromMs && l.CreatedAt < c.ToMs)
                .GroupBy(l => l.AdCampaignId!.Value).Select(g => new { CampaignId = g.Key, N = g.Count() }).ToListAsync(ct);
            var names = await _db.AdCampaigns.AsNoTracking().Select(x => new { x.Id, x.Name, x.LeadGoal }).ToDictionaryAsync(x => x.Id, ct);

            var ids = perf.Select(p => p.CampaignId).Union(queries.Select(q => q.CampaignId)).Union(owners.Select(o => o.CampaignId)).Union(registered.Select(r => r.CampaignId)).Distinct().ToList();
            var rows = ids.Select(id =>
            {
                var p = perf.FirstOrDefault(x => x.CampaignId == id); var q = queries.FirstOrDefault(x => x.CampaignId == id);
                var o = owners.FirstOrDefault(x => x.CampaignId == id); var r = registered.FirstOrDefault(x => x.CampaignId == id);
                var spend = p?.Spend ?? 0m; var inq = (q?.Total ?? 0) + (o?.Total ?? 0); var reg = (r?.N ?? 0) + (o?.Conv ?? 0);
                return new { id, name = names.TryGetValue(id, out var nm) ? nm.Name : $"Campaign {id}", spend, impr = p?.Impr ?? 0, clicks = p?.Clicks ?? 0, formLeads = p?.Leads ?? 0, inq, junk = q?.Junk ?? 0, reg };
            }).OrderByDescending(r => r.spend).ToList();

            var spendTotal = rows.Sum(r => r.spend); var inqTotal = rows.Sum(r => r.inq); var regTotal = rows.Sum(r => r.reg);

            // who else brings leads, for context: queries not tied to a campaign (website, organic)
            var organic = await _db.AdQueries.AsNoTracking().CountAsync(q => q.AdCampaignId == null && q.Status != AdQueryStatus.Moved && q.ReceivedAt >= c.FromMs && q.ReceivedAt < c.ToMs, ct);

            var sec = new ReportSection { Key = ReportSections.Marketing, Title = "Marketing cost against leads" };
            sec.Intro = "Spend is Meta ad spend in USD. Inquiries = lead-form queries and owner submissions received. Registered = became a lead in the CRM (or a property for owner ads). Cost per lead uses registered leads.";
            sec.Tiles.Add(new ReportTile("Ad spend", Usd(spendTotal)));
            sec.Tiles.Add(new ReportTile("Inquiries received", N(inqTotal), $"+{N(organic)} not from a campaign"));
            sec.Tiles.Add(new ReportTile("Cost per inquiry", inqTotal > 0 ? Usd(spendTotal / inqTotal) : "-"));
            sec.Tiles.Add(new ReportTile("Registered leads", N(regTotal)));
            sec.Tiles.Add(new ReportTile("Cost per registered lead", regTotal > 0 ? Usd(spendTotal / regTotal) : "-", null, regTotal > 0 ? "neutral" : "warn"));

            sec.Tables.Add(new ReportTable
            {
                Title = "By campaign", Note = "Sorted by spend. A campaign with spend but no registered lead is shown in the highlights.",
                Columns = new[] { "Campaign", "Spend (USD)", "Impressions", "Clicks", "Form leads (Meta)", "Inquiries", "Junk", "Registered", "Cost / inquiry", "Cost / registered lead" },
                Rows = rows.Select(r => Row(Trim(r.name, 38), r.spend.ToString("N2", Inv), N(r.impr), N(r.clicks), N(r.formLeads), N(r.inq), N(r.junk), N(r.reg),
                    r.inq > 0 ? (r.spend / r.inq).ToString("N2", Inv) : "-", r.reg > 0 ? (r.spend / r.reg).ToString("N2", Inv) : "-")).ToList(),
                Totals = Row("Total", spendTotal.ToString("N2", Inv), N(rows.Sum(r => r.impr)), N(rows.Sum(r => r.clicks)), N(rows.Sum(r => r.formLeads)), N(inqTotal), N(rows.Sum(r => r.junk)), N(regTotal),
                    inqTotal > 0 ? (spendTotal / inqTotal).ToString("N2", Inv) : "-", regTotal > 0 ? (spendTotal / regTotal).ToString("N2", Inv) : "-")
            });

            var cheap = rows.Where(r => r.reg > 0).OrderBy(r => r.spend / r.reg).Take(1).ToList();
            if (cheap.Count > 0) sec.Highlights.Add($"Cheapest registered lead: {cheap[0].name} at USD {(cheap[0].spend / cheap[0].reg).ToString("N2", Inv)}.");
            var waste = rows.Where(r => r.spend > 0 && r.reg == 0).OrderByDescending(r => r.spend).Take(3).ToList();
            if (waste.Count > 0) sec.Highlights.Add("Spend with no registered lead: " + string.Join(", ", waste.Select(r => $"{Trim(r.name, 30)} (USD {r.spend.ToString("N2", Inv)})")) + ".");
            if (rows.Count == 0) sec.Notes.Add("No campaign activity in this period.");
            return sec;
        }

        // ---------------------------------------------------------------- leads + follow-up

        private int _leadsEntered, _leadsPrev, _fuOverdue, _slaMissed, _slaOnTime;

        private async Task<ReportSection> LeadsAsync(Ctx c, CancellationToken ct)
        {
            bool Scoped(int createdBy) => !c.BranchId.HasValue || c.Emps.ContainsKey(createdBy);
            var cohort = (await _db.Leads.AsNoTracking().Where(l => l.CreatedAt >= c.FromMs && l.CreatedAt < c.ToMs)
                    .Select(l => new { l.Id, l.CreatedBy, l.SourceId }).ToListAsync(ct)).Where(l => Scoped(l.CreatedBy)).ToList();
            _leadsEntered = cohort.Count;
            _leadsPrev = (await _db.Leads.AsNoTracking().Where(l => l.CreatedAt >= c.PrevFromMs && l.CreatedAt < c.PrevToMs).Select(l => l.CreatedBy).ToListAsync(ct)).Count(Scoped);

            var cohortIds = cohort.Select(l => l.Id).ToHashSet();
            var acts = (await _db.LeadActivities.AsNoTracking().Where(a => a.Lead!.CreatedAt >= c.FromMs && a.Lead.CreatedAt < c.ToMs)
                    .Select(a => new { a.LeadId, a.Status }).ToListAsync(ct)).Where(a => cohortIds.Contains(a.LeadId)).ToList();
            int Reached(params LeadActivityStatus[] st) => acts.Where(a => st.Contains(a.Status)).Select(a => a.LeadId).Distinct().Count();

            var sources = await _db.LeadSources.AsNoTracking().ToDictionaryAsync(s => s.Id, s => s.Name, ct);

            var fu = (await _db.LeadFollowUp.AsNoTracking()
                    .Where(f => f.FollowUpDate >= c.FromMs && f.FollowUpDate < c.ToMs && f.CompletedNote != "Lead reassigned" && f.CompletedNote != "Lead transferred")
                    .Select(f => new { f.CreatedBy, f.IsCompleted, f.CompletedDate, f.FollowUpDate }).ToListAsync(ct)).Where(f => Scoped(f.CreatedBy)).ToList();
            var fuDone = fu.Count(f => f.IsCompleted);
            var fuOnTime = fu.Count(f => f.IsCompleted && f.CompletedDate != null && f.CompletedDate <= f.FollowUpDate);
            _fuOverdue = fu.Count(f => !f.IsCompleted && f.FollowUpDate < c.NowMs);

            var done = await _db.LeadFollowUp.AsNoTracking().Where(f => f.IsCompleted && f.CompletedDate >= c.FromMs && f.CompletedDate < c.ToMs)
                .GroupBy(f => f.UpdatedBy).Select(g => new { User = g.Key, N = g.Count() }).ToListAsync(ct);
            foreach (var d in done) if (d.User is int uid) c.FollowUpsDone[uid] = d.N;

            var sla = (await _db.LeadFollowUpSla.AsNoTracking()
                    .Where(s => s.AssignedAt >= c.FromMs && s.AssignedAt < c.ToMs && s.Status != ELeadFollowUpSlaStatus.Superseded)
                    .Select(s => new { s.AssignedTo, s.Status, s.ResponseMinutes }).ToListAsync(ct)).Where(s => !c.BranchId.HasValue || c.Emps.ContainsKey(s.AssignedTo)).ToList();
            bool Missed(ELeadFollowUpSlaStatus s) => s == ELeadFollowUpSlaStatus.Missed || s == ELeadFollowUpSlaStatus.MissedHistorical;
            _slaOnTime = sla.Count(s => s.Status == ELeadFollowUpSlaStatus.FollowedUp);
            _slaMissed = sla.Count(s => Missed(s.Status));

            var sec = new ReportSection { Key = ReportSections.Leads, Title = "Leads and follow-up" };
            sec.Intro = "Leads entered in the period and how far they moved. Follow-ups are those scheduled inside the period. SLA = the time limit to follow up a newly assigned lead.";
            var (ln, lt) = Vs(_leadsEntered, _leadsPrev);
            sec.Tiles.Add(new ReportTile("Leads entered", N(_leadsEntered), ln, lt));
            sec.Tiles.Add(new ReportTile("Assigned to sales", N(Reached(LeadActivityStatus.Assign, LeadActivityStatus.Transfer)), Pct(Reached(LeadActivityStatus.Assign, LeadActivityStatus.Transfer), _leadsEntered) + " of entered"));
            sec.Tiles.Add(new ReportTile("Registrations", N(Reached(LeadActivityStatus.Registration)), Pct(Reached(LeadActivityStatus.Registration), _leadsEntered) + " of entered"));
            sec.Tiles.Add(new ReportTile("Follow-ups done on time", fu.Count > 0 ? Pct(fuOnTime, fu.Count) : "-", $"{N(fuDone)} of {N(fu.Count)} completed"));
            sec.Tiles.Add(new ReportTile("Overdue follow-ups", N(_fuOverdue), null, _fuOverdue > 0 ? "bad" : "good"));
            sec.Tiles.Add(new ReportTile("Missed SLA", N(_slaMissed), $"{N(_slaOnTime)} on time", _slaMissed > 0 ? "warn" : "good"));

            var funnel = new (string Stage, int N)[]
            {
                ("Entered", _leadsEntered),
                ("Assigned", Reached(LeadActivityStatus.Assign, LeadActivityStatus.Transfer)),
                ("KYC", Reached(LeadActivityStatus.KYC)), ("Prospect", Reached(LeadActivityStatus.Prospect)), ("High prospect", Reached(LeadActivityStatus.HighProspect)),
                ("Token", Reached(LeadActivityStatus.Token)), ("Registration", Reached(LeadActivityStatus.Registration)),
                ("On hold", Reached(LeadActivityStatus.Hold)), ("Junk", Reached(LeadActivityStatus.Junk))
            };
            sec.Tables.Add(new ReportTable
            {
                Title = "Lead funnel (leads entered in the period, furthest stage reached)",
                Columns = new[] { "Stage", "Leads", "% of entered" },
                Rows = funnel.Select(f => Row(f.Stage, f.N, Pct(f.N, _leadsEntered))).ToList()
            });
            sec.Tables.Add(new ReportTable
            {
                Title = "Leads by source",
                Columns = new[] { "Source", "Leads", "Share" },
                Rows = cohort.GroupBy(l => l.SourceId).OrderByDescending(g => g.Count()).Select(g => Row(sources.GetValueOrDefault(g.Key) ?? $"Source {g.Key}", g.Count(), Pct(g.Count(), cohort.Count))).ToList()
            });
            sec.Tables.Add(new ReportTable
            {
                Title = "Who entered the leads",
                Columns = new[] { "Employee", "Leads entered" },
                Rows = cohort.GroupBy(l => l.CreatedBy).OrderByDescending(g => g.Count()).Take(15).Select(g => Row(c.EmpName(g.Key), g.Count())).ToList()
            });
            sec.Tables.Add(new ReportTable
            {
                Title = "Follow-up SLA by person", Note = "Response time = from assignment to the first follow-up.",
                Columns = new[] { "Employee", "Assigned", "On time", "Missed", "Avg response" },
                Rows = sla.GroupBy(s => s.AssignedTo).OrderByDescending(g => g.Count(x => Missed(x.Status))).Select(g =>
                    Row(c.EmpName(g.Key), g.Count(), g.Count(x => x.Status == ELeadFollowUpSlaStatus.FollowedUp), g.Count(x => Missed(x.Status)),
                        Mins(Avg(g.Where(x => x.ResponseMinutes != null).Select(x => (double)x.ResponseMinutes!.Value))))).ToList()
            });

            if (_fuOverdue > 0) sec.Highlights.Add($"{N(_fuOverdue)} follow-up(s) are overdue.");
            var worstSla = sla.Where(s => Missed(s.Status)).GroupBy(s => s.AssignedTo).OrderByDescending(g => g.Count()).Take(3).ToList();
            if (worstSla.Count > 0) sec.Highlights.Add("Most missed SLAs: " + string.Join(", ", worstSla.Select(g => $"{c.EmpName(g.Key)} ({g.Count()})")) + ".");
            return sec;
        }

        // ---------------------------------------------------------------- owner acquisition

        private int _ownersReceived, _ownersAdded;

        private async Task<ReportSection> OwnersAsync(Ctx c, CancellationToken ct)
        {
            var rows = (await _db.PropertySubmissions.AsNoTracking().Where(s => s.CreatedAt >= c.FromMs && s.CreatedAt < c.ToMs)
                    .Select(s => new { s.Source, s.Status, s.AssignedTo, s.FirstContactAt, s.CreatedAt, s.ConvertedProductId, s.NextActionAt, s.OverdueNotified }).ToListAsync(ct))
                .Where(s => !c.BranchId.HasValue || InScope(c, s.AssignedTo)).ToList();
            _ownersReceived = rows.Count;
            _ownersAdded = rows.Count(r => r.ConvertedProductId != null);

            bool Open(ESubmissionStatus s) => s == ESubmissionStatus.New || s == ESubmissionStatus.Contacted || s == ESubmissionStatus.InformationCollection;
            var overdue = rows.Count(r => Open(r.Status) && r.NextActionAt != null && r.NextActionAt < c.NowMs);

            var sec = new ReportSection { Key = ReportSections.Owners, Title = "Owner acquisition" };
            sec.Intro = "People who want to list a property (website seller form and owner ads), followed from first contact to a property added.";
            sec.Tiles.Add(new ReportTile("Owners received", N(rows.Count)));
            sec.Tiles.Add(new ReportTile("Called", N(rows.Count(r => r.FirstContactAt != null)), Pct(rows.Count(r => r.FirstContactAt != null), rows.Count) + " of received"));
            sec.Tiles.Add(new ReportTile("Avg first call", Mins(Avg(rows.Where(r => r.FirstContactAt != null).Select(r => Math.Max(0, (r.FirstContactAt!.Value - r.CreatedAt) / 60000.0))))));
            sec.Tiles.Add(new ReportTile("Properties added", N(_ownersAdded), Pct(_ownersAdded, rows.Count) + " conversion"));
            sec.Tiles.Add(new ReportTile("Overdue", N(overdue), null, overdue > 0 ? "bad" : "good"));

            sec.Tables.Add(new ReportTable
            {
                Title = "By source and status",
                Columns = new[] { "Source", "Received", "Waiting", "Qualified", "Added as property", "Rejected / duplicate" },
                Rows = rows.GroupBy(r => r.Source).Select(g => Row(g.Key, g.Count(), g.Count(r => Open(r.Status)), g.Count(r => r.Status == ESubmissionStatus.Qualified), g.Count(r => r.ConvertedProductId != null),
                    g.Count(r => r.Status == ESubmissionStatus.Rejected || r.Status == ESubmissionStatus.Duplicate))).ToList()
            });
            sec.Tables.Add(new ReportTable
            {
                Title = "By call-center person",
                Columns = new[] { "Employee", "Received", "Called", "Avg first call", "Added as property", "Overdue" },
                Rows = rows.GroupBy(r => r.AssignedTo).OrderByDescending(g => g.Count()).Select(g =>
                    Row(c.EmpName(g.Key), g.Count(), g.Count(r => r.FirstContactAt != null), Mins(Avg(g.Where(r => r.FirstContactAt != null).Select(r => Math.Max(0, (r.FirstContactAt!.Value - r.CreatedAt) / 60000.0)))),
                        g.Count(r => r.ConvertedProductId != null), g.Count(r => Open(r.Status) && r.NextActionAt != null && r.NextActionAt < c.NowMs))).ToList()
            });
            if (rows.Count == 0) sec.Notes.Add("No owner submissions in this period.");
            return sec;
        }

        // ---------------------------------------------------------------- data collectors / product team

        private int _listings;

        private async Task<ReportSection> CollectorsAsync(Ctx c, CancellationToken ct)
        {
            var team = c.Emps.Values.Where(e => c.ProductRoles.Contains(e.RoleId)).ToList();
            var ids = team.Select(e => e.Id).ToList();

            var listings = (await _db.ProductBasicInfo.AsNoTracking().Where(p => p.CreatedAt >= c.FromMs && p.CreatedAt < c.ToMs && ids.Contains(p.CreatedBy))
                    .Select(p => p.CreatedBy).ToListAsync(ct)).GroupBy(x => x).ToDictionary(g => g.Key, g => g.Count());
            c.Listings = listings;
            var totalListed = await _db.ProductBasicInfo.AsNoTracking().CountAsync(p => p.CreatedAt >= c.FromMs && p.CreatedAt < c.ToMs, ct);
            _listings = totalListed;

            var fu = await _db.ProductFollowUp.AsNoTracking().Where(f => f.FollowUpDate >= c.FromMs && f.FollowUpDate < c.ToMs && ids.Contains(f.CreatedBy))
                .Select(f => new { f.CreatedBy, f.FollowUpType, f.isCompleted, f.FollowUpDate }).ToListAsync(ct);
            var deals = (_confirmed ?? new()).Where(s => s.DataCollectorId.HasValue).GroupBy(s => s.DataCollectorId!.Value).ToDictionary(g => g.Key, g => g.Count());

            var sec = new ReportSection { Key = ReportSections.Collectors, Title = "Data collectors and product team" };
            sec.Intro = "Product department staff (data collectors, advisors, managers). Listings = properties they entered in the period. Follow-ups are those scheduled in the period. Deals = confirmed deals where they are the credited data collector.";
            sec.Tiles.Add(new ReportTile("Team members", N(team.Count)));
            sec.Tiles.Add(new ReportTile("Properties listed", N(totalListed), $"{N(listings.Values.Sum())} by the product team"));
            sec.Tiles.Add(new ReportTile("Follow-ups scheduled", N(fu.Count)));
            sec.Tiles.Add(new ReportTile("Completed", Pct(fu.Count(f => f.isCompleted), fu.Count), $"{N(fu.Count(f => f.isCompleted))} done"));
            var ov = fu.Count(f => !f.isCompleted && f.FollowUpDate < c.NowMs);
            sec.Tiles.Add(new ReportTile("Overdue", N(ov), null, ov > 0 ? "bad" : "good"));

            sec.Tables.Add(new ReportTable
            {
                Title = "Per person", TextColumns = 3,
                Columns = new[] { "Name", "Role", "Branch", "Listings", "Calls", "Meetings", "Visits", "Photo/video", "Other", "Completed %", "Overdue", "Deals credited" },
                Rows = team.OrderByDescending(e => listings.GetValueOrDefault(e.Id)).ThenByDescending(e => fu.Count(f => f.CreatedBy == e.Id)).Select(e =>
                {
                    var f = fu.Where(x => x.CreatedBy == e.Id).ToList();
                    return Row(e.Name, e.Role, c.BranchName(e.BranchId), listings.GetValueOrDefault(e.Id),
                        f.Count(x => x.FollowUpType == FollowUpType.Call), f.Count(x => x.FollowUpType == FollowUpType.Meeting), f.Count(x => x.FollowUpType == FollowUpType.Visit),
                        f.Count(x => x.FollowUpType == FollowUpType.PictureAndVideo), f.Count(x => x.FollowUpType != FollowUpType.Call && x.FollowUpType != FollowUpType.Meeting && x.FollowUpType != FollowUpType.Visit && x.FollowUpType != FollowUpType.PictureAndVideo),
                        Pct(f.Count(x => x.isCompleted), f.Count), f.Count(x => !x.isCompleted && x.FollowUpDate < c.NowMs), deals.GetValueOrDefault(e.Id));
                }).ToList()
            });

            var top = team.Where(e => listings.GetValueOrDefault(e.Id) > 0).OrderByDescending(e => listings[e.Id]).Take(3).ToList();
            if (top.Count > 0) sec.Highlights.Add("Most listings: " + string.Join(", ", top.Select(e => $"{e.Name} ({listings[e.Id]})")) + ".");
            var none = team.Count(e => e.Level == 1 && listings.GetValueOrDefault(e.Id) == 0);
            if (none > 0) sec.Highlights.Add($"{none} data collector(s) listed no property in this period.");
            if (team.Count == 0) sec.Notes.Add("No product-department employees found for this filter.");
            return sec;
        }

        // ---------------------------------------------------------------- customer care / call center

        private async Task<ReportSection> CustomerCareAsync(Ctx c, CancellationToken ct)
        {
            var team = c.Emps.Values.Where(e => c.CareRoles.Contains(e.RoleId)).ToList();
            var ids = team.Select(e => e.Id).ToList();

            var queries = await _db.AdQueries.AsNoTracking()
                .Where(q => q.AssigneeId != null && ids.Contains(q.AssigneeId.Value) && q.AssignedAt >= c.FromMs && q.AssignedAt < c.ToMs)
                .Select(q => new { Who = q.AssigneeId!.Value, q.Status, q.AssignedAt, q.FirstContactAt, q.ContactCount, q.DueAt }).ToListAsync(ct);
            var owners = await _db.PropertySubmissions.AsNoTracking()
                .Where(s => s.AssignedTo != null && ids.Contains(s.AssignedTo.Value) && s.CreatedAt >= c.FromMs && s.CreatedAt < c.ToMs)
                .Select(s => new { Who = s.AssignedTo!.Value, s.FirstContactAt, s.ConvertedProductId }).ToListAsync(ct);
            var entered = (await _db.Leads.AsNoTracking().Where(l => l.CreatedAt >= c.FromMs && l.CreatedAt < c.ToMs && ids.Contains(l.CreatedBy)).Select(l => l.CreatedBy).ToListAsync(ct))
                .GroupBy(x => x).ToDictionary(g => g.Key, g => g.Count());

            foreach (var g in queries.GroupBy(q => q.Who)) { c.QueriesHandled[g.Key] = g.Count(q => q.FirstContactAt != null); c.QueriesConverted[g.Key] = g.Count(q => q.Status == AdQueryStatus.Converted); }

            var allFc = queries.Where(q => q.FirstContactAt != null && q.AssignedAt != null).Select(q => Math.Max(0, (q.FirstContactAt!.Value - q.AssignedAt!.Value) / 60000.0)).ToList();

            var sec = new ReportSection { Key = ReportSections.CustomerCare, Title = "Customer care (call center)" };
            sec.Intro = "Customer Care Executives and QC Supervisors. Queries = lead-form and website queries assigned to them in the period. Contacted = at least one call or message logged.";
            sec.Tiles.Add(new ReportTile("Team members", N(team.Count)));
            sec.Tiles.Add(new ReportTile("Queries assigned", N(queries.Count)));
            sec.Tiles.Add(new ReportTile("Contacted", Pct(queries.Count(q => q.FirstContactAt != null), queries.Count), $"{N(queries.Count(q => q.FirstContactAt != null))} of {N(queries.Count)}"));
            sec.Tiles.Add(new ReportTile("Avg time to first contact", Mins(Avg(allFc))));
            sec.Tiles.Add(new ReportTile("Converted to lead", N(queries.Count(q => q.Status == AdQueryStatus.Converted)), Pct(queries.Count(q => q.Status == AdQueryStatus.Converted), queries.Count) + " of assigned"));
            var overdue = queries.Count(q => q.Status == AdQueryStatus.Open && q.DueAt != null && q.DueAt < c.NowMs);
            sec.Tiles.Add(new ReportTile("Overdue queries", N(overdue), null, overdue > 0 ? "bad" : "good"));

            sec.Tables.Add(new ReportTable
            {
                Title = "Per person", TextColumns = 3,
                Columns = new[] { "Name", "Role", "Branch", "Queries", "Contacted", "Avg first contact", "Contact attempts", "Converted", "Junk", "Overdue", "Owners handled", "Owners called", "Leads entered" },
                Rows = team.OrderByDescending(e => queries.Count(q => q.Who == e.Id)).Select(e =>
                {
                    var q = queries.Where(x => x.Who == e.Id).ToList(); var o = owners.Where(x => x.Who == e.Id).ToList();
                    return Row(e.Name, e.Role, c.BranchName(e.BranchId), q.Count, q.Count(x => x.FirstContactAt != null),
                        Mins(Avg(q.Where(x => x.FirstContactAt != null && x.AssignedAt != null).Select(x => Math.Max(0, (x.FirstContactAt!.Value - x.AssignedAt!.Value) / 60000.0)))),
                        q.Sum(x => x.ContactCount), q.Count(x => x.Status == AdQueryStatus.Converted), q.Count(x => x.Status == AdQueryStatus.Junk),
                        q.Count(x => x.Status == AdQueryStatus.Open && x.DueAt != null && x.DueAt < c.NowMs), o.Count, o.Count(x => x.FirstContactAt != null), entered.GetValueOrDefault(e.Id));
                }).ToList()
            });

            var idle = team.Where(e => queries.All(q => q.Who != e.Id) && owners.All(o => o.Who != e.Id) && entered.GetValueOrDefault(e.Id) == 0).Select(e => e.Name).ToList();
            if (idle.Count > 0) sec.Highlights.Add("No query, owner or lead activity: " + string.Join(", ", idle.Take(5)) + (idle.Count > 5 ? $" and {idle.Count - 5} more" : "") + ".");
            if (overdue > 0) sec.Highlights.Add($"{overdue} query(ies) are past their due time and still open.");
            if (team.Count == 0) sec.Notes.Add("No Customer Care employees found for this filter.");
            return sec;
        }

        // ---------------------------------------------------------------- scorecard

        private ReportSection ScorecardSection(Ctx c)
        {
            var sec = new ReportSection { Key = ReportSections.Scorecard, Title = "Employee scorecard" };
            sec.Intro = "One row per employee, grouped by department, combining attendance with the work numbers from the other sections. Empty (-) means the measure does not apply to the role.";
            foreach (var g in c.Emps.Values.GroupBy(e => e.Dept).OrderBy(g => g.Key))
            {
                var deptName = g.Key.HasValue ? c.Depts.GetValueOrDefault(g.Key.Value, "-") : "No department";
                sec.Tables.Add(new ReportTable
                {
                    Title = deptName, TextColumns = 2,
                    Columns = new[] { "Employee", "Role", "Attend. %", "Late", "Absent", "Leave days", "Deals", "Commission", "Leads assigned", "Follow-ups done", "Listings", "Queries handled" },
                    Rows = g.OrderByDescending(e => c.SalesBy.GetValueOrDefault(e.Id).Commission).ThenByDescending(e => c.Listings.GetValueOrDefault(e.Id)).ThenBy(e => e.Name).Select(e =>
                    {
                        var a = c.Att.GetValueOrDefault(e.Id) ?? new AttRow();
                        string Opt(int v) => v == 0 ? "-" : N(v);
                        var s = c.SalesBy.GetValueOrDefault(e.Id);
                        return Row(e.Name, e.Role, Pct(a.Present, a.WorkingDays - a.Leave), a.Late, a.Absent, c.LeaveDays.GetValueOrDefault(e.Id).ToString("0.#", Inv),
                            Opt(s.Deals), s.Commission == 0 ? "-" : N(s.Commission), Opt(c.LeadsAssigned.GetValueOrDefault(e.Id)), Opt(c.FollowUpsDone.GetValueOrDefault(e.Id)),
                            Opt(c.Listings.GetValueOrDefault(e.Id)), Opt(c.QueriesHandled.GetValueOrDefault(e.Id)));
                    }).ToList()
                });
            }
            return sec;
        }

        // ---------------------------------------------------------------- executive summary

        private ReportSection SummarySection(Ctx c, ReportSection sales, ReportSection cost, ReportSection marketing, ReportSection leads,
            ReportSection owners, ReportSection attendance, ReportSection leave, ReportSection collectors, ReportSection care)
        {
            var sec = new ReportSection { Key = ReportSections.Summary, Title = "Executive summary" };
            sec.Intro = $"{c.From:dd MMM yyyy}" + (c.IsSingleDay ? "" : $" to {c.To:dd MMM yyyy}") + $" compared with the previous {c.Days}-day period ({c.PrevFrom:dd MMM} to {c.PrevTo:dd MMM yyyy}).";

            ReportTile T(ReportSection s, string label) => s.Tiles.First(t => t.Label == label);
            sec.Tiles.Add(T(sales, "Confirmed deals"));
            sec.Tiles.Add(T(sales, "Total commission"));
            sec.Tiles.Add(T(sales, "Net commission"));
            sec.Tiles.Add(new ReportTile("Payroll (net pay)", T(cost, "Payroll (net pay)").Value, T(cost, "Payroll (net pay)").Note, T(cost, "Payroll (net pay)").Tone));
            sec.Tiles.Add(T(marketing, "Ad spend"));
            sec.Tiles.Add(T(marketing, "Cost per registered lead"));
            sec.Tiles.Add(T(leads, "Leads entered"));
            sec.Tiles.Add(T(attendance, "Attendance rate"));
            sec.Tiles.Add(new ReportTile("Properties listed", N(_listings)));
            sec.Tiles.Add(new ReportTile("Owners to properties", $"{N(_ownersAdded)} / {N(_ownersReceived)}", Pct(_ownersAdded, _ownersReceived) + " conversion"));

            // what needs management attention
            if (_salesDrafts > 0) sec.Highlights.Add($"{_salesDrafts} sale(s) are still drafts and not counted as deals.");
            if (_fuOverdue > 0) sec.Highlights.Add($"{N(_fuOverdue)} lead follow-up(s) are overdue.");
            if (_slaMissed > 0) sec.Highlights.Add($"{N(_slaMissed)} lead(s) missed the follow-up time limit.");
            var absent = c.Att.Values.Sum(a => a.Absent);
            if (absent > 0) sec.Highlights.Add($"{N(absent)} absent day(s) without approved leave.");
            var pend = leave.Tiles.FirstOrDefault(t => t.Label == "Waiting for approval");
            if (pend != null && pend.Value != "0") sec.Highlights.Add($"{pend.Value} leave request(s) are waiting for a decision.");
            if (_payrollMissing) sec.Highlights.Add("Payroll is not finalised for every month in the period.");
            foreach (var h in sales.Highlights.Take(2)) sec.Highlights.Add(h);
            foreach (var h in marketing.Highlights.Take(2)) sec.Highlights.Add(h);
            foreach (var h in collectors.Highlights.Take(1)) sec.Highlights.Add(h);
            if (sec.Highlights.Count == 0) sec.Highlights.Add("Nothing needs urgent attention in this period.");

            // top lines per department
            sec.Tables.Add(new ReportTable
            {
                Title = "Teams at a glance",
                Columns = new[] { "Department", "Employees", "Attendance %", "Late", "Absent", "Leave days" },
                Rows = c.Emps.Values.GroupBy(e => e.Dept).OrderBy(g => g.Key).Select(g =>
                {
                    var a = g.Select(e => c.Att.GetValueOrDefault(e.Id) ?? new AttRow()).ToList();
                    return Row(g.Key.HasValue ? c.Depts.GetValueOrDefault(g.Key.Value, "-") : "No department", g.Count(), Pct(a.Sum(x => x.Present), a.Sum(x => x.WorkingDays - x.Leave)),
                        a.Sum(x => x.Late), a.Sum(x => x.Absent), g.Sum(e => c.LeaveDays.GetValueOrDefault(e.Id)).ToString("0.#", Inv));
                }).ToList()
            });
            sec.Notes.Add("Figures come straight from the CRM database at the time the report was generated.");
            return sec;
        }
    }
}
