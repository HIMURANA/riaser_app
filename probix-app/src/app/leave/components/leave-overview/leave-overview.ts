import { Component, computed, inject, OnInit, OnDestroy, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ButtonModule } from 'primeng/button';
import { TooltipModule } from 'primeng/tooltip';
import { DialogService, DynamicDialogRef, DynamicDialogConfig } from 'primeng/dynamicdialog';
import { MessageService } from 'primeng/api';
import { ToastModule } from 'primeng/toast';
import { LeaveRequest } from '../leave-request/leave-request';
import { LeaveBalanceDetailsView } from '../leave-balance-details/leave-balance-details';
import { LeaveService } from '../../services/leave.service';
import { LeaveEventService } from '../../services/leave-event.service';
import { LeaveBalance, LeaveRecord } from '../../models/leave.model';
import { UserRoleStore } from '@/store/user/user-role.store';
import { UsersStore } from '@/store/user/users.store';
import { Subject, takeUntil } from 'rxjs';

// Palette for leave types
const PALETTE = [
    { gradient: 'linear-gradient(135deg,#ff6b6b 0%,#ee5a24 100%)', shadow: 'rgba(238,90,36,0.35)', icon: 'pi-heart' },
    { gradient: 'linear-gradient(135deg,#f6d365 0%,#fda085 100%)', shadow: 'rgba(253,160,133,0.35)', icon: 'pi-sun' },
    { gradient: 'linear-gradient(135deg,#667eea 0%,#764ba2 100%)', shadow: 'rgba(118,75,162,0.35)', icon: 'pi-calendar' },
    { gradient: 'linear-gradient(135deg,#11998e 0%,#38ef7d 100%)', shadow: 'rgba(56,239,125,0.35)', icon: 'pi-check-circle' },
    { gradient: 'linear-gradient(135deg,#fc5c7d 0%,#6a3093 100%)', shadow: 'rgba(106,48,147,0.35)', icon: 'pi-star' }
];

@Component({
    selector: 'app-leave-overview',
    imports: [CommonModule, ButtonModule, TooltipModule, ToastModule],
    providers: [DialogService, MessageService],
    templateUrl: './leave-overview.html',
    styleUrl: './leave-overview.scss'
})
export class LeaveOverview implements OnInit, OnDestroy {
    private userRoleStore = inject(UserRoleStore);
    private usersStore = inject(UsersStore);
    private leaveService = inject(LeaveService);
    private leaveEventService = inject(LeaveEventService);
    private dialogService = inject(DialogService);
    private messageService = inject(MessageService);
    private config = inject(DynamicDialogConfig, { optional: true });
    private dynamicDialogRef = inject(DynamicDialogRef, { optional: true });

    private destroy$ = new Subject<void>();

    ref: DynamicDialogRef | undefined;

    // ── State ─────────────────────────────────────────────────
    loadingBalance = signal(true);
    loadingLeaves = signal(true);
    errorBalance = signal<string | null>(null);
    errorLeaves = signal<string | null>(null);

    leaveBalance = signal<LeaveBalance[]>([]);
    /** The leave year the balances belong to, e.g. 1 Jan – 31 Dec 2026. Allowances are restored every leave year. */
    leavePeriod = signal<{ year: number; start: string; end: string } | null>(null);
    allLeaves = signal<LeaveRecord[]>([]);

    // ── Computed slices ───────────────────────────────────────
    pendingLeaves = computed(() => this.allLeaves().filter((l) => l.status === 'Pending'));
    approvedLeaves = computed(() => this.allLeaves().filter((l) => l.status === 'Approved'));
    rejectedLeaves = computed(() =>
        this.allLeaves()
            .filter((l) => l.status === 'Rejected')
            .sort((a, b) => (b.start_date ?? b.roaster_date ?? 0) - (a.start_date ?? a.roaster_date ?? 0))
    );

    private currentUserId = computed(() => {
        // Safely cast config to any to avoid TS2339 error
        const data = (this.config as any)?.data;
        if (data?.userId) return data.userId;

        // Otherwise fallback to logged in user.
        return this.userRoleStore.user()?.id ?? 0;
    });

