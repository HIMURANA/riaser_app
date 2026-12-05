import { Component, computed, inject, OnDestroy, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ChartModule } from 'primeng/chart';
import { CardModule } from 'primeng/card';
import { TagModule } from 'primeng/tag';
import { combineLatest, Subscription } from 'rxjs';

import { SignalRService } from '@/shared/services/signalr.service';
import { TimeClockService } from '@/time-clock/time-clock.service';
import { CommonService } from '@/shared/services/common.service';
import { UsersStore } from '@/store/user/users.store';
import { LeaveService } from '@/leave/services/leave.service';
import { LeaveRecord } from '@/leave/models/leave.model';
import { catchError, of, startWith, switchMap } from 'rxjs';

interface AttendanceBreakdown {
    present: number;
    late: number;
    onLeave: number;
    total: number;
}

@Component({
    selector: 'app-attendance-breakdown-widget',
    standalone: true,
    imports: [CommonModule, ChartModule, CardModule, TagModule],
    template: `
        <div class="attendance-breakdown-card">
            <!-- Header -->
            <div class="breakdown-header">
                <div class="header-left">
                    <div class="header-icon">
                        <i class="pi pi-chart-pie"></i>
                    </div>
                    <div>
                        <h3 class="card-title">Daily Breakdown</h3>
                        <span class="card-subtitle">Attendance Overview</span>
                    </div>
                </div>
                <div class="live-badge">
                    <span class="live-dot"></span>
                    Live
                </div>
            </div>

            <!-- Chart + Legend Row -->
            <div class="chart-legend-row">
                <!-- Donut Chart -->
                <div class="chart-container">
                    @if (hasData()) {
                        <p-chart type="doughnut" [data]="chartData()" [options]="chartOptions" width="160px" height="160px" />
                        <div class="chart-center-label">
                            <span class="center-number">{{ breakdown().total }}</span>
                            <span class="center-text">Total</span>
                        </div>
                    } @else {
                        <div class="no-data-circle">
                            <i class="pi pi-users"></i>
                            <span>No Data</span>
                        </div>
                    }
                </div>

                <!-- Legend -->
                <div class="legend-list">
                    <div class="legend-item present">
                        <div class="legend-left">
                            <span class="legend-dot present-dot"></span>
                            <span class="legend-label">On Time</span>
                        </div>
                        <div class="legend-right">
                            <span class="legend-count">{{ breakdown().present }}</span>
                            <span class="legend-percent">({{ getPercent(breakdown().present) }}%)</span>
                        </div>
                    </div>

                    <div class="legend-item late">
                        <div class="legend-left">
                            <span class="legend-dot late-dot"></span>
                            <span class="legend-label">Late</span>
                        </div>
                        <div class="legend-right">
                            <span class="legend-count">{{ breakdown().late }}</span>
                            <span class="legend-percent">({{ getPercent(breakdown().late) }}%)</span>
                        </div>
                    </div>

                    <div class="legend-item on-leave">
                        <div class="legend-left">
                            <span class="legend-dot leave-dot"></span>
                            <span class="legend-label">On Leave</span>
                        </div>
                        <div class="legend-right">
                            <span class="legend-count">{{ breakdown().onLeave }}</span>
                            <span class="legend-percent">({{ getPercent(breakdown().onLeave) }}%)</span>
                        </div>
                    </div>

                    <div class="legend-divider"></div>

                    <div class="legend-item absent">
                        <div class="legend-left">
                            <span class="legend-dot absent-dot"></span>
                            <span class="legend-label">Absent</span>
                        </div>
                        <div class="legend-right">
                            <span class="legend-count">{{ getAbsent() }}</span>
                            <span class="legend-percent">({{ getPercent(getAbsent()) }}%)</span>
                        </div>
                    </div>
                </div>
            </div>

            <!-- Stats Bar -->
            <div class="stats-bar">
                <div class="stats-segment present-seg" [style.width.%]="getPercent(breakdown().present)" title="On Time: {{ breakdown().present }}"></div>
                <div class="stats-segment late-seg" [style.width.%]="getPercent(breakdown().late)" title="Late: {{ breakdown().late }}"></div>
                <div class="stats-segment leave-seg" [style.width.%]="getPercent(breakdown().onLeave)" title="On Leave: {{ breakdown().onLeave }}"></div>
                <div class="stats-segment absent-seg" [style.width.%]="getPercent(getAbsent())" title="Absent: {{ getAbsent() }}"></div>
            </div>
        </div>
    `,
    styles: [
        `
            .attendance-breakdown-card {
                background: white;
                border-radius: 16px;
                box-shadow:
                    0 4px 6px -1px rgb(0 0 0 / 0.1),
                    0 2px 4px -2px rgb(0 0 0 / 0.1);
                padding: 1.5rem;
                height: 100%;
                font-family:
                    'Inter',
                    -apple-system,
                    BlinkMacSystemFont,
                    'Segoe UI',
                    Roboto,
                    Helvetica,
                    Arial,
                    sans-serif;
            }

            .attendance-breakdown-card:hover {
                box-shadow: 0 6px 24px rgba(0, 0, 0, 0.13);
            }

            /* ---- Header ---- */
            .breakdown-header {
                display: flex;
                align-items: center;
                justify-content: space-between;
                margin-bottom: 18px;
            }

            .header-left {
                display: flex;
                align-items: center;
                gap: 12px;
            }

            .header-icon {
                width: 40px;
                height: 40px;
                border-radius: 10px;
                background: linear-gradient(135deg, #6366f1 0%, #8b5cf6 100%);
                display: flex;
                align-items: center;
                justify-content: center;
                color: white;
                font-size: 18px;
                flex-shrink: 0;
            }

            .card-title {
                margin: 0;
                font-size: 15px;
                font-weight: 700;
                color: var(--text-color, #1e293b);
                line-height: 1.2;
            }

            .card-subtitle {
                font-size: 12px;
                color: var(--text-color-secondary, #64748b);
                font-weight: 500;
            }

            .live-badge {
                display: flex;
                align-items: center;
                gap: 5px;
                background: rgba(34, 197, 94, 0.12);
                color: #16a34a;
                border-radius: 20px;
                padding: 4px 10px;
                font-size: 11px;
                font-weight: 700;
                letter-spacing: 0.04em;
            }

            .live-dot {
                width: 7px;
                height: 7px;
                border-radius: 50%;
                background: #22c55e;
                animation: livePulse 1.5s infinite;
                display: inline-block;
            }

            @keyframes livePulse {
                0%,
                100% {
                    opacity: 1;
                    transform: scale(1);
                }
                50% {
                    opacity: 0.5;
                    transform: scale(0.7);
                }
            }

            /* ---- Chart + Legend Row ---- */
            .chart-legend-row {
                display: flex;
                align-items: center;
                gap: 20px;
                margin-bottom: 16px;
            }

            /* ---- Chart ---- */
            .chart-container {
                position: relative;
                flex-shrink: 0;
                width: 160px;
                height: 160px;
                display: flex;
                align-items: center;
                justify-content: center;
            }

            .chart-center-label {
                position: absolute;
                top: 50%;
                left: 50%;
                transform: translate(-50%, -50%);
                text-align: center;
                pointer-events: none;
            }

            .center-number {
                display: block;
                font-size: 22px;
                font-weight: 800;
                color: var(--text-color, #1e293b);
                line-height: 1.1;
            }

            .center-text {
                display: block;
                font-size: 11px;
                color: var(--text-color-secondary, #64748b);
                font-weight: 500;
            }

            .no-data-circle {
                width: 130px;
                height: 130px;
                border-radius: 50%;
                border: 3px dashed var(--surface-border, #e5e7eb);
                display: flex;
                flex-direction: column;
                align-items: center;
                justify-content: center;
                gap: 6px;
                color: var(--text-color-secondary, #94a3b8);
            }

            .no-data-circle i {
                font-size: 28px;
            }

            .no-data-circle span {
                font-size: 12px;
                font-weight: 600;
            }

            /* ---- Legend ---- */
            .legend-list {
                flex: 1;
                display: flex;
                flex-direction: column;
                gap: 8px;
            }

            .legend-item {
                display: flex;
                align-items: center;
                justify-content: space-between;
                padding: 6px 10px;
                border-radius: 8px;
                transition: background 0.15s;
            }

            .legend-item:hover {
                background: var(--surface-hover, #f8fafc);
            }

            .legend-left {
                display: flex;
                align-items: center;
                gap: 8px;
            }

            .legend-right {
                display: flex;
                align-items: center;
                gap: 4px;
            }

            .legend-dot {
                width: 10px;
                height: 10px;
                border-radius: 50%;
                flex-shrink: 0;
            }

            .present-dot {
                background: #22c55e;
            }
            .late-dot {
                background: #f59e0b;
            }
            .leave-dot {
                background: #3b82f6;
            }
            .absent-dot {
                background: #ef4444;
            }

            .legend-label {
                font-size: 13px;
                font-weight: 500;
                color: var(--text-color, #1e293b);
            }

            .legend-count {
                font-size: 13px;
                font-weight: 700;
                color: var(--text-color, #1e293b);
            }

            .legend-percent {
                font-size: 11px;
                color: var(--text-color-secondary, #64748b);
            }

            .legend-divider {
                height: 1px;
                background: var(--surface-border, #e5e7eb);
                margin: 2px 0;
            }

            /* ---- Stats Bar ---- */
            .stats-bar {
                display: flex;
                height: 6px;
                border-radius: 99px;
                overflow: hidden;
                gap: 2px;
            }

            .stats-segment {
                border-radius: 99px;
                transition: width 0.5s ease;
                min-width: 0;
            }

            .present-seg {
                background: #22c55e;
            }
            .late-seg {
                background: #f59e0b;
            }
            .leave-seg {
                background: #3b82f6;
            }
            .absent-seg {
                background: #ef4444;
            }

            /* ---- Mobile ---- */
            @media (max-width: 640px) {
                .attendance-breakdown-card { padding: 1rem; }
                .chart-legend-row { flex-direction: column; align-items: stretch; gap: 14px; }
                .chart-container { align-self: center; }
                /* 2x2 tiles so label + count + percent never collide */
                .legend-list { display: grid; grid-template-columns: 1fr 1fr; gap: 8px; }
                .legend-divider { display: none; }
                .legend-item {
                    flex-direction: column;
                    align-items: flex-start;
                    gap: 4px;
                    padding: 10px 12px;
                    border: 1px solid var(--surface-border, #e5e7eb);
                    border-radius: 12px;
                }
                .legend-right { padding-left: 18px; align-items: baseline; }
                .legend-count { font-size: 18px; line-height: 1; }
            }
        `
    ]
})
export class AttendanceBreakdownWidget implements OnInit, OnDestroy {
    private signalRService = inject(SignalRService);
    private timeClockService = inject(TimeClockService);
    private commonService = inject(CommonService);
    private usersStore = inject(UsersStore);
    private leaveService = inject(LeaveService);

