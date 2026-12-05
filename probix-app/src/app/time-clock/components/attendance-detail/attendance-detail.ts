import { Component, computed, effect, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { TooltipModule } from 'primeng/tooltip';
import { SelectModule } from 'primeng/select';
import { SkeletonModule } from 'primeng/skeleton';
import { TagModule } from 'primeng/tag';
import { ButtonModule } from 'primeng/button';
import { DatePickerModule } from 'primeng/datepicker';
import { DialogModule } from 'primeng/dialog';
import { TextareaModule } from 'primeng/textarea';
import { ToastModule } from 'primeng/toast';
import { MessageService } from 'primeng/api';

import { TimeClockService } from '@/time-clock/time-clock.service';
import { UsersStore } from '@/store/user/users.store';
import { CommonService } from '@/shared/services/common.service';
import { UserRoles } from '@/auth/auth.model';
import { AuthService } from '@/auth/services/auth.service';
import { YearTotalPipe, YearTotalMinPipe } from './attendance-detail.pipes';
import { UserNamePipe } from '@/shared/pipes/user-name.pipe';
import { environment } from '@/environments/environment';
import { LeaveService } from '@/leave/services/leave.service';
import { LeaveRecord } from '@/leave/models/leave.model';
import { HolidayResponse } from '@/time-clock/models/time-clock.model';
import { MenuStore } from '@/store/user/menu.store';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { forkJoin, catchError, of } from 'rxjs';

// ─── Models ──────────────────────────────────────────────────────────────────

export interface DayRecord {
    date: Date;
    dayNum: number; // 1–31
    dayOfWeek: number; // 0=Sun … 6=Sat
    isOffDay: boolean;
    isToday: boolean;
    isFuture: boolean;
    isCurrentMonth: boolean;

    hasData: boolean;
    punchIn: Date | null;
    punchOut: Date | null;
    totalMinutes: number; // clocked minutes
    isLate: boolean;
    isEarlyIn: boolean;
    isEarlyExit: boolean;
    isLateExit: boolean;
    isOnBreak: boolean;
    isBeforeLive: boolean; // date is before the app's go-live date — not tracked
    status: 'present' | 'late' | 'absent' | 'offday' | 'future' | 'leave' | 'holiday';
    leaveName?: string;
    holidayName?: string;

    timeClockId: number | null;
    inLat: number | null;
    inLng: number | null;
    outLat: number | null;
    outLng: number | null;
    isEdited: boolean;
    editedBy: number | null;
    editedAt: number | null;
}

export interface MonthSummary {
    monthIndex: number; // 0-based
    monthName: string;
    present: number;
    late: number;
    earlyIn: number;
    earlyExit: number;
    lateExit: number;
    absent: number; // working days without clock-in
    leave: number;
    offDays: number;
    holiday: number;
    /** Off days / holidays the employee actually worked (punched in). */
    dayOffWork: number;
    dayOffMinutes: number;
    totalMinutes: number;
    avgPunchInMinutes: number | null;
}

const MONTHS = ['January', 'February', 'March', 'April', 'May', 'June', 'July', 'August', 'September', 'October', 'November', 'December'];

// App went live this month — no attendance data exists (or should be counted) before this date.
const APP_LIVE_YEAR = 2026;
const APP_LIVE_MONTH_INDEX = 7; // August (0-based)
const APP_LIVE_DATE = new Date(APP_LIVE_YEAR, APP_LIVE_MONTH_INDEX, 1);

// ─── Component ───────────────────────────────────────────────────────────────

@Component({
    selector: 'app-attendance-detail',
    standalone: true,
    imports: [CommonModule, FormsModule, TooltipModule, SelectModule, SkeletonModule, TagModule, ButtonModule, DatePickerModule, DialogModule, TextareaModule, ToastModule, YearTotalPipe, YearTotalMinPipe, UserNamePipe],
    providers: [MessageService],
    templateUrl: './attendance-detail.html',
    styleUrl: './attendance-detail.scss'
})
export class AttendanceDetail implements OnInit {
    private route = inject(ActivatedRoute);
    private router = inject(Router);
    private tcSvc = inject(TimeClockService);
    usersStore = inject(UsersStore);
    private commonSvc = inject(CommonService);
    private authService = inject(AuthService);
    private leaveService = inject(LeaveService);
    private messageService = inject(MessageService);
    menuStore = inject(MenuStore);
    contentKeyEnum = ContentKeyEnum;
    permissionEnum = PermissionEnum;

    // ── State ─────────────────────────────────────────────────────────────────
    userId = signal<number>(0);
    userRole = signal<UserRoles | null>(null);

    selectedYear = signal<number>(2026);
    activeMonthIdx = signal<number>(new Date().getFullYear() === APP_LIVE_YEAR && new Date().getMonth() < APP_LIVE_MONTH_INDEX ? APP_LIVE_MONTH_INDEX : new Date().getMonth());

    // Expose live-date constants to the template (month tab cutoff)
    readonly appLiveYear = APP_LIVE_YEAR;
    readonly appLiveMonthIndex = APP_LIVE_MONTH_INDEX;

    rawRecords = signal<any[]>([]); // API response: list of TimeClock objects
    rawLeaves = signal<LeaveRecord[]>([]); // API response: leaves
    rawHolidays = signal<HolidayResponse[]>([]); // API response: holidays for selectedYear
    settings = signal<{ officeStartTime: number; officeEndTime: number | null; lateGraceTime: number; earlyExitGraceTime: number | null; lateExitGraceTime: number | null; offDay: number[]; allowEditOffDayAttendance?: boolean | null } | null>(null);
    isLoading = signal<boolean>(true);
    hasError = signal<boolean>(false);

    // Map of "year-month-day" -> holiday name, for the currently selected year
    // (h.date is Unix ms for UTC midnight of the calendar day, so read it back via UTC getters)
    holidayMap = computed<Map<string, string>>(() => {
        const map = new Map<string, string>();
        this.rawHolidays().forEach((h) => {
            const d = new Date(h.date);
            map.set(`${d.getUTCFullYear()}-${d.getUTCMonth()}-${d.getUTCDate()}`, h.name);
        });
        return map;
    });

    // ── Year options ──────────────────────────────────────────────────────────
    yearOptions = [
        { label: '2026', value: 2026 },
        { label: '2027', value: 2027 },
        { label: '2028', value: 2028 },
        { label: '2029', value: 2029 },
        { label: '2030', value: 2030 }
    ];

    months = MONTHS;

    // ── Derived: full year of day records ────────────────────────────────────
    yearDays = computed<DayRecord[][]>(() => {
        const year = this.selectedYear();
        const records = this.rawRecords();
        const leaves = this.rawLeaves();
        const validLeaves = leaves.filter((l) => l.status === 'Approved' || l.isApproved);
        const cfg = this.settings();
        const offDays = cfg?.offDay ?? [];
        const allowedMin = (cfg?.officeStartTime ?? 0) + (cfg?.lateGraceTime ?? 0);
        const officeStartMin = cfg?.officeStartTime ?? 0;
        const earlyExitCutoffMin = cfg?.officeEndTime != null ? cfg.officeEndTime - (cfg?.earlyExitGraceTime ?? 0) : null;
        const lateExitCutoffMin = cfg?.officeEndTime != null ? cfg.officeEndTime + (cfg?.lateExitGraceTime ?? 0) : null;
        const holidays = this.holidayMap();
        const today = new Date();

        // Index records by date string yyyy-mm-dd
        const recMap = new Map<string, any>();
        records.forEach((rec) => {
            if (!rec.clockStartTime) return;
            const d = new Date(rec.clockStartTime);
            const key = `${d.getFullYear()}-${d.getMonth()}-${d.getDate()}`;
            const existing = recMap.get(key);
            if (!existing || rec.clockStartTime > existing.clockStartTime) {
                recMap.set(key, rec);
            }
        });

        return MONTHS.map((_, mIdx) => {
            const daysInMonth = new Date(year, mIdx + 1, 0).getDate();
            const days: DayRecord[] = [];

            for (let d = 1; d <= daysInMonth; d++) {
                const date = new Date(year, mIdx, d);
                const dayOfWeek = date.getDay();
                const key = `${year}-${mIdx}-${d}`;
                const rec = recMap.get(key);
                const isOff = offDays.includes(dayOfWeek);
                const isFuture = date > today;
                const isBeforeLive = date < APP_LIVE_DATE;
                const isToday = date.toDateString() === today.toDateString();
                const holidayName = holidays.get(key);
                const isHoliday = !isOff && !!holidayName;

                let punchIn: Date | null = null;
                let punchOut: Date | null = null;
                let totalMinutes = 0;
                let isLate = false;
                let isEarlyIn = false;
                let isEarlyExit = false;
                let isLateExit = false;
                let isOnBreak = false;
                let status: DayRecord['status'] = isOff ? 'offday' : isFuture || isBeforeLive ? 'future' : isHoliday ? 'holiday' : 'absent';
                let leaveName = '';

                // Approved leave (if any) covering this date — used both for the 'leave' status
                // on days without a punch, and to suppress late/early-exit flags on half-day leaves.
                const ds = new Date(year, mIdx, d, 0, 0, 0, 0).getTime();
                const de = new Date(year, mIdx, d, 23, 59, 59, 999).getTime();
                const coveringLeave = validLeaves.find((l) => {
                    if (!l.start_date || !l.end_date) return false;
                    return l.start_date <= de && l.end_date >= ds;
                });
                const morningLeaveCoversDay = !!coveringLeave?.isPartialDay && coveringLeave?.partialDayPeriod === 'Morning';
                const afternoonLeaveCoversDay = !!coveringLeave?.isPartialDay && coveringLeave?.partialDayPeriod === 'Afternoon';

                if (status === 'absent' && coveringLeave) {
                    status = 'leave';
                    leaveName = coveringLeave.leaveType?.name || 'Leave';
                }

                if (rec) {
                    punchIn = rec.clockStartTime ? new Date(rec.clockStartTime) : null;
                    punchOut = rec.clockEndTime ? new Date(rec.clockEndTime) : null;

                    if (punchIn) {
                        if (punchOut) {
                            totalMinutes = Math.round((punchOut.getTime() - punchIn.getTime()) / 60000);
                        } else if (rec.totalClockDuration) {
                            totalMinutes = Math.round(rec.totalClockDuration / 60000);
                        }

                        isOnBreak = !!rec.timeClockEvents?.some((e: any) => e.breakStartTime && !e.breakEndTime);

                        // Off days/holidays have no expected start time, so a punch there is
                        // never "late" — keep the offday/holiday status but still show the punch.
                        if (isOff || isHoliday) {
                            isLate = false;
                        } else {
                            const startMin = punchIn.getHours() * 60 + punchIn.getMinutes();
                            isLate = startMin > allowedMin && !morningLeaveCoversDay;
                            isEarlyIn = startMin < officeStartMin;
                            status = isLate ? 'late' : 'present';
                        }

                        if (!isOff && !isHoliday && punchOut && earlyExitCutoffMin != null && !afternoonLeaveCoversDay) {
                            const endMin = punchOut.getHours() * 60 + punchOut.getMinutes();
                            isEarlyExit = endMin < earlyExitCutoffMin;
                        }

                        // Staying past office end time (+ grace) — the positive counterpart to Early Exit.
                        if (!isOff && !isHoliday && punchOut && lateExitCutoffMin != null) {
                            const endMin = punchOut.getHours() * 60 + punchOut.getMinutes();
                            isLateExit = endMin > lateExitCutoffMin;
                        }
                    }
                }

                days.push({
                    date,
                    dayNum: d,
                    dayOfWeek,
                    isOffDay: isOff,
                    isToday,
                    isFuture,
                    isBeforeLive,
                    isCurrentMonth: true,
                    hasData: !!rec,
                    punchIn,
                    punchOut,
                    totalMinutes,
                    isLate,
                    isEarlyIn,
                    isEarlyExit,
                    isLateExit,
                    timeClockId: rec?.id ?? null,
                    inLat: rec?.clockinLatitude ?? null,
                    inLng: rec?.clockinLongitude ?? null,
                    outLat: rec?.clockoutLatitude ?? null,
                    outLng: rec?.clockoutLongitude ?? null,
                    isEdited: !!rec?.isManuallyEdited,
                    editedBy: rec?.updatedBy ?? null,
                    editedAt: rec?.updatedAt ?? null,
                    isOnBreak,
                    status,
                    leaveName,
                    holidayName
                });
            }

            return days;
        });
    });

    // ── Active month days ─────────────────────────────────────────────────────
    activeDays = computed<DayRecord[]>(() => {
        return this.yearDays()[this.activeMonthIdx()] ?? [];
    });

    // ── Calendar grid (padded to start on correct weekday) ───────────────────
    calendarGrid = computed<(DayRecord | null)[]>(() => {
        const days = this.activeDays();
        if (!days.length) return [];
        const leadingBlanks = days[0].dayOfWeek; // 0=Sun
        const grid: (DayRecord | null)[] = [];
        for (let i = 0; i < leadingBlanks; i++) grid.push(null);
        grid.push(...days);
        // pad tail to fill last row
        while (grid.length % 7 !== 0) grid.push(null);
        return grid;
    });

    // ── Monthly summaries (all 12) ────────────────────────────────────────────
    monthlySummaries = computed<MonthSummary[]>(() => {
        const yearDays = this.yearDays();
        const cfg = this.settings();
        const offDays = cfg?.offDay ?? [];

        return MONTHS.map((name, mIdx) => {
            const days = yearDays[mIdx];
            let present = 0,
                late = 0,
                earlyIn = 0,
                earlyExit = 0,
                lateExit = 0,
                absent = 0,
                offD = 0,
                totalMin = 0,
                leave = 0,
                holiday = 0,
                dayOffWork = 0,
                dayOffMin = 0;
            let punchInSum = 0,
                punchInCount = 0;

            days.forEach((day) => {
                if (day.isFuture || day.isBeforeLive) return;
                if (day.isOffDay) {
                    offD++;
                    if (day.punchIn) {
                        dayOffWork++;
                        dayOffMin += day.totalMinutes;
                    }
                    return;
                }
                switch (day.status) {
                    case 'present':
                        present++;
                        totalMin += day.totalMinutes;
                        break;
                    case 'late':
                        late++;
                        totalMin += day.totalMinutes;
                        break;
                    case 'absent':
                        absent++;
                        break;
                    case 'leave':
                        leave++;
                        break;
                    case 'holiday':
                        holiday++;
                        if (day.punchIn) {
                            dayOffWork++;
                            dayOffMin += day.totalMinutes;
                        }
                        break;
                }
                if (day.isEarlyIn) earlyIn++;
                if (day.isEarlyExit) earlyExit++;
                if (day.isLateExit) lateExit++;

                if (day.punchIn) {
                    punchInSum += day.punchIn.getHours() * 60 + day.punchIn.getMinutes();
                    punchInCount++;
                }
            });

            return {
                monthIndex: mIdx,
                monthName: name,
                present,
                late,
                earlyIn,
                earlyExit,
                lateExit,
                absent,
                leave,
                offDays: offD,
                holiday,
                dayOffWork,
                dayOffMinutes: dayOffMin,
                totalMinutes: totalMin,
                avgPunchInMinutes: punchInCount ? Math.round(punchInSum / punchInCount) : null
            };
        });
    });

    activeMonthSummary = computed<MonthSummary>(() => {
        return this.monthlySummaries()[this.activeMonthIdx()];
    });

    // ── HR edit permission ────────────────────────────────────────────────────
    canEdit = computed<boolean>(() => this.menuStore.hasPermission(this.contentKeyEnum.AttendanceOverview, this.permissionEnum.Write ));

    // ── Helpers ───────────────────────────────────────────────────────────────
    get user(): any | null {
        return this.userRole()?.user ?? null;
    }

    currentStatus = computed<'present' | 'late' | 'absent' | 'on-the-way' | 'leave'>(() => {
        const today = new Date();
        const startOfDay = new Date(today.getFullYear(), today.getMonth(), today.getDate());
        const endOfDay = new Date(today.getFullYear(), today.getMonth(), today.getDate(), 23, 59, 59, 999);
        const settings = this.settings();
        const allowedMinutes = (settings?.officeStartTime ?? 0) + (settings?.lateGraceTime ?? 0);

        const record = this.rawRecords().find((item: any) => {
            if (!item?.clockStartTime || item.userId !== this.userId()) return false;
            const clockTime = new Date(item.clockStartTime);
            return clockTime >= startOfDay && clockTime <= endOfDay;
        });

        if (!record?.clockStartTime) {
            const ds = startOfDay.getTime();
            const de = endOfDay.getTime();
            const validLeaves = this.rawLeaves().filter((l) => l.status === 'Approved' || l.isApproved);
            const leave = validLeaves.find((l) => l.start_date && l.end_date && l.start_date <= de && l.end_date >= ds);
            if (leave) return 'leave' as any; // hack: currentStatus type doesn't officially have 'leave' but we can add it or just return 'leave'
            return 'absent';
        }

        const offDays = settings?.offDay ?? [];
        const isOff = offDays.includes(today.getDay());
        const key = `${today.getFullYear()}-${today.getMonth()}-${today.getDate()}`;
        const isHoliday = !isOff && this.holidayMap().has(key);
        if (isOff || isHoliday) return 'present';

        const punchIn = new Date(record.clockStartTime);
        const startMinutes = punchIn.getHours() * 60 + punchIn.getMinutes();
        return startMinutes > allowedMinutes ? 'late' : 'present';
    });

    get designation(): string {
        return this.userRole()?.roles?.[0]?.role?.name ?? '—';
    }
    get department(): string {
        return this.userRole()?.roles?.[0]?.role?.department?.name ?? '—';
    }
    get branch(): string {
        return this.userRole()?.roles?.[0]?.branch?.name ?? '—';
    }
    get avatar(): string {
        const u = this.user;
        return this.commonSvc.getAvatarUrl(u?.imgUrl, u?.name, {
            size: 128,
            background: '10b981',
            color: 'fff',
            defaultSrc: 'https://ui-avatars.com/api/?name=U&background=10b981&color=fff'
        });
    }

    weekDayLabels = ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'];

    formatHours(minutes: number): string {
        const h = Math.floor(minutes / 60);
        const m = minutes % 60;
        return `${h}h ${m}m`;
    }

    formatMinToTime(min: number | null): string {
        if (min === null) return '—';
        const h = Math.floor(min / 60);
        const m = min % 60;
        const ampm = h >= 12 ? 'PM' : 'AM';
        return `${h % 12 || 12}:${m.toString().padStart(2, '0')} ${ampm}`;
    }

    formatTime(d: Date | null): string {
        if (!d) return '—';
        return d.toLocaleTimeString('en-US', { hour: '2-digit', minute: '2-digit', hour12: true });
    }

    mapsLink(lat: number, lng: number): string {
        return `https://www.google.com/maps?q=${lat},${lng}`;
    }

    getTimeEntries(day: DayRecord): Array<{ label: string; type: 'in' | 'break' | 'out' | 'late' | 'early-in' | 'early-exit' | 'late-exit' | 'worked'; icon: string }> {
        const entries: Array<{ label: string; type: 'in' | 'break' | 'out' | 'late' | 'early-in' | 'early-exit' | 'late-exit' | 'worked'; icon: string }> = [];

        if (day.punchIn) {
            entries.push({ label: `In ${this.formatTime(day.punchIn)}`, type: 'in', icon: 'pi-sign-in' });
        }

        if (day.isOnBreak) {
            entries.push({ label: 'Break', type: 'break', icon: 'pi-pause' });
        }

        if (day.isLate) {
            entries.push({ label: 'Late', type: 'late', icon: 'pi-exclamation-triangle' });
        }

        if (day.isEarlyIn) {
            entries.push({ label: 'Early In', type: 'early-in', icon: 'pi-arrow-down-left' });
        }

        if (day.isEarlyExit) {
            entries.push({ label: 'Early Exit', type: 'early-exit', icon: 'pi-sign-out' });
        }

        if (day.isLateExit) {
            entries.push({ label: 'Late Exit', type: 'late-exit', icon: 'pi-arrow-up-right' });
        }

        if (day.punchOut) {
            entries.push({ label: `Out ${this.formatTime(day.punchOut)}`, type: 'out', icon: 'pi-sign-out' });
        }

        return entries;
    }

    tooltipFor(day: DayRecord): string {
        if (day.isFuture) return 'Future date';
        if (day.isBeforeLive) return 'Not tracked (before go-live)';
        if ((day.isOffDay || day.status === 'holiday') && day.punchIn) return 'Roster duty (day off / holiday) - In: ' + this.formatTime(day.punchIn) + (day.punchOut ? '  Out: ' + this.formatTime(day.punchOut) : '') + (day.totalMinutes ? '  (' + this.formatHours(day.totalMinutes) + ')' : '');
        if (day.isOffDay) return 'Off day';
        if (day.status === 'leave') return 'On Leave: ' + (day.leaveName || 'Leave');
        if (day.status === 'holiday') return 'Holiday: ' + (day.holidayName || 'Holiday');
        if (!day.punchIn) return 'Absent';
        let t = `In: ${this.formatTime(day.punchIn)}`;
        if (day.punchOut) t += `  Out: ${this.formatTime(day.punchOut)}`;
        if (day.totalMinutes) t += `  (${this.formatHours(day.totalMinutes)})`;
        if (day.isLate) t += '  ⚠ Late';
        if (day.isEarlyIn) t += '  ↙ Early In';
        if (day.isEarlyExit) t += '  ↗ Early Exit';
        if (day.isLateExit) t += '  ✓ Late Exit (stayed late)';
        return t;
    }

    /** Punched in on a weekly off day or a holiday. */
    isWorkedOff(day: DayRecord): boolean {
        return !!day.punchIn && !day.isFuture && (day.isOffDay || day.status === 'holiday');
    }

    dayClass(day: DayRecord): string {
        if (day.isFuture) return 'day-future';
        if (day.isBeforeLive) return 'day-future';
        if (this.isWorkedOff(day)) return 'day-worked';
        if (day.isOffDay) return 'day-offday';
        if (day.status === 'leave') return 'day-leave';
        if (day.status === 'holiday') return 'day-holiday';
        if (day.status === 'present') return 'day-present';
        if (day.status === 'late') return 'day-late';
        return 'day-absent';
    }

    constructor() {
        // Re-fetch holidays whenever the selected year changes
        effect(() => {
            const year = this.selectedYear();
            this.tcSvc.getHolidays(year).subscribe({
                next: (res) => this.rawHolidays.set(res?.success ? (res.data ?? []) : []),
                error: () => this.rawHolidays.set([])
            });
        });
    }

    // ── Lifecycle ─────────────────────────────────────────────────────────────
    ngOnInit(): void {
        const routeUserId = Number(this.route.snapshot.paramMap.get('userId'));
        const resolvedUserId = Number.isFinite(routeUserId) && routeUserId > 0 ? routeUserId : this.authService.getCurrentUserId();

        this.userId.set(resolvedUserId);

        if (this.selectedYear() === APP_LIVE_YEAR && this.activeMonthIdx() < APP_LIVE_MONTH_INDEX) {
            this.activeMonthIdx.set(APP_LIVE_MONTH_INDEX);
        }

        this.usersStore.load();

        // Resolve user from store
        const tryResolve = () => {
            const found = this.usersStore.users().find((u) => u.user.id === resolvedUserId);
            if (found) this.userRole.set(found);
        };
        tryResolve();
        setTimeout(tryResolve, 500);

        this.loadData();
    }

    loadData(): void {
        this.isLoading.set(true);
        this.hasError.set(false);

        // Load settings + attendance in parallel
        this.tcSvc.getTimeClockSettings().subscribe({
            next: (res) => {
                if (res?.success) this.settings.set(res.data);
            }
        });

        forkJoin({
            attendance: this.tcSvc.getAttendanceByUser(this.userId()).pipe(catchError(() => of([]))),
            leaves: this.leaveService.getLeaves(this.userId()).pipe(catchError(() => of({ success: false, data: [] })))
        }).subscribe({
            next: (res) => {
                const data = Array.isArray(res.attendance) ? res.attendance : ((res.attendance as any)?.data ?? []);
                this.rawRecords.set(data);
                this.rawLeaves.set(res.leaves?.data ?? []);
                this.isLoading.set(false);
            },
            error: () => {
                // Treat 404 or other errors as simply "no data"
                this.rawRecords.set([]);
                this.rawLeaves.set([]);
                this.isLoading.set(false);
            }
        });
    }

    onYearChange(year: number): void {
        this.selectedYear.set(year);
        // Ensure we don't land on a pre-go-live month if year is the live year
        if (year === APP_LIVE_YEAR && this.activeMonthIdx() < APP_LIVE_MONTH_INDEX) {
            this.activeMonthIdx.set(APP_LIVE_MONTH_INDEX);
        }
    }

    setMonth(idx: number): void {
        this.activeMonthIdx.set(idx);
    }

    goBack(): void {
        this.router.navigate(['/']);
    }

    trackByDay(_: number, d: DayRecord | null) {
        return d ? d.date.getTime() : Math.random();
    }

    // ── HR attendance edit dialog ────────────────────────────────────────────
    editDialogVisible = signal(false);
    editingDay = signal<DayRecord | null>(null);
    editClockIn = signal<Date | null>(null);
    editClockOut = signal<Date | null>(null);
    editReason = signal<string>('');
    isSavingEdit = signal(false);

    /** Weekly off days and holidays can be edited only when HR turned on "Allow editing on off days and holidays" in Time Clock Settings. */
    canEditDay(day: DayRecord): boolean {
        if (!this.canEdit() || day.isFuture || day.isBeforeLive || day.status === 'leave') return false;
        const offOrHoliday = day.isOffDay || day.status === 'holiday';
        return !offOrHoliday || !!this.settings()?.allowEditOffDayAttendance;
    }

    /** The day being edited is a weekly off day or a holiday (the dialog says what that means for Roster leave). */
    editingOffDay(): boolean {
        const d = this.editingDay();
        return !!d && (d.isOffDay || d.status === 'holiday');
    }

    openEditDialog(day: DayRecord): void {
        this.editingDay.set(day);
        this.editClockIn.set(day.punchIn);
        this.editClockOut.set(day.punchOut);
        this.editReason.set('');
        this.editDialogVisible.set(true);
    }

    private combineDayAndTime(day: DayRecord, time: Date | null): number | null {
        if (!time) return null;
        return new Date(day.date.getFullYear(), day.date.getMonth(), day.date.getDate(), time.getHours(), time.getMinutes(), 0, 0).getTime();
    }

    saveEdit(): void {
        const day = this.editingDay();
        if (!day) return;

        const clockStart = this.combineDayAndTime(day, this.editClockIn());
        const clockEnd = this.combineDayAndTime(day, this.editClockOut());

        if (clockStart && clockEnd && clockEnd < clockStart) {
            this.messageService.add({ severity: 'warn', summary: 'Invalid times', detail: 'Punch-out cannot be before punch-in.' });
            return;
        }

        if (!this.editReason().trim()) {
            this.messageService.add({ severity: 'warn', summary: 'Reason required', detail: 'Please enter a reason for this correction.' });
            return;
        }

        this.isSavingEdit.set(true);
        this.tcSvc
            .editAttendance(this.userId(), day.date.getTime(), {
                clock_start_time: clockStart,
                clock_end_time: clockEnd,
                day_start: new Date(day.date.getFullYear(), day.date.getMonth(), day.date.getDate()).getTime(),
                day_end: new Date(day.date.getFullYear(), day.date.getMonth(), day.date.getDate() + 1).getTime(),
                reason: this.editReason() || null
            })
            .subscribe({
                next: (res) => {
                    this.isSavingEdit.set(false);
                    if (res?.success) {
                        this.messageService.add({ severity: 'success', summary: 'Attendance updated' });
                        this.editDialogVisible.set(false);
                        this.loadData();
                    } else {
                        this.messageService.add({ severity: 'error', summary: 'Update failed', detail: res?.message ?? '' });
                    }
                },
                error: (err) => {
                    this.isSavingEdit.set(false);
                    this.messageService.add({ severity: 'error', summary: 'Update failed', detail: err?.error?.message ?? 'Please try again.' });
                }
            });
    }

    // ── Edit history dialog ──────────────────────────────────────────────────
    historyDialogVisible = signal(false);
    editHistory = signal<any[]>([]);
    isLoadingHistory = signal(false);

    viewHistory(day: DayRecord): void {
        if (!day.timeClockId) return;
        this.historyDialogVisible.set(true);
        this.isLoadingHistory.set(true);
        this.tcSvc.getAttendanceEditHistory(day.timeClockId).subscribe({
            next: (res) => {
                this.editHistory.set(res?.success ? (res.data ?? []) : []);
                this.isLoadingHistory.set(false);
            },
            error: () => {
                this.editHistory.set([]);
                this.isLoadingHistory.set(false);
            }
        });
    }
}