    isReadOnlyMode: boolean = false;
    viewingUserName: string = 'Employee';

    closeDialog() {
        this.dynamicDialogRef?.close();
    }

    ngOnInit(): void {
        const data = (this.config as any)?.data;
        this.isReadOnlyMode = !!data?.userId;
        this.viewingUserName = data?.userName || 'Employee';

        if (!this.isReadOnlyMode) {
            this.userRoleStore.load();
        }
        this.usersStore.load();
        // Small delay to let userRoleStore hydrate from localStorage if needed
        setTimeout(() => {
            const uid = this.currentUserId();
            if (uid) {
                this.fetchBalance(uid);
                this.fetchLeaves(uid);
            }
        }, 100);

        // Listen for HR approve/reject events — reload balance + leaves automatically
        this.leaveEventService.events$.pipe(takeUntil(this.destroy$)).subscribe((evt) => {
            const uid = this.currentUserId();
            // Only reload if the event affects this user's overview
            if (uid && (!evt.userId || evt.userId === uid)) {
                this.fetchBalance(uid);
                this.fetchLeaves(uid);
            }
        });
    }

    ngOnDestroy(): void {
        this.destroy$.next();
        this.destroy$.complete();
    }

    // ── Data loading ─────────────────────────────────────────
    fetchBalance(userId: number) {
        this.loadingBalance.set(true);
        this.leaveService.getBalance(userId).subscribe({
            next: (res) => {
                this.leaveBalance.set(res.success ? (res.data ?? []) : []);
                this.leavePeriod.set(res.success && res.year && res.period_start && res.period_end ? { year: res.year, start: res.period_start, end: res.period_end } : null);
                this.loadingBalance.set(false);
            },
            error: () => {
                this.errorBalance.set('Could not load leave balance.');
                this.loadingBalance.set(false);
            }
        });
    }

    fetchLeaves(userId: number) {
        this.loadingLeaves.set(true);
        this.leaveService.getLeaves(userId).subscribe({
            next: (res) => {
                this.allLeaves.set(res.success ? (res.data ?? []) : []);
                this.loadingLeaves.set(false);
            },
            error: () => {
                this.errorLeaves.set('Could not load leave records.');
                this.loadingLeaves.set(false);
            }
        });
    }

    // ── Leave request modal ──────────────────────────────────
    onLeaveRequest() {
        this.ref = this.dialogService.open(LeaveRequest, {
            header: '', // header is inside the component
            width: '560px',
            modal: true,
            data: this.leaveBalance(),
            contentStyle: { padding: '0' },
            styleClass: 'lr-dialog-shell'
        });

        this.ref.onClose.subscribe((result: any) => {
            if (result?.submitted) {
                this.messageService.add({
                    severity: 'success',
                    summary: 'Submitted',
                    detail: 'Your leave request has been submitted for approval.',
                    life: 4000
                });
                const uid = this.currentUserId();
                if (uid) this.fetchLeaves(uid);
            }
        });
    }

    // ── Cancel a pending request ─────────────────────────────
    // Balance details: dates taken, how the balance was earned, and the roster monthly ledger.
    openDetails(lb: LeaveBalance) {
        this.ref = this.dialogService.open(LeaveBalanceDetailsView, {
            header: '',
            showHeader: false,
            width: '960px',
            modal: true,
            dismissableMask: true,
            breakpoints: { '1024px': '95vw' },
            data: { userId: this.currentUserId(), leaveTypeId: lb.leaveTypeId },
            contentStyle: { padding: '1.25rem', 'max-height': '85vh', overflow: 'auto' }
        });
    }

