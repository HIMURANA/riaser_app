import { Component, OnDestroy, OnInit, Signal, computed, effect, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { TooltipModule } from 'primeng/tooltip';
import { TableModule } from 'primeng/table';
import { Subscription } from 'rxjs';

import { UsersStore } from '@/store/user/users.store';
import { TimeClockService } from '@/time-clock/time-clock.service';
import { SignalRService } from '@/shared/services/signalr.service';
import { Router } from '@angular/router';
import { environment } from '@/environments/environment';
import { CommonService } from '@/shared/services/common.service';
import { LeaveService } from '@/leave/services/leave.service';
import { LeaveRecord } from '@/leave/models/leave.model';
import { HolidayResponse } from '@/time-clock/models/time-clock.model';
import { computeDayStatus, AttendanceDayStatus, DayCellData } from '@/time-clock/utils/attendance-status.util';
import { forkJoin, catchError, of } from 'rxjs';

export type ViewMode = 'Daily' | 'Weekly' | 'Monthly';

export interface DayColumn {
    date: Date;
    label: string;
    isOffDay: boolean;
    isToday: boolean;
    isHoliday: boolean;
    holidayName?: string;
}

export type CellData = DayCellData;

export interface EmployeeRow {
    userId: number;
    name: string;
    avatar: string;
    employeeId: string | null;
    designation: string;
    department: string;
    branch: string;
    todayStatus: AttendanceDayStatus;
    cells: CellData[];
}

@Component({
    selector: 'app-hr-attendance',
    standalone: true,
    imports: [CommonModule, FormsModule, ButtonModule, TooltipModule, TableModule],
    templateUrl: './hr-attendance.html',
    styleUrls: ['./hr-attendance.scss']
})
export class HrAttendance implements OnInit, OnDestroy {
    usersStore = inject(UsersStore);
    tcSvc = inject(TimeClockService);
    signalRService = inject(SignalRService);
    private router = inject(Router);
    private commonService = inject(CommonService);
    private leaveService = inject(LeaveService);

    private signalRSub = new Subscription();

    viewMode = signal<ViewMode>('Weekly');
    currentDate = signal<Date>(new Date());

    settings = signal<{ officeStartTime: number; officeEndTime: number | null; lateGraceTime: number; earlyExitGraceTime: number | null; lateExitGraceTime?: number | null; offDay: number[] } | null>(null);
    rawRecords = signal<any[]>([]);
    rawLeaves = signal<LeaveRecord[]>([]);
    rawHolidays = signal<HolidayResponse[]>([]);
    isLoading = signal<boolean>(false);
    selectedStatus = signal<'all' | 'present' | 'late' | 'earlyIn' | 'earlyExit' | 'absent' | 'off' | 'leave'>('all');

    // Users to display
    allUsers = this.usersStore.users;

    // Map of "year-month-day" -> holiday name, across the years the current date range touches
    // (h.date is Unix ms for UTC midnight of the calendar day, so read it back via UTC getters)
    holidayMap = computed<Map<string, string>>(() => {
        const map = new Map<string, string>();
        this.rawHolidays().forEach((h) => {
            const d = new Date(h.date);
            map.set(`${d.getUTCFullYear()}-${d.getUTCMonth()}-${d.getUTCDate()}`, h.name);
        });
        return map;
    });

    // ── Date Range Logic ──────────────────────────────────────────────────────

    dateRange = computed(() => {
        const d = this.currentDate();
        const mode = this.viewMode();
        let start = new Date(d);
        let end = new Date(d);

        if (mode === 'Daily') {
            start.setHours(0, 0, 0, 0);
            end.setHours(23, 59, 59, 999);
        } else if (mode === 'Weekly') {
            // Assuming week starts on Monday (1)
            const day = d.getDay() || 7; // Convert Sun (0) to 7
            start.setDate(d.getDate() - day + 1);
            start.setHours(0, 0, 0, 0);
            end = new Date(start);
            end.setDate(start.getDate() + 6);
            end.setHours(23, 59, 59, 999);
        } else if (mode === 'Monthly') {
            start = new Date(d.getFullYear(), d.getMonth(), 1);
            end = new Date(d.getFullYear(), d.getMonth() + 1, 0, 23, 59, 59, 999);
        }

        return { start, end };
    });

    columns = computed<DayColumn[]>(() => {
        const { start, end } = this.dateRange();
        const cols: DayColumn[] = [];
        const offDays = this.settings()?.offDay || [5]; // Default Friday
        const holidays = this.holidayMap();
        const today = new Date();
        today.setHours(0, 0, 0, 0);

        let curr = new Date(start);
        while (curr <= end) {
            const holidayName = holidays.get(`${curr.getFullYear()}-${curr.getMonth()}-${curr.getDate()}`);
            cols.push({
                date: new Date(curr),
                label: this.viewMode() === 'Monthly' ? curr.getDate().toString() : curr.toLocaleDateString('en-US', { weekday: 'short', month: 'short', day: 'numeric' }),
                isOffDay: offDays.includes(curr.getDay()),
                isToday: curr.getTime() === today.getTime(),
                isHoliday: !!holidayName,
                holidayName
            });
            curr.setDate(curr.getDate() + 1);
        }
        return cols;
    });

    // ── Matrix Generation ─────────────────────────────────────────────────────

    employeeRows = computed<EmployeeRow[]>(() => {
        const users = this.allUsers().filter((u) => !u.user?.isSuper && u.user?.isActive !== false);
        const records = this.rawRecords();
        const cols = this.columns();
        const st = this.settings();
        const now = new Date();

        const lateGraceLimit = st ? st.officeStartTime + st.lateGraceTime : 0; // Default if no settings
        const officeStartMin = st?.officeStartTime ?? 0;
        const earlyExitCutoffMin = st?.officeEndTime != null ? st.officeEndTime - (st?.earlyExitGraceTime ?? 0) : null;
        const lateExitCutoffMin = st?.officeEndTime != null ? st.officeEndTime + (st?.lateExitGraceTime ?? 0) : null;

        const rows: EmployeeRow[] = [];

        // Group records by user and date
        // userMap[userId][dateString] = record
        const userRecords: Record<number, Record<string, any>> = {};
        records.forEach((r) => {
            if (!r.clockStartTime) return;
            const d = new Date(r.clockStartTime);
            const dStr = `${d.getFullYear()}-${d.getMonth()}-${d.getDate()}`;
            if (!userRecords[r.userId]) userRecords[r.userId] = {};
            userRecords[r.userId][dStr] = r;
        });

        const leaves = this.rawLeaves();
        const userLeaves: Record<number, LeaveRecord[]> = {};
        leaves.forEach((l) => {
            if (l.status !== 'Approved' && !l.isApproved) return;
            const uid = l.userId || (l as any).user_id;
            if (!uid) return;
            if (!userLeaves[uid]) userLeaves[uid] = [];
            userLeaves[uid].push(l);
        });

        for (const u of users) {
            if (u.user?.isSuper) continue; // Skip super admins

            const firstRole = u.roles && u.roles.length > 0 ? u.roles[0] : null;

            const row: EmployeeRow = {
                userId: u.user.id,
                name: u.user.name,
                employeeId: u.user.employeeId ?? null,
                avatar: this.commonService.getAvatarUrl(u.user.imgUrl, u.user.name, {
                    size: 64,
                    background: '6366f1',
                    color: 'fff'
                }),
                designation: firstRole?.role?.name || 'Employee',
                department: firstRole?.role?.department?.name || '—',
                branch: firstRole?.branch?.name || '—',
                todayStatus: 'absent',
                cells: []
            };

            for (const col of cols) {
                const dStr = `${col.date.getFullYear()}-${col.date.getMonth()}-${col.date.getDate()}`;
                const rec = userRecords[u.user.id]?.[dStr];

                const cell = computeDayStatus(col.date, col.isOffDay, col.isHoliday, rec, userLeaves[u.user.id] ?? [], { officeStartMin, lateGraceLimit, earlyExitCutoffMin, lateExitCutoffMin }, now);

                if (col.isToday) {
                    row.todayStatus = cell.status;
                }

                row.cells.push(cell);
            }

            rows.push(row);
        }

        return rows;
    });

    // ── Summary Stats ─────────────────────────────────────────────────────────

    summaryStats = computed(() => {
        const rows = this.employeeRows();
        let totalPresent = 0;
        let totalLate = 0;
        let totalEarlyIn = 0;
        let totalEarlyExit = 0;
        let totalAbsent = 0;
        let totalOff = 0;
        let totalLeave = 0;

        for (const row of rows) {
            for (const cell of row.cells) {
                if (cell.status === 'present') totalPresent++;
                if (cell.status === 'late') totalLate++;
                if (cell.status === 'absent') totalAbsent++;
                if (cell.status === 'off') totalOff++;
                if (cell.status === 'leave') totalLeave++;
                if (cell.isEarlyIn) totalEarlyIn++;
                if (cell.isEarlyExit) totalEarlyExit++;
            }
        }

        return { totalPresent, totalLate, totalEarlyIn, totalEarlyExit, totalAbsent, totalOff, totalLeave };
    });

    filteredEmployeeRows = computed(() => {
        const rows = this.employeeRows();
        const filter = this.selectedStatus();

        if (filter === 'all') return rows;
        if (filter === 'earlyIn') return rows.filter((row) => row.cells.some((cell) => cell.isEarlyIn));
        if (filter === 'earlyExit') return rows.filter((row) => row.cells.some((cell) => cell.isEarlyExit));

        // Filter against the statuses actually visible in the current date range,
        // not `todayStatus` — that field only gets set when the range happens to
        // include the real calendar day, so filtering broke for any other date/period.
        return rows.filter((row) => row.cells.some((cell) => cell.status === filter));
    });

    constructor() {
        // Automatically fetch when date range changes
        effect(() => {
            const { start, end } = this.dateRange();
            this.fetchData(start.getTime(), end.getTime());
            this.fetchHolidays(start, end);
        });
    }

    ngOnInit(): void {
        this.usersStore.load();
        this.tcSvc.getTimeClockSettings().subscribe((res: any) => {
            if (res?.success) this.settings.set(res.data);
        });

        // Live-update: refresh the current date range whenever MidnightSyncService
        // (or any other server-side process) broadcasts new attendance data.
        this.signalRService.startConnection();
        this.signalRSub.add(
            this.signalRService.attendance$.subscribe((data) => {
                // null = BehaviorSubject seed (initial value before any push); skip it.
                if (data === null) return;
                const { start, end } = this.dateRange();
                this.fetchData(start.getTime(), end.getTime());
            })
        );
    }

    ngOnDestroy(): void {
        this.signalRSub.unsubscribe();
    }

    fetchData(start: number, end: number): void {
        this.isLoading.set(true);

        forkJoin({
            attendance: this.tcSvc.getHrOverview(start, end).pipe(catchError(() => of([]))),
            leaves: this.leaveService.getAllLeaves().pipe(catchError(() => of({ success: false, data: [] })))
        }).subscribe({
            next: (res) => {
                this.rawRecords.set(Array.isArray(res.attendance) ? res.attendance : ((res.attendance as any)?.data ?? []));
                this.rawLeaves.set(res.leaves?.data ?? []);
                this.isLoading.set(false);
            },
            error: () => {
                this.rawRecords.set([]);
                this.rawLeaves.set([]);
                this.isLoading.set(false);
            }
        });
    }

    fetchHolidays(start: Date, end: Date): void {
        const years = Array.from(new Set([start.getFullYear(), end.getFullYear()]));
        forkJoin(years.map((year) => this.tcSvc.getHolidays(year).pipe(catchError(() => of({ success: false, data: [] as HolidayResponse[] }))))).subscribe((results) => {
            this.rawHolidays.set(results.flatMap((r) => r.data ?? []));
        });
    }

    // ── Navigation Methods ────────────────────────────────────────────────────

    prevPeriod(): void {
        const d = new Date(this.currentDate());
        const mode = this.viewMode();
        if (mode === 'Daily') d.setDate(d.getDate() - 1);
        else if (mode === 'Weekly') d.setDate(d.getDate() - 7);
        else if (mode === 'Monthly') d.setMonth(d.getMonth() - 1);
        this.currentDate.set(d);
    }

    nextPeriod(): void {
        const d = new Date(this.currentDate());
        const mode = this.viewMode();
        if (mode === 'Daily') d.setDate(d.getDate() + 1);
        else if (mode === 'Weekly') d.setDate(d.getDate() + 7);
        else if (mode === 'Monthly') d.setMonth(d.getMonth() + 1);
        this.currentDate.set(d);
    }

    setMode(mode: ViewMode): void {
        this.viewMode.set(mode);
    }

    setStatusFilter(status: 'all' | 'present' | 'late' | 'earlyIn' | 'earlyExit' | 'absent' | 'off' | 'leave'): void {
        this.selectedStatus.set(status);
    }

    formatDuration(mins: number): string {
        if (!mins) return '-';
        const h = Math.floor(mins / 60);
        const m = mins % 60;
        return `${h}h ${m}m`;
    }

    mapsLink(lat: number, lng: number): string {
        return `https://www.google.com/maps?q=${lat},${lng}`;
    }

    formatTime(value: Date | null): string {
        if (!value) return '—';
        return value.toLocaleTimeString('en-US', { hour: '2-digit', minute: '2-digit', hour12: true });
    }

    getCellTimeEntries(cell: CellData): Array<{ label: string; type: 'in' | 'break' | 'out' | 'late' | 'early-in' | 'early-exit'; icon: string }> {
        const entries: Array<{ label: string; type: 'in' | 'break' | 'out' | 'late' | 'early-in' | 'early-exit'; icon: string }> = [];

        if (cell.punchIn) {
            entries.push({ label: `In ${this.formatTime(cell.punchIn)}`, type: 'in', icon: 'pi-sign-in' });
        }

        if (cell.isOnBreak) {
            entries.push({ label: 'Break', type: 'break', icon: 'pi-pause' });
        }

        if (cell.status === 'off') {
            entries.push({ label: 'Roster duty', type: 'break', icon: 'pi-briefcase' });
        }

        if (cell.status === 'late') {
            entries.push({ label: 'Late', type: 'late', icon: 'pi-exclamation-triangle' });
        }

        if (cell.isEarlyIn) {
            entries.push({ label: 'Early In', type: 'early-in', icon: 'pi-arrow-down-left' });
        }

        if (cell.isEarlyExit) {
            entries.push({ label: 'Early Exit', type: 'early-exit', icon: 'pi-sign-out' });
        }

        if (cell.punchOut) {
            entries.push({ label: `Out ${this.formatTime(cell.punchOut)}`, type: 'out', icon: 'pi-sign-out' });
        }

        return entries;
    }

    navigateToDetail(userId: number): void {
        this.router.navigate(['/attendance', userId]);
    }
}