    private subscription = new Subscription();

    // Raw attendance data from SignalR
    private attendanceData = signal<any[]>([]);
    private officeStartMinutes = signal<number>(0);
    private lateGraceMinutes = signal<number>(0);
    private offDays = signal<number[]>([]);

    // userIds with an Approved leave covering today, refreshed on leave:refresh same as the On Leave widget
    private onLeaveUserIds = signal<Set<number>>(new Set());

    // Computed breakdown (excludes super admins)
    breakdown = computed<AttendanceBreakdown>(() => {
        const attendance = this.attendanceData();
        const offStart = this.officeStartMinutes();
        const grace = this.lateGraceMinutes();
        const offs = this.offDays();
        const allUsers = this.usersStore.users();

        // Filter out super admins and inactive users
        const nonSuperUserIds = new Set(allUsers.filter((u) => !u.user?.isSuper && u.user?.isActive !== false).map((u) => u.user?.id));

        const totalNonSuper = nonSuperUserIds.size;

        if (this.commonService.isOffDay(offs)) {
            return { present: 0, late: 0, onLeave: 0, total: totalNonSuper };
        }

        const allowedMinutes = offStart + grace;

        // Get latest clock record per user (only non-super)
        const grouped = new Map<number, any>();
        attendance.forEach((record) => {
            if (!nonSuperUserIds.has(record.userId)) return;
            const existing = grouped.get(record.userId);
            if (!existing || record.clockStartTime > existing.clockStartTime) {
                grouped.set(record.userId, record);
            }
        });

        let present = 0;
        let late = 0;

        grouped.forEach((record) => {
            if (!record.clockStartTime) return;
            const start = new Date(record.clockStartTime);
            // Use local time since officeStartTime is also stored in local time (minutes from midnight)
            const startMinutes = start.getHours() * 60 + start.getMinutes();
            // Only mark as late if allowedMinutes is configured (> 0) and user clocked in after the grace window
            if (allowedMinutes > 0 && startMinutes > allowedMinutes) {
                late++;
            } else {
                present++;
            }
        });

        // On-leave employees who still punched in today count as present/late above (they
        // physically attended), not as "on leave" — only count someone as on leave if they
        // have no punch record for today at all.
        let onLeave = 0;
        this.onLeaveUserIds().forEach((userId) => {
            if (nonSuperUserIds.has(userId) && !grouped.has(userId)) onLeave++;
        });

        return {
            present,
            late,
            onLeave,
            total: totalNonSuper
        };
    });

