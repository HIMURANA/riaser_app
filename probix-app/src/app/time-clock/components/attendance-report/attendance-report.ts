import { CommonModule } from '@angular/common';
import { Component, computed, effect, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { catchError, forkJoin, of } from 'rxjs';

import { ButtonModule } from 'primeng/button';
import { ChartModule } from 'primeng/chart';
import { DatePickerModule } from 'primeng/datepicker';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { InputTextModule } from 'primeng/inputtext';
import { PopoverModule } from 'primeng/popover';
import { ProgressSpinnerModule } from 'primeng/progressspinner';
import { SelectModule } from 'primeng/select';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { TooltipModule } from 'primeng/tooltip';

import { EmployeeCell } from '@/shared/components/employee-cell/employee-cell';
import { CommonService } from '@/shared/services/common.service';
import { MasterDataStore } from '@/store/master/master-data.store';
import { MenuStore } from '@/store/user/menu.store';
import { UsersStore } from '@/store/user/users.store';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { LeaveService } from '@/leave/services/leave.service';
import { LeaveRecord } from '@/leave/models/leave.model';
import { TimeClockService } from '@/time-clock/time-clock.service';
import { AttendanceRiskThresholds, DEFAULT_ATTENDANCE_RISK_THRESHOLDS, EmployeeAttendanceSummary, ERiskLevel, HolidayResponse } from '@/time-clock/models/time-clock.model';
import { classifyAttendanceRisk, computeDayStatus, DayCellData } from '@/time-clock/utils/attendance-status.util';

type ReportMode = 'daily' | 'weekly' | 'monthly' | 'custom';
type GroupBy = 'employee' | 'branch' | 'department';

const startOfDay = (d: Date) => {
    const r = new Date(d);
    r.setHours(0, 0, 0, 0);
    return r;
};
const endOfDay = (d: Date) => {
    const r = new Date(d);
    r.setHours(23, 59, 59, 999);
    return r;
};
const addDays = (d: Date, n: number) => {
    const r = startOfDay(d);
    r.setDate(r.getDate() + n);
    return r;
};

/** One row of the report table — either a single employee, or an aggregated branch/department group. */
interface ReportRow {
    key: string;
    isGroup: boolean;
    userId?: number;
    name: string;
    employeeId?: string | null;
    employeeCount?: number;
    workingDays: number;
    presentDays: number;
    absentDays: number;
    lateCount: number;
    earlyExitCount: number;
    earlyInCount: number;
    lateExitCount: number;
    leaveDays: number;
    attendanceRatePercent: number;
    riskLevel: ERiskLevel;
    /** Only present for employee rows built client-side (daily/weekly/custom) — used for the trend chart. */
    cells?: DayCellData[];
}

const MONTH_OPTIONS = [
    { label: 'January', value: 1 },
    { label: 'February', value: 2 },
    { label: 'March', value: 3 },
    { label: 'April', value: 4 },
    { label: 'May', value: 5 },
    { label: 'June', value: 6 },
    { label: 'July', value: 7 },
    { label: 'August', value: 8 },
    { label: 'September', value: 9 },
    { label: 'October', value: 10 },
    { label: 'November', value: 11 },
    { label: 'December', value: 12 }
];

type SummableField = 'workingDays' | 'presentDays' | 'absentDays' | 'lateCount' | 'earlyExitCount' | 'earlyInCount' | 'lateExitCount' | 'leaveDays';

function sum(rows: ReportRow[], field: SummableField): number {
    return rows.reduce((acc, r) => acc + r[field], 0);
}

@Component({
    selector: 'app-attendance-report',
    standalone: true,
    imports: [CommonModule, FormsModule, ButtonModule, ChartModule, DatePickerModule, IconFieldModule, InputIconModule, InputTextModule, PopoverModule, ProgressSpinnerModule, SelectModule, TableModule, TagModule, TooltipModule, EmployeeCell],
    templateUrl: './attendance-report.html',
    styleUrls: ['../../../report/components/sales-report/sales-report.scss', './attendance-report.scss']
})
export class AttendanceReport {
    private tcSvc = inject(TimeClockService);
    private leaveService = inject(LeaveService);
    private commonService = inject(CommonService);
    private router = inject(Router);

    masterDataStore = inject(MasterDataStore);
    usersStore = inject(UsersStore);
    menuStore = inject(MenuStore);

    contentKeyEnum = ContentKeyEnum;
    permissionEnum = PermissionEnum;

    readonly today = startOfDay(new Date());
    monthOptions = MONTH_OPTIONS;
    yearOptions = Array.from({ length: 6 }, (_, i) => ({ label: `${this.today.getFullYear() - i}`, value: this.today.getFullYear() - i }));

    modes: { value: ReportMode; label: string }[] = [
        { value: 'daily', label: 'Daily' },
        { value: 'weekly', label: 'Weekly' },
        { value: 'monthly', label: 'Monthly Summary' },
        { value: 'custom', label: 'Custom Range' }
    ];

    groupings: { value: GroupBy; label: string }[] = [
        { value: 'employee', label: 'By Employee' },
        { value: 'branch', label: 'By Branch' },
        { value: 'department', label: 'By Department' }
    ];

    canView = computed(() => this.menuStore.hasPermission(this.contentKeyEnum.AttendanceReport, this.permissionEnum.Read));

    // ── Mode / period state ──────────────────────────────────────
    mode = signal<ReportMode>('monthly');
    anchor = signal<Date>(this.today);
    customRange = signal<Date[] | null>(null);
    selectedMonth = signal<number>(this.today.getMonth() + 1);
    selectedYear = signal<number>(this.today.getFullYear());

    // ── Filters ───────────────────────────────────────────────────
    branchId = signal<number | null>(null);
    departmentId = signal<number | null>(null);
    employeeId = signal<number | null>(null);
    groupBy = signal<GroupBy>('employee');

    showHelp = signal(false);
    isLoading = signal(false);

    // ── Raw data (Daily / Weekly / Custom) ───────────────────────
    private settings = signal<{ officeStartTime: number; officeEndTime: number | null; lateGraceTime: number; earlyExitGraceTime: number | null; lateExitGraceTime: number | null; offDay: number[] } & Partial<Record<keyof AttendanceRiskThresholds, number>> | null>(null);

    /** Configured attendance-risk thresholds (Time Clock Settings), falling back to the same defaults as the backend. */
    riskThresholds = computed<AttendanceRiskThresholds>(() => {
        const s = this.settings();
        return {
            dangerRateThreshold: s?.dangerRateThreshold ?? DEFAULT_ATTENDANCE_RISK_THRESHOLDS.dangerRateThreshold,
            dangerLateCount: s?.dangerLateCount ?? DEFAULT_ATTENDANCE_RISK_THRESHOLDS.dangerLateCount,
            dangerAbsentDays: s?.dangerAbsentDays ?? DEFAULT_ATTENDANCE_RISK_THRESHOLDS.dangerAbsentDays,
            dangerLeaveDays: s?.dangerLeaveDays ?? DEFAULT_ATTENDANCE_RISK_THRESHOLDS.dangerLeaveDays,
            warningRateThreshold: s?.warningRateThreshold ?? DEFAULT_ATTENDANCE_RISK_THRESHOLDS.warningRateThreshold,
            warningLateCount: s?.warningLateCount ?? DEFAULT_ATTENDANCE_RISK_THRESHOLDS.warningLateCount,
            warningAbsentDays: s?.warningAbsentDays ?? DEFAULT_ATTENDANCE_RISK_THRESHOLDS.warningAbsentDays,
            warningLeaveDays: s?.warningLeaveDays ?? DEFAULT_ATTENDANCE_RISK_THRESHOLDS.warningLeaveDays,
            veryGoodRateThreshold: s?.veryGoodRateThreshold ?? DEFAULT_ATTENDANCE_RISK_THRESHOLDS.veryGoodRateThreshold,
            veryGoodLateCount: s?.veryGoodLateCount ?? DEFAULT_ATTENDANCE_RISK_THRESHOLDS.veryGoodLateCount
        };
    });
    private rawRecords = signal<any[]>([]);
    private rawLeaves = signal<LeaveRecord[]>([]);
    private rawHolidays = signal<HolidayResponse[]>([]);

    // ── Raw data (Monthly Summary) ────────────────────────────────
    private monthlySummary = signal<EmployeeAttendanceSummary[]>([]);
    monthlySummaryError = signal<string | null>(null);

    /**
     * The weekday a "running week" starts on — the day right after the company's configured
     * weekend ends (Time Clock Settings → Weekly Off Days), not a hardcoded Monday. E.g. weekend
     * = Friday only -> week starts Saturday; weekend = Friday-Saturday -> week starts Sunday.
     */
    private weekStartDow = computed<number>(() => {
        const offDays = this.settings()?.offDay ?? [5]; // Default Friday, same fallback as the Attendance Sheet
        if (!offDays.length) return 1;
        const offSet = new Set(offDays);
        for (const d of offDays) {
            if (!offSet.has((d + 1) % 7)) return (d + 1) % 7;
        }
        return 1;
    });

    // ---- period / navigation (mirrors report/components/lead-report) ----
    range = computed<{ from: Date; to: Date }>(() => {
        const a = this.anchor();
        switch (this.mode()) {
            case 'daily':
                return { from: startOfDay(a), to: endOfDay(a) };
            case 'weekly': {
                const weekStart = this.weekStartDow();
                const diff = (a.getDay() - weekStart + 7) % 7;
                const start = addDays(a, -diff);
                return { from: start, to: endOfDay(addDays(start, 6)) };
            }
            case 'monthly': {
                const first = new Date(this.selectedYear(), this.selectedMonth() - 1, 1);
                const last = new Date(this.selectedYear(), this.selectedMonth(), 0);
                return { from: first, to: endOfDay(last) };
            }
            default: {
                const r = this.customRange();
                if (!r?.[0]) return { from: startOfDay(addDays(this.today, -6)), to: endOfDay(this.today) };
                return { from: startOfDay(r[0]), to: endOfDay(r[1] ?? r[0]) };
            }
        }
    });

    periodLabel = computed(() => {
        const { from, to } = this.range();
        const fmt = (d: Date, y = true) => d.toLocaleDateString('en-GB', { day: '2-digit', month: 'short', ...(y ? { year: 'numeric' } : {}) });
        if (this.mode() === 'monthly') return from.toLocaleDateString('en-GB', { month: 'long', year: 'numeric' });
        return from.getTime() === to.getTime() ? fmt(from) : `${fmt(from, false)} – ${fmt(to)}`;
    });

    // Navigation into a future day/week/month is allowed (it simply shows an empty report so far) —
    // HR may want to check ahead, e.g. a month that has just started.
    canGoNext = computed(() => this.mode() !== 'custom');

    setMode(m: ReportMode): void {
        this.mode.set(m);
        if (m !== 'custom') this.anchor.set(this.today);
    }

    step(dir: 1 | -1): void {
        const a = this.anchor();
        if (this.mode() === 'monthly') {
            let month = this.selectedMonth() + dir;
            let year = this.selectedYear();
            if (month < 1) {
                month = 12;
                year--;
            } else if (month > 12) {
                month = 1;
                year++;
            }
            this.selectedMonth.set(month);
            this.selectedYear.set(year);
            return;
        }
        // Future days/weeks are allowed too — just past today's data (nothing there yet).
        this.anchor.set(this.mode() === 'daily' ? addDays(a, dir) : addDays(a, 7 * dir));
    }

    reset(): void {
        this.mode.set('monthly');
        this.anchor.set(this.today);
        this.customRange.set(null);
        this.selectedMonth.set(this.today.getMonth() + 1);
        this.selectedYear.set(this.today.getFullYear());
        this.branchId.set(null);
        this.departmentId.set(null);
        this.employeeId.set(null);
        this.groupBy.set('employee');
    }

    goToRiskSettings(): void {
        this.router.navigate(['/time-clock-settings']);
    }

    // ---- filter options ----
    branchOptions = computed(() => this.masterDataStore.items.branches().map((b) => ({ label: b.name ?? `Branch ${b.id}`, value: b.id })));
    departmentOptions = computed(() => this.masterDataStore.items.departments().map((d) => ({ label: d.name ?? `Department ${d.id}`, value: d.id })));

    employeeOptions = computed(() => {
        const bId = this.branchId();
        const dId = this.departmentId();
        return this.usersStore
            .users()
            .filter((u) => !u.user?.isSuper && u.user?.isActive !== false)
            .filter((u) => {
                const role = u.roles?.[0];
                if (bId != null && role?.branchId !== bId) return false;
                if (dId != null && role?.role?.departmentId !== dId) return false;
                return true;
            })
            .map((u) => ({ label: u.user.name, value: u.user.id }));
    });

    onBranchChange(id: number | null): void {
        this.branchId.set(id);
        this.employeeId.set(null);
    }

    onDepartmentChange(id: number | null): void {
        this.departmentId.set(id);
        this.employeeId.set(null);
    }

    // ---- employees in scope, for the daily/weekly/custom client-side aggregation ----
    private scopedEmployees = computed(() => {
        const bId = this.branchId();
        const dId = this.departmentId();
        const eId = this.employeeId();
        return this.usersStore
            .users()
            .filter((u) => !u.user?.isSuper && u.user?.isActive !== false)
            .filter((u) => {
                if (eId != null && u.user.id !== eId) return false;
                const role = u.roles?.[0];
                if (bId != null && role?.branchId !== bId) return false;
                if (dId != null && role?.role?.departmentId !== dId) return false;
                return true;
            });
    });

    private holidayMap = computed<Map<string, string>>(() => {
        const map = new Map<string, string>();
        this.rawHolidays().forEach((h) => {
            const d = new Date(h.date);
            map.set(`${d.getUTCFullYear()}-${d.getUTCMonth()}-${d.getUTCDate()}`, h.name);
        });
        return map;
    });

    columns = computed<{ date: Date; label: string; isOffDay: boolean; isHoliday: boolean }[]>(() => {
        const { from, to } = this.range();
        const offDays = this.settings()?.offDay ?? [5];
        const holidays = this.holidayMap();
        const cols: { date: Date; label: string; isOffDay: boolean; isHoliday: boolean }[] = [];
        let curr = new Date(from);
        while (curr <= to) {
            const holidayName = holidays.get(`${curr.getUTCFullYear()}-${curr.getUTCMonth()}-${curr.getUTCDate()}`);
            cols.push({
                date: new Date(curr),
                label: curr.toLocaleDateString('en-US', { month: 'short', day: 'numeric' }),
                isOffDay: offDays.includes(curr.getDay()),
                isHoliday: !!holidayName
            });
            curr = addDays(curr, 1);
        }
        return cols;
    });

    /** Per-employee, per-day cells for Daily/Weekly/Custom — built with the same rules as the Attendance Sheet. */
    private dailyEmployeeRows = computed<ReportRow[]>(() => {
        if (this.mode() === 'monthly') return [];

        const cols = this.columns();
        const st = this.settings();
        const officeStartMin = st?.officeStartTime ?? 0;
        const lateGraceLimit = officeStartMin + (st?.lateGraceTime ?? 0);
        const earlyExitCutoffMin = st?.officeEndTime != null ? st.officeEndTime - (st?.earlyExitGraceTime ?? 0) : null;
        const lateExitCutoffMin = st?.officeEndTime != null ? st.officeEndTime + (st?.lateExitGraceTime ?? 0) : null;
        const now = new Date();

        const userRecords: Record<number, Record<string, any>> = {};
        this.rawRecords().forEach((r) => {
            if (!r.clockStartTime) return;
            const d = new Date(r.clockStartTime);
            const key = `${d.getFullYear()}-${d.getMonth()}-${d.getDate()}`;
            (userRecords[r.userId] ??= {})[key] = r;
        });

        const userLeaves: Record<number, LeaveRecord[]> = {};
        this.rawLeaves().forEach((l) => {
            if (l.status !== 'Approved' && !l.isApproved) return;
            const uid = l.userId ?? l.user_id;
            if (!uid) return;
            (userLeaves[uid] ??= []).push(l);
        });

        return this.scopedEmployees().map((u) => {
            const cells = cols.map((col) => {
                const key = `${col.date.getFullYear()}-${col.date.getMonth()}-${col.date.getDate()}`;
                const rec = userRecords[u.user.id]?.[key];
                return computeDayStatus(col.date, col.isOffDay, col.isHoliday, rec, userLeaves[u.user.id] ?? [], { officeStartMin, lateGraceLimit, earlyExitCutoffMin, lateExitCutoffMin }, now);
            });

            const workingDays = cells.filter((c) => c.status !== 'off' && c.status !== 'future').length;
            const presentDays = cells.filter((c) => c.status === 'present' || c.status === 'late').length;
            const lateCount = cells.filter((c) => c.status === 'late').length;
            const absentDays = cells.filter((c) => c.status === 'absent').length;
            const leaveDays = cells.filter((c) => c.status === 'leave').length;
            const earlyExitCount = cells.filter((c) => c.isEarlyExit).length;
            const earlyInCount = cells.filter((c) => c.isEarlyIn).length;
            const lateExitCount = cells.filter((c) => c.isLateExit).length;
            const attendanceRatePercent = workingDays > 0 ? Math.round(((presentDays + leaveDays) / workingDays) * 1000) / 10 : 100;

            const role = u.roles?.[0];
            return {
                key: `emp-${u.user.id}`,
                isGroup: false,
                userId: u.user.id,
                name: u.user.name,
                employeeId: u.user.employeeId ?? null,
                branch: role?.branch?.name || '—',
                department: role?.role?.department?.name || '—',
                workingDays,
                presentDays,
                absentDays,
                lateCount,
                earlyExitCount,
                earlyInCount,
                lateExitCount,
                leaveDays,
                attendanceRatePercent,
                riskLevel: classifyAttendanceRisk(attendanceRatePercent, lateCount, absentDays, leaveDays, this.riskThresholds()),
                cells
            } as ReportRow & { branch: string; department: string };
        });
    });

    private monthlyEmployeeRows = computed<ReportRow[]>(() => {
        if (this.mode() !== 'monthly') return [];
        return this.monthlySummary().map((m) => ({
            key: `emp-${m.userId}`,
            isGroup: false,
            userId: m.userId,
            name: m.name,
            employeeId: m.employeeId ?? null,
            branch: m.branchName || '—',
            department: m.departmentName || '—',
            workingDays: m.workingDays,
            presentDays: m.presentDays,
            absentDays: m.absentDays,
            lateCount: m.lateCount,
            earlyExitCount: m.earlyExitCount,
            earlyInCount: m.earlyInCount,
            lateExitCount: m.lateExitCount,
            leaveDays: m.leaveDays,
            attendanceRatePercent: m.attendanceRatePercent,
            riskLevel: m.riskLevel
        })) as (ReportRow & { branch: string; department: string })[];
    });

    /** Flat, per-employee rows for the current mode — always ungrouped (used for KPIs/charts/CSV drill-through). */
    employeeRows = computed<(ReportRow & { branch: string; department: string })[]>(() => (this.mode() === 'monthly' ? (this.monthlyEmployeeRows() as any) : (this.dailyEmployeeRows() as any)));

    /** Table rows: flat per-employee, or aggregated per branch/department depending on the grouping toggle. */
    displayRows = computed<ReportRow[]>(() => {
        const rows = this.employeeRows();
        const groupBy = this.groupBy();
        if (groupBy === 'employee') return rows;

        const groups = new Map<string, (ReportRow & { branch: string; department: string })[]>();
        rows.forEach((r) => {
            const key = groupBy === 'branch' ? r.branch : r.department;
            (groups.get(key) ?? groups.set(key, []).get(key)!)!.push(r);
        });

        // Risk thresholds (Warning/Danger late-arrivals, absent-days, leave-days) are all defined per
        // single employee per month — summing them across a branch/department would make almost any
        // group of a handful of employees cross "Danger" regardless of how well each one is actually
        // doing. So Late/Absent/Leave/Early-Exit are averaged per employee for grouped rows (like
        // Attendance Rate already was), and it's that average the risk badge is computed from —
        // not the raw team total.
        const perEmployeeAvg = (members: ReportRow[], field: SummableField): number => (members.length ? Math.round((sum(members, field) / members.length) * 10) / 10 : 0);

        return Array.from(groups.entries())
            .map(([key, members]) => {
                const workingDays = perEmployeeAvg(members, 'workingDays');
                const presentDays = perEmployeeAvg(members, 'presentDays');
                const absentDays = perEmployeeAvg(members, 'absentDays');
                const lateCount = perEmployeeAvg(members, 'lateCount');
                const earlyExitCount = perEmployeeAvg(members, 'earlyExitCount');
                const earlyInCount = perEmployeeAvg(members, 'earlyInCount');
                const lateExitCount = perEmployeeAvg(members, 'lateExitCount');
                const leaveDays = perEmployeeAvg(members, 'leaveDays');
                const avgRate = members.length ? Math.round((members.reduce((a, m) => a + m.attendanceRatePercent, 0) / members.length) * 10) / 10 : 100;
                return {
                    key: `grp-${groupBy}-${key}`,
                    isGroup: true,
                    name: key,
                    employeeCount: members.length,
                    workingDays,
                    presentDays,
                    absentDays,
                    lateCount,
                    earlyExitCount,
                    earlyInCount,
                    lateExitCount,
                    leaveDays,
                    attendanceRatePercent: avgRate,
                    riskLevel: classifyAttendanceRisk(avgRate, lateCount, absentDays, leaveDays, this.riskThresholds())
                } as ReportRow;
            })
            .sort((a, b) => a.name.localeCompare(b.name));
    });

    // ---- Table search ----
    // Filters displayRows() directly rather than going through PrimeNG's internal filterGlobal
    // state, so the table always reflects exactly what's typed with no stale-filter edge cases
    // when the underlying data (mode/date/filters) changes.
    searchTerm = signal('');

    filteredDisplayRows = computed<ReportRow[]>(() => {
        const term = this.searchTerm().trim().toLowerCase();
        const rows = this.displayRows();
        if (!term) return rows;
        // Grouped rows have no employee id of their own — search their branch/department name only.
        if (this.groupBy() !== 'employee') return rows.filter((r) => r.name.toLowerCase().includes(term));
        return rows.filter((r) => r.name.toLowerCase().includes(term) || (r.employeeId ?? '').toLowerCase().includes(term));
    });

    searchPlaceholder = computed(() => {
        switch (this.groupBy()) {
            case 'branch':
                return 'Search by branch name';
            case 'department':
                return 'Search by department name';
            default:
                return 'Search by name or employee ID';
        }
    });

    // ---- KPIs ----
    kpis = computed(() => {
        const rows = this.employeeRows();
        const avgRate = rows.length ? Math.round((rows.reduce((a, r) => a + r.attendanceRatePercent, 0) / rows.length) * 10) / 10 : 0;
        return {
            employeeCount: rows.length,
            present: sum(rows, 'presentDays'),
            absent: sum(rows, 'absentDays'),
            late: sum(rows, 'lateCount'),
            leave: sum(rows, 'leaveDays'),
            avgRate
        };
    });

    /** Employees (or groups, if grouped) currently at Warning/Danger risk — the "who needs attention" list. */
    riskAlerts = computed(() => {
        return this.displayRows()
            .filter((r) => r.riskLevel === 'Warning' || r.riskLevel === 'Danger')
            .sort((a, b) => (a.riskLevel === b.riskLevel ? b.lateCount + b.absentDays - (a.lateCount + a.absentDays) : a.riskLevel === 'Danger' ? -1 : 1));
    });

    /** Table "Attendance Rate" cell color bucket — mirrors the Warning/Danger rate cutoffs. */
    rateClass(rate: number): 'good' | 'mid' | 'low' {
        const t = this.riskThresholds();
        if (rate < t.dangerRateThreshold) return 'low';
        if (rate < t.warningRateThreshold) return 'mid';
        return 'good';
    }

    // ---- Charts ----
    doughnutData = computed(() => {
        const rows = this.employeeRows();
        const presentTotal = sum(rows, 'presentDays');
        const lateTotal = sum(rows, 'lateCount');
        const onTime = Math.max(0, presentTotal - lateTotal);
        const leave = sum(rows, 'leaveDays');
        const absent = sum(rows, 'absentDays');
        return {
            labels: ['On Time', 'Late', 'On Leave', 'Absent'],
            datasets: [
                {
                    data: [onTime, lateTotal, leave, absent],
                    backgroundColor: ['#22c55e', '#f59e0b', '#3b82f6', '#ef4444'],
                    hoverBackgroundColor: ['#16a34a', '#d97706', '#2563eb', '#dc2626'],
                    borderWidth: 3,
                    borderColor: 'transparent',
                    hoverOffset: 6
                }
            ]
        };
    });

    doughnutOptions = {
        maintainAspectRatio: false,
        cutout: '68%',
        plugins: {
            legend: { display: false },
            tooltip: { callbacks: { label: (ctx: any) => ` ${ctx.label}: ${ctx.parsed}` } }
        }
    };

    doughnutLegend = computed(() => {
        const d = this.doughnutData().datasets[0].data as number[];
        const labels = this.doughnutData().labels as string[];
        const colors = this.doughnutData().datasets[0].backgroundColor as string[];
        const total = d.reduce((a, b) => a + b, 0) || 1;
        return labels.map((label, i) => ({ label, count: d[i], color: colors[i], pct: Math.round((d[i] / total) * 100) }));
    });

    doughnutTotal = computed(() => this.doughnutLegend().reduce((a, i) => a + i.count, 0));
    hasDoughnutData = computed(() => this.doughnutTotal() > 0);

    rankingData = computed(() => {
        const score = (r: ReportRow) => r.lateCount + r.absentDays + r.leaveDays;
        const rows = [...this.displayRows()]
            .sort((a, b) => score(b) - score(a))
            .filter((r) => score(r) > 0)
            .slice(0, 8);
        return {
            labels: rows.map((r) => r.name),
            datasets: [
                { label: 'Late', data: rows.map((r) => r.lateCount), backgroundColor: '#f59e0b', borderRadius: 4 },
                { label: 'Absent', data: rows.map((r) => r.absentDays), backgroundColor: '#ef4444', borderRadius: 4 },
                { label: 'Leave', data: rows.map((r) => r.leaveDays), backgroundColor: '#3b82f6', borderRadius: 4 }
            ]
        };
    });

    rankingOptions = {
        indexAxis: 'y' as const,
        maintainAspectRatio: false,
        plugins: { legend: { position: 'bottom' as const } },
        scales: { x: { stacked: true, beginAtZero: true, ticks: { precision: 0 } }, y: { stacked: true } }
    };

    hasRankingData = computed(() => this.rankingData().labels.length > 0);

    /** Early In and Late Exit are positive (green) — arriving early / staying late; Early Exit (amber) is the one that needs a closer look. */
    punctualityData = computed(() => {
        const rows = this.employeeRows();
        return {
            labels: ['Early In', 'Early Exit', 'Late Exit'],
            datasets: [
                {
                    data: [sum(rows, 'earlyInCount'), sum(rows, 'earlyExitCount'), sum(rows, 'lateExitCount')],
                    backgroundColor: ['#22c55e', '#f59e0b', '#22c55e'],
                    borderRadius: 4
                }
            ]
        };
    });

    punctualityOptions = {
        maintainAspectRatio: false,
        plugins: { legend: { display: false } },
        scales: { y: { beginAtZero: true, ticks: { precision: 0 } } }
    };

    hasPunctualityData = computed(() => (this.punctualityData().datasets[0].data as number[]).some((v) => v > 0));

    // Shown as text next to the chart so the exact counts are always visible, even for a category
    // whose bar is too small to see next to a much larger one.
    punctualityLegend = computed(() => {
        const d = this.punctualityData();
        const values = d.datasets[0].data as number[];
        const colors = d.datasets[0].backgroundColor as string[];
        return d.labels.map((label, i) => ({ label, count: values[i], color: colors[i] }));
    });

    /** Daily attendance-rate trend across the period — only meaningful when the period spans more than one day. */
    trendData = computed(() => {
        if (this.mode() === 'monthly' || this.mode() === 'daily') return null;
        const daily = this.dailyEmployeeRows();
        const cols = this.columns();
        if (!daily.length || cols.length < 2) return null;

        const points = cols.map((col, i) => {
            let working = 0;
            let attended = 0;
            daily.forEach((r) => {
                const cell = r.cells?.[i];
                if (!cell || cell.status === 'off' || cell.status === 'future') return;
                working++;
                if (cell.status === 'present' || cell.status === 'late' || cell.status === 'leave') attended++;
            });
            return { label: col.label, rate: working > 0 ? Math.round((attended / working) * 100) : null };
        });

        return {
            labels: points.map((p) => p.label),
            datasets: [{ label: 'Attendance rate %', data: points.map((p) => p.rate), borderColor: '#6366f1', backgroundColor: 'rgba(99, 102, 241, 0.12)', fill: true, tension: 0.35, pointRadius: 3, spanGaps: true }]
        };
    });

    trendOptions = {
        maintainAspectRatio: false,
        plugins: { legend: { display: false } },
        scales: { y: { beginAtZero: true, max: 100, ticks: { callback: (v: number) => `${v}%` } } }
    };

    // ---- data fetching ----
    constructor() {
        this.usersStore.load();

        // Office hours/grace-periods + attendance-risk thresholds — same for every mode, fetched once
        // (not just for Daily/Weekly/Custom) so the help panel always shows the real configured numbers.
        this.tcSvc.getTimeClockSettings().subscribe((res) => {
            if (res?.success && res.data) this.settings.set(res.data);
        });

        // Daily / Weekly / Custom: pull raw punches + leaves + holidays and aggregate client-side.
        effect(() => {
            const mode = this.mode();
            const { from, to } = this.range();
            if (mode === 'monthly' || !this.canView()) return;
            this.fetchOperationalData(from, to);
        });

        // Monthly Summary: backend does the aggregation, scoped by the same branch/department/employee filters.
        effect(() => {
            const mode = this.mode();
            const month = this.selectedMonth();
            const year = this.selectedYear();
            const bId = this.branchId();
            const dId = this.departmentId();
            const eId = this.employeeId();
            if (mode !== 'monthly' || !this.canView()) return;
            this.fetchMonthlySummary(month, year, bId, dId, eId);
        });
    }

    private fetchOperationalData(from: Date, to: Date): void {
        this.isLoading.set(true);

        forkJoin({
            attendance: this.tcSvc.getHrOverview(from.getTime(), to.getTime()).pipe(catchError(() => of([]))),
            leaves: this.leaveService.getAllLeaves().pipe(catchError(() => of({ success: false, data: [] as LeaveRecord[] })))
        }).subscribe((res) => {
            this.rawRecords.set(Array.isArray(res.attendance) ? res.attendance : ((res.attendance as any)?.data ?? []));
            this.rawLeaves.set(res.leaves?.data ?? []);
            this.isLoading.set(false);
        });

        const years = Array.from(new Set([from.getFullYear(), to.getFullYear()]));
        forkJoin(years.map((y) => this.tcSvc.getHolidays(y).pipe(catchError(() => of({ success: false, data: [] as HolidayResponse[] }))))).subscribe((results) => {
            this.rawHolidays.set(results.flatMap((r) => r.data ?? []));
        });
    }

    private fetchMonthlySummary(month: number, year: number, branchId: number | null, departmentId: number | null, userId: number | null): void {
        this.isLoading.set(true);
        this.monthlySummaryError.set(null);
        this.tcSvc.getMonthlySummary(month, year, { branchId, departmentId, userId }).subscribe({
            next: (res) => {
                if (res.success) {
                    this.monthlySummary.set(res.data ?? []);
                } else {
                    this.monthlySummary.set([]);
                    this.monthlySummaryError.set(res.message ?? 'Could not load the monthly summary.');
                }
                this.isLoading.set(false);
            },
            error: (err) => {
                this.monthlySummary.set([]);
                this.monthlySummaryError.set(err?.error?.message ?? 'Could not load the monthly summary.');
                this.isLoading.set(false);
            }
        });
    }

    // ---- row actions ----
    onRowClick(row: ReportRow): void {
        if (row.isGroup) {
            if (this.groupBy() === 'branch') {
                const branch = this.masterDataStore.items.branches().find((b) => b.name === row.name);
                this.branchId.set(branch?.id ?? null);
            } else if (this.groupBy() === 'department') {
                const dept = this.masterDataStore.items.departments().find((d) => d.name === row.name);
                this.departmentId.set(dept?.id ?? null);
            }
            this.groupBy.set('employee');
            return;
        }
        if (row.userId != null) this.router.navigate(['/attendance', row.userId]);
    }

    riskSeverity(risk: ERiskLevel): 'success' | 'info' | 'warn' | 'danger' {
        switch (risk) {
            case 'VeryGood':
                return 'success';
            case 'Warning':
                return 'warn';
            case 'Danger':
                return 'danger';
            default:
                return 'info';
        }
    }

    riskLabel(risk: ERiskLevel): string {
        return risk === 'VeryGood' ? 'Very Good' : risk;
    }

    riskReason(row: ReportRow): string {
        const t = this.riskThresholds();
        if (row.riskLevel === 'VeryGood') return `Meets Very Good criteria: rate ≥ ${t.veryGoodRateThreshold}%, late < ${t.veryGoodLateCount}, no absences, no leave.`;
        if (row.riskLevel === 'Good') return 'Meets attendance expectations.';
        const reasons: string[] = [];
        if (row.attendanceRatePercent < t.dangerRateThreshold || row.attendanceRatePercent < t.warningRateThreshold) reasons.push(`attendance rate ${row.attendanceRatePercent}%`);
        if (row.lateCount >= t.warningLateCount) reasons.push(`${row.lateCount} late arrivals`);
        if (row.absentDays > 0) reasons.push(`${row.absentDays} absent day(s)`);
        if (row.leaveDays >= t.warningLeaveDays) reasons.push(`${row.leaveDays} leave day(s)`);
        return reasons.length ? `Flagged for: ${reasons.join(', ')}.` : '';
    }

    /** Short rule-type line shown above the risk breakdown popover. */
    riskRuleNote(risk: ERiskLevel): string {
        if (risk === 'VeryGood') return 'All four conditions below must hold at once — this is the highest tier.';
        if (risk === 'Good') return "Doesn't (yet) cross into Warning below, but isn't Very Good either.";
        return 'Triggers if ANY ONE of these four is crossed:';
    }

    /**
     * Per-metric breakdown behind the risk badge — the actual value against both the Warning and
     * Danger cutoffs, so it's clear exactly which condition(s) put the employee in this tier.
     */
    riskMetrics(row: ReportRow): { label: string; value: string; warningCutoff: string; dangerCutoff: string; status: 'ok' | 'warn' | 'danger' }[] {
        const t = this.riskThresholds();

        const rateStatus: 'ok' | 'warn' | 'danger' = row.attendanceRatePercent < t.dangerRateThreshold ? 'danger' : row.attendanceRatePercent < t.warningRateThreshold ? 'warn' : 'ok';
        const lateStatus: 'ok' | 'warn' | 'danger' = row.lateCount >= t.dangerLateCount ? 'danger' : row.lateCount >= t.warningLateCount ? 'warn' : 'ok';
        const absentStatus: 'ok' | 'warn' | 'danger' = row.absentDays >= t.dangerAbsentDays ? 'danger' : row.absentDays >= t.warningAbsentDays ? 'warn' : 'ok';
        const leaveStatus: 'ok' | 'warn' | 'danger' = row.leaveDays >= t.dangerLeaveDays ? 'danger' : row.leaveDays >= t.warningLeaveDays ? 'warn' : 'ok';

        return [
            { label: 'Attendance Rate', value: `${row.attendanceRatePercent}%`, warningCutoff: `below ${t.warningRateThreshold}%`, dangerCutoff: `below ${t.dangerRateThreshold}%`, status: rateStatus },
            { label: 'Late Arrivals', value: `${row.lateCount}`, warningCutoff: `${t.warningLateCount}+`, dangerCutoff: `${t.dangerLateCount}+`, status: lateStatus },
            { label: 'Absent Days', value: `${row.absentDays}`, warningCutoff: `${t.warningAbsentDays}+`, dangerCutoff: `${t.dangerAbsentDays}+`, status: absentStatus },
            { label: 'Leave Days', value: `${row.leaveDays}`, warningCutoff: `${t.warningLeaveDays}+`, dangerCutoff: `${t.dangerLeaveDays}+`, status: leaveStatus }
        ];
    }

    exportCsv(): void {
        const rows = this.filteredDisplayRows();
        const grouped = this.groupBy() !== 'employee';
        const headers = grouped
            ? ['Group', 'Employees', 'Working Days (avg)', 'Present (avg)', 'Absent (avg)', 'Late (avg)', 'Early Exit (avg)', 'Leave (avg)', 'Attendance Rate %', 'Risk']
            : ['Employee', 'Working Days', 'Present', 'Absent', 'Late', 'Early Exit', 'Leave', 'Attendance Rate %', 'Risk'];

        const lines = [headers.join(',')];
        rows.forEach((r) => {
            const cells = grouped ? [r.name, r.employeeCount ?? '', r.workingDays, r.presentDays, r.absentDays, r.lateCount, r.earlyExitCount, r.leaveDays, r.attendanceRatePercent, r.riskLevel] : [r.name, r.workingDays, r.presentDays, r.absentDays, r.lateCount, r.earlyExitCount, r.leaveDays, r.attendanceRatePercent, r.riskLevel];
            lines.push(cells.map((v) => `"${String(v).replace(/"/g, '""')}"`).join(','));
        });

        const blob = new Blob(['﻿' + lines.join('\n')], { type: 'text/csv;charset=utf-8;' });
        const url = window.URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url;
        a.download = `attendance-report-${this.mode()}-${this.today.toISOString().slice(0, 10)}.csv`;
        a.click();
        window.URL.revokeObjectURL(url);
    }
}