    cancelRequest(item: LeaveRecord) {
        if (!confirm(`Cancel this ${item.leaveType?.name ?? 'leave'} request?`)) return;

        this.leaveService.cancelLeave(item.id).subscribe({
            next: (res) => {
                if (res.success) {
                    this.messageService.add({ severity: 'success', summary: 'Cancelled', detail: 'Leave request cancelled.', life: 3000 });
                    const uid = this.currentUserId();
                    if (uid) {
                        this.fetchLeaves(uid);
                        this.fetchBalance(uid);
                    }
                } else {
                    this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message ?? 'Could not cancel.', life: 3000 });
                }
            },
            error: () => this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to cancel request.', life: 3000 })
        });
    }

    // ── Helpers ──────────────────────────────────────────────
    palette(index: number) {
        return PALETTE[index % PALETTE.length];
    }

    getUsedDays(lb: LeaveBalance): number {
        return lb.allocated_leave_days - lb.remaining_leave_days;
    }

    getUsedPercent(lb: LeaveBalance): number {
        if (!lb.allocated_leave_days) return 0;
        return Math.round((this.getUsedDays(lb) / lb.allocated_leave_days) * 100);
    }

    msToDate(ms: number | null): string {
        if (!ms) return '—';
        return new Date(ms).toLocaleDateString('en-GB', {
            day: '2-digit',
            month: 'short',
            year: 'numeric'
        });
    }

    msToDateTime(ms: number | null | undefined): string {
        if (!ms) return '—';
        return new Date(ms)
            .toLocaleString('en-GB', {
                day: '2-digit',
                month: 'short',
                year: 'numeric',
                hour: '2-digit',
                minute: '2-digit',
                hour12: true
            })
            .replace(/am|pm/i, (m) => m.toUpperCase());
    }

    msToDateFull(ms: number | null): string {
        if (!ms) return '—';
        return new Date(ms)
            .toLocaleString('en-GB', {
                day: '2-digit',
                month: 'short',
                year: 'numeric',
                hour: '2-digit',
                minute: '2-digit',
                hour12: true
            })
            .replace(/am|pm/i, (m) => m.toUpperCase());
    }

    /**
     * Returns the leave duration in days.
     * Prefers the stored `total_leave_duration_days` value from the API.
     * Falls back to calculating working days from start_date → end_date
     * (or 1 day for roster/single-day leaves) when the stored value is 0 or null.
     */
    computeDays(item: LeaveRecord): number {
        if (item.total_leave_duration_days && item.total_leave_duration_days > 0) {
            return item.total_leave_duration_days;
        }

        // Roster leave: always 1 day
        if (item.roaster_date && !item.start_date) return 1;

        const startMs = item.start_date ?? item.roaster_date;
        const endMs = item.end_date ?? item.start_date ?? item.roaster_date;

        if (!startMs || !endMs) return 0;

        const start = new Date(startMs);
        start.setHours(0, 0, 0, 0);
        const end = new Date(endMs);
        end.setHours(0, 0, 0, 0);

        if (end < start) return 0;

        // Count weekdays (Mon–Fri) between start and end inclusive
        let days = 0;
        const cur = new Date(start);
        while (cur <= end) {
            const dow = cur.getDay();
            if (dow !== 0 && dow !== 6) days++;
            cur.setDate(cur.getDate() + 1);
        }
        return days || 1; // Minimum 1 day
    }

    // ── Delegate ("Assign Responsibilities To") helpers ───────
    getAssignedUserName(item: LeaveRecord): string {
        const id = item.assign_to;
        if (!id) return '';
        return this.usersStore.users().find((u) => u.user.id === id)?.user?.name ?? 'Colleague';
    }

    delegateStatusLabel(item: LeaveRecord): string {
        if (item.isReviewAccepted) return 'Accepted';
        if (item.isReviewRejected) return 'Declined';
        return 'Awaiting response';
    }

    delegateStatusClass(item: LeaveRecord): string {
        if (item.isReviewAccepted) return 'delegate-accepted';
        if (item.isReviewRejected) return 'delegate-declined';
        return 'delegate-pending';
    }

    /** Called externally (e.g. after HR approve/reject) to reload both lists */
    reloadAll() {
        const uid = this.currentUserId();
        if (uid) {
            this.fetchBalance(uid);
            this.fetchLeaves(uid);
        }
    }
}