    hasData = computed(() => {
        const b = this.breakdown();
        return b.present > 0 || b.late > 0 || b.onLeave > 0;
    });

    chartData = computed(() => {
        const b = this.breakdown();
        const absent = this.getAbsent();
        return {
            labels: ['On Time', 'Late', 'On Leave', 'Absent'],
            datasets: [
                {
                    data: [b.present, b.late, b.onLeave, absent],
                    backgroundColor: ['#22c55e', '#f59e0b', '#3b82f6', '#ef4444'],
                    hoverBackgroundColor: ['#16a34a', '#d97706', '#2563eb', '#dc2626'],
                    borderWidth: 3,
                    borderColor: 'transparent',
                    hoverOffset: 6
                }
            ]
        };
    });

    chartOptions: any = {
        cutout: '72%',
        responsive: true,
        maintainAspectRatio: false,
        animation: { duration: 600, easing: 'easeInOutQuart' },
        plugins: {
            legend: { display: false },
            tooltip: {
                callbacks: {
                    label: (ctx: any) => ` ${ctx.label}: ${ctx.parsed}`
                },
                backgroundColor: 'rgba(15,23,42,0.92)',
                titleColor: '#f1f5f9',
                bodyColor: '#cbd5e1',
                padding: 10,
                cornerRadius: 8
            }
        }
    };

