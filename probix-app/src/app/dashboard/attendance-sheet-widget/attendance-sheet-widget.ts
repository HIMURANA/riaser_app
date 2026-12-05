import { Component, computed, inject, OnDestroy, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { InputTextModule } from 'primeng/inputtext';
import { TagModule } from 'primeng/tag';
import { AvatarModule } from 'primeng/avatar';
import { TooltipModule } from 'primeng/tooltip';
import { SkeletonModule } from 'primeng/skeleton';
import { ButtonModule } from 'primeng/button';
import { Subscription } from 'rxjs';
import { SignalRService } from '@/shared/services/signalr.service';
import { TimeClockService } from '@/time-clock/time-clock.service';
import { CommonService } from '@/shared/services/common.service';
import { LeaveService } from '@/leave/services/leave.service';
import { LeaveRecord } from '@/leave/models/leave.model';
import { forkJoin, of } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { EManualPunchRequestType, HolidayResponse } from '@/time-clock/models/time-clock.model';
import { MessageService } from 'primeng/api';
import { UsersStore } from '@/store/user/users.store';
import { UserRoles } from '@/auth/auth.model';
import { environment } from '@/environments/environment';
import { ToastModule } from 'primeng/toast';
import { WhatsAppSettingsDialogComponent } from './whatsapp-settings-dialog.component';
import { AttendanceReportService, WhatsAppReportConfig } from './attendance-report.service';

export interface AttendanceRow {
    userId: number;
    name: string;
    employeeId: string | null;
    imgUrl: string | null;
    designation: string;
    department: string;
    branch: string;
    punchInTime: Date | null;
    punchOutTime: Date | null;
    isLate: boolean;
    isOnBreak: boolean;
    status: 'present' | 'late' | 'absent' | 'on-the-way' | 'leave' | 'off';
    leaveName?: string;
    holidayName?: string;
    pendingRequestId?: number;
    pendingRequestType?: number;
    pendingRequestTime?: number;
    inLat?: number | null;
    inLng?: number | null;
    outLat?: number | null;
    outLng?: number | null;
    pendingRequestLat?: number | null;
    pendingRequestLng?: number | null;
    pendingRequestNote?: string | null;
    breakStartTime?: Date | null;
    breakEndTime?: Date | null;
    allBreaks?: { start: Date; end: Date | null }[];
}

@Component({
    selector: 'app-attendance-sheet-widget',
    standalone: true,
    imports: [CommonModule, FormsModule, InputTextModule, TagModule, AvatarModule, TooltipModule, SkeletonModule, ButtonModule, ToastModule, WhatsAppSettingsDialogComponent],
    templateUrl: './attendance-sheet-widget.html',
    styleUrl: './attendance-sheet-widget.scss',
    providers: [MessageService]
})
export class AttendanceSheetWidget implements OnInit, OnDestroy {
    private signalRService = inject(SignalRService);
    private timeClockService = inject(TimeClockService);
    private commonService = inject(CommonService);
    private usersStore = inject(UsersStore);
    private router = inject(Router);
    private messageService = inject(MessageService);
    private reportService = inject(AttendanceReportService);
    private leaveService = inject(LeaveService);

    private sub = new Subscription();

    rawAttendance = signal<any[]>([]);
    rawLeaves = signal<LeaveRecord[]>([]);
    rawPendingRequests = signal<any[]>([]);
    rawHolidays = signal<HolidayResponse[]>([]);
    officeStartMinutes = signal<number>(0);
    lateGraceMinutes = signal<number>(0);
    offDays = signal<number[]>([]);
    isLoading = signal<boolean>(true);

    showSettingsVal = false;
    isSendingReport = signal(false);
    reportConfig = signal<WhatsAppReportConfig>({
        companyName: 'ProBix HR',
        reportEnabled: true,
        reportTimeHour: 10
    });

    searchQuery = signal<string>('');
    statusFilter = signal<'all' | 'present' | 'late' | 'absent' | 'on-the-way' | 'break' | 'pending' | 'leave'>('all');

    // Today's holiday, if any (widget only ever shows "today")
    // h.date is Unix ms for UTC midnight of the calendar day, so read it back via UTC getters
    todayHoliday = computed<HolidayResponse | undefined>(() => {
        const today = new Date();
        return this.rawHolidays().find((h) => {
            const d = new Date(h.date);
            return d.getUTCFullYear() === today.getFullYear() && d.getUTCMonth() === today.getMonth() && d.getUTCDate() === today.getDate();
        });
    });

    // Build a rich attendance row for each non-super user
    allRows = computed<AttendanceRow[]>(() => {
        const attendance = this.rawAttendance();
        const users = this.usersStore.users();
        const offStart = this.officeStartMinutes();
        const grace = this.lateGraceMinutes();
        const offs = this.offDays();
        const holiday = this.todayHoliday();

        // Only active, non-super admins
        const nonSuperUsers = users.filter((u) => !u.user?.isSuper && u.user?.isActive !== false);

        // Filter leaves for today
        const today = new Date();
        today.setHours(0, 0, 0, 0);
        const todayStart = today.getTime();
        const todayEnd = todayStart + 86400000 - 1;
        const validLeaves = this.rawLeaves().filter((l) => l.status === 'Approved' || l.isApproved);

        // Latest clock record per userId from SignalR stream
        const latestPerUser = new Map<number, any>();
        attendance.forEach((rec) => {
            const existing = latestPerUser.get(rec.userId);
            if (!existing || rec.clockStartTime > existing.clockStartTime) {
                latestPerUser.set(rec.userId, rec);
            }
        });

        const isOffDay = this.commonService.isOffDay(offs);
        const isHoliday = !!holiday;
        const allowedMinutes = offStart + grace;

        return nonSuperUsers.map((userRole) => {
            const user = userRole.user;
            const rec = latestPerUser.get(user.id);

            const role = userRole.roles?.[0];
            const designation = role?.role?.name ?? '—';
            const department = role?.role?.department?.name ?? '—';
            const branch = role?.branch?.name ?? '—';

            const pendingRequest = this.rawPendingRequests().find((r) => r.userId === user.id);

            const punchIn = rec?.clockStartTime ? new Date(rec.clockStartTime) : null;
            const punchOut = rec?.clockEndTime ? new Date(rec.clockEndTime) : null;
            const hasPreClock = rec?.preClockTime != null && rec?.preClockTime > 0;

            let isLate = false;
            if (punchIn && !isOffDay && !isHoliday) {
                const startMinutes = punchIn.getHours() * 60 + punchIn.getMinutes();
                isLate = startMinutes > allowedMinutes;
            }

            let allBreaks: { start: Date; end: Date | null }[] = [];
            let breakStart: Date | null = null;
            let breakEnd: Date | null = null;
            if (rec?.timeClockEvents && rec.timeClockEvents.length > 0) {
                // Sort chronologically (oldest first)
                const sortedEvents = [...rec.timeClockEvents].sort((a: any, b: any) => (a.breakStartTime || 0) - (b.breakStartTime || 0));
                allBreaks = sortedEvents.map((e: any) => ({
                    start: new Date(e.breakStartTime),
                    end: e.breakEndTime ? new Date(e.breakEndTime) : null
                }));

                // Keep the last break variables for fallback compatibility if needed
                const lastBreak = sortedEvents[sortedEvents.length - 1];
                if (lastBreak?.breakStartTime) breakStart = new Date(lastBreak.breakStartTime);
                if (lastBreak?.breakEndTime) breakEnd = new Date(lastBreak.breakEndTime);
            }

            // On break: has break events where breakStartTime exists but breakEndTime is null/0
            const isOnBreak = !!rec?.timeClockEvents?.some((e: any) => e.breakStartTime && !e.breakEndTime);

            let status: AttendanceRow['status'] = 'absent';
            let leaveName = '';
            let holidayName = '';
            if (punchIn) {
                status = isLate ? 'late' : 'present';
            } else if (isOffDay || isHoliday) {
                status = 'off';
                if (isHoliday) holidayName = holiday!.name;
            } else if (hasPreClock) {
                status = 'on-the-way';
            } else {
                const leave = validLeaves.find((l) => (l.user_id === user.id || l.userId === user.id) && l.start_date && l.end_date && l.start_date <= todayEnd && l.end_date >= todayStart);
                if (leave) {
                    status = 'leave';
                    leaveName = leave.leaveType?.name ?? 'Leave';
                }
            }

            const avatarSrc = this.commonService.getAvatarUrl(user.imgUrl, user.name, {
                size: 64,
                background: '10b981',
                color: 'fff'
            });

            return {
                userId: user.id,
                name: user.name ?? 'Unknown',
                employeeId: user.employeeId,
                imgUrl: avatarSrc,
                designation,
                department,
                branch,
                punchInTime: punchIn,
                punchOutTime: punchOut,
                isLate,
                isOnBreak,
                status,
                leaveName,
                holidayName,
                inLat: rec?.clockinLatitude ?? null,
                inLng: rec?.clockinLongitude ?? null,
                outLat: rec?.clockoutLatitude ?? null,
                outLng: rec?.clockoutLongitude ?? null,
                pendingRequestId: pendingRequest?.id,
                pendingRequestType: pendingRequest?.requestType,
                pendingRequestTime: pendingRequest?.requestTime,
                pendingRequestLat: pendingRequest?.latitude,
                pendingRequestLng: pendingRequest?.longitude,
                pendingRequestNote: pendingRequest?.note,
                breakStartTime: breakStart,
                breakEndTime: breakEnd,
                allBreaks
            };
        });
    });

    filteredRows = computed<AttendanceRow[]>(() => {
        const q = this.searchQuery().toLowerCase().trim();
        const f = this.statusFilter();
        return this.allRows().filter((row) => {
            const matchesSearch =
                !q || row.name.toLowerCase().includes(q) || (row.employeeId ?? '').toLowerCase().includes(q) || row.designation.toLowerCase().includes(q) || row.department.toLowerCase().includes(q) || row.branch.toLowerCase().includes(q);

            const matchesStatus = f === 'all' ? true : f === 'pending' ? !!row.pendingRequestId : f === 'break' ? row.isOnBreak : row.status === f;
            return matchesSearch && matchesStatus;
        });
    });

    stats = computed(() => {
        const rows = this.allRows();
        return {
            total: rows.length,
            present: rows.filter((r) => r.status === 'present').length,
            late: rows.filter((r) => r.status === 'late').length,
            absent: rows.filter((r) => r.status === 'absent').length,
            leave: rows.filter((r) => r.status === 'leave').length,
            onWay: rows.filter((r) => r.status === 'on-the-way').length,
            onBreak: rows.filter((r) => r.isOnBreak).length,
            pending: rows.filter((r) => !!r.pendingRequestId).length
        };
    });

    ngOnInit(): void {
        this.usersStore.load();
        this.signalRService.startConnection();

        // ── Phase 1: Load initial data via HTTP so the UI is never blank on load/refresh ──
        const today = new Date();
        today.setHours(0, 0, 0, 0);
        const todayStart = today.getTime();
        const todayEnd = today.getTime() + 86400000 - 1;

        this.timeClockService.getTimeClockSettings().subscribe({
            next: (settings) => {
                if (settings?.success && settings?.data) {
                    this.officeStartMinutes.set(settings.data.officeStartTime ?? 0);
                    this.lateGraceMinutes.set(settings.data.lateGraceTime ?? 0);
                    this.offDays.set(settings.data.offDay ?? []);
                }
            }
        });

        this.timeClockService.getHolidays(today.getFullYear()).subscribe({
            next: (res) => this.rawHolidays.set(res?.success ? (res.data ?? []) : []),
            error: () => this.rawHolidays.set([])
        });

        this.timeClockService.getWhatsAppReportSettings().subscribe({
            next: (res) => {
                if (res?.success && res?.data) {
                    const d = res.data;
                    this.reportConfig.set({
                        companyName: d.companyName ?? 'ProBix HR',
                        companyLogoUrl: d.companyLogoUrl ?? '',
                        mdWhatsAppNumber: d.mdWhatsAppNumber ?? '',
                        chairmanWhatsAppNumber: d.chairmanWhatsAppNumber ?? '',
                        additionalNumbers: d.additionalNumbers ?? '',
                        reportEnabled: d.reportEnabled ?? true,
                        reportTimeHour: d.reportTimeHour ?? 10
                    });
                }
            }
        });

        forkJoin({
            attendance: this.timeClockService.getHrOverview(todayStart, todayEnd).pipe(catchError(() => of([]))),
            leaves: this.leaveService.getAllLeaves().pipe(catchError(() => of({ success: false, data: [] })))
        }).subscribe({
            next: (res) => {
                const records = Array.isArray(res.attendance) ? res.attendance : ((res.attendance as any)?.data ?? []);
                this.rawAttendance.set(records);
                this.rawLeaves.set((res.leaves as any)?.data ?? []);
                this.isLoading.set(false);
            },
            error: () => this.isLoading.set(false)
        });

        this.timeClockService.getAllPunchRequests().subscribe({
            next: (res: any) => {
                const requests = Array.isArray(res) ? res : (res?.data ?? []);
                this.rawPendingRequests.set(requests);
            },
            error: () => {}
        });

        // ── Phase 2: Live updates via SignalR (null seed filtered out) ──
        this.sub.add(
            this.signalRService.attendance$.subscribe((employees) => {
                if (employees !== null) {
                    this.rawAttendance.set(employees ?? []);
                    this.isLoading.set(false);
                }
            })
        );

        this.sub.add(
            this.signalRService.pendingRequests$.subscribe((requests) => {
                if (requests !== null) {
                    this.rawPendingRequests.set(requests ?? []);
                }
            })
        );
    }

    onSearch(value: string) {
        this.searchQuery.set(value);
    }

    setFilter(f: 'all' | 'present' | 'late' | 'absent' | 'on-the-way' | 'break' | 'pending' | 'leave') {
        this.statusFilter.set(f);
    }

    navigateToDetail(userId: number): void {
        this.router.navigate(['/attendance', userId]);
    }

    formatTime(time: Date | null | undefined): string {
        if (!time) return '—';
        return time.toLocaleTimeString('en-US', {
            hour: '2-digit',
            minute: '2-digit',
            hour12: true
        });
    }

    trackByUserId(_: number, row: AttendanceRow) {
        return row.userId;
    }

    approveRequest(id: number) {
        this.timeClockService.approveRequest(id).subscribe({
            next: (res) => {
                if (res.success) {
                    this.messageService.add({ severity: 'success', summary: 'Approved', detail: 'Request approved' });
                } else {
                    this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Approval failed' });
                }
            },
            error: () => this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Approval failed' })
        });
    }

    rejectRequest(id: number) {
        this.timeClockService.rejectRequest(id).subscribe({
            next: (res) => {
                if (res.success) {
                    this.messageService.add({ severity: 'info', summary: 'Rejected', detail: 'Request rejected' });
                } else {
                    this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Rejection failed' });
                }
            },
            error: () => this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Rejection failed' })
        });
    }

    mapsLink(lat: number, lng: number): string {
        return `https://www.google.com/maps?q=${lat},${lng}`;
    }

    getPendingRequestName(type: EManualPunchRequestType): string {
        switch (type) {
            case EManualPunchRequestType.PreClockIn:
                return 'On the way';
            case EManualPunchRequestType.ClockIn:
                return 'Punch In';
            case EManualPunchRequestType.ClockOut:
                return 'Punch Out';
            case EManualPunchRequestType.BreakIn:
                return 'Break Start';
            case EManualPunchRequestType.BreakOut:
                return 'Break End';
            default:
                return 'Unknown';
        }
    }

    openSettings() {
        this.showSettingsVal = true;
    }

    onSettingsSaved(config: WhatsAppReportConfig) {
        this.reportConfig.set(config);
    }

    downloadPdf() {
        this.reportService.downloadPdf(this.allRows(), this.stats(), this.reportConfig());
    }

    sendReport() {
        this.isSendingReport.set(true);
        this.timeClockService.triggerWhatsAppReport().subscribe({
            next: (res) => {
                this.isSendingReport.set(false);
                if (res?.success) {
                    this.messageService.add({ severity: 'success', summary: 'Sent! 📤', detail: 'WhatsApp attendance summary sent successfully' });
                } else {
                    this.messageService.add({ severity: 'warn', summary: 'Send Failed', detail: res?.message || 'WhatsApp send failed — check UltraMsg config' });
                }
            },
            error: () => {
                this.isSendingReport.set(false);
                this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to send WhatsApp report. Check server logs.' });
            }
        });
    }

    ngOnDestroy(): void {
        this.sub.unsubscribe();
    }
}