    ngOnInit(): void {
        this.usersStore.load();
        this.signalRService.startConnection();

        const sub = combineLatest([this.signalRService.attendance$, this.timeClockService.getTimeClockSettings()]).subscribe({
            next: ([employees, settings]) => {
                this.attendanceData.set(employees ?? []);
                if (settings?.success && settings?.data) {
                    this.officeStartMinutes.set(settings.data.officeStartTime ?? 0);
                    this.lateGraceMinutes.set(settings.data.lateGraceTime ?? 0);
                    this.offDays.set(settings.data.offDay ?? []);
                }
            }
        });

        this.subscription.add(sub);

        const leaveSub = this.signalRService.onLeaveRefresh$
            .pipe(
                startWith(true),
                switchMap(() =>
                    this.leaveService.getAllLeaves().pipe(
                        catchError(() => of({ success: false, data: [] as LeaveRecord[] }))
                    )
                )
            )
            .subscribe((res) => {
                this.onLeaveUserIds.set(res?.success && res.data ? this.computeOnLeaveUserIds(res.data) : new Set());
            });

        this.subscription.add(leaveSub);
    }

    /** Approved leaves whose date range covers today — same "on leave today" rule as the On Leave widget. */
    private computeOnLeaveUserIds(leaves: LeaveRecord[]): Set<number> {
        const todayStart = new Date();
        todayStart.setHours(0, 0, 0, 0);
        const todayEnd = new Date(todayStart);
        todayEnd.setHours(23, 59, 59, 999);
        const todayStartMs = todayStart.getTime();
        const todayEndMs = todayEnd.getTime();

        const ids = new Set<number>();
        leaves.forEach((leave) => {
            if (!leave || (leave.status !== 'Approved' && !leave.isApproved)) return;
            if (!leave.start_date || !leave.end_date) return;
            if (leave.start_date <= todayEndMs && leave.end_date >= todayStartMs) {
                const userId = leave.userId ?? leave.user_id;
                if (userId !== undefined) ids.add(userId);
            }
        });
        return ids;
    }

    getPercent(count: number): number {
        const total = this.breakdown().total;
        if (!total) return 0;
        return Math.round((count / total) * 100);
    }

    getAbsent(): number {
        const b = this.breakdown();
        const clocked = b.present + b.late + b.onLeave;
        return Math.max(0, b.total - clocked);
    }

    ngOnDestroy(): void {
        this.subscription.unsubscribe();
    }
}
