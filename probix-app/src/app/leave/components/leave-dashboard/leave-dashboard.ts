import { CommonModule } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { LeaveRecord } from '@/leave/models/leave.model';
import { LeaveService } from '@/leave/services/leave.service';
import { LeaveEventService } from '@/leave/services/leave-event.service';
import { UsersStore } from '@/store/user/users.store';
import { ButtonModule } from 'primeng/button';
import { DatePickerModule } from 'primeng/datepicker';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { TooltipModule } from 'primeng/tooltip';
import { DialogService, DynamicDialogRef } from 'primeng/dynamicdialog';
import { LeaveOverview } from '../leave-overview/leave-overview';
import { LeaveActionDialog } from '../leave-action-dialog/leave-action-dialog';
import { MessageService } from 'primeng/api';
import { ToastModule } from 'primeng/toast';
import { SignalRService } from '@/shared/services/signalr.service';
import { SelectButtonModule } from 'primeng/selectbutton';
import { CommonService } from '@/shared/services/common.service';

@Component({
    selector: 'app-leave-dashboard',
    standalone: true,
    imports: [CommonModule, FormsModule, ButtonModule, DatePickerModule, InputTextModule, SelectModule, TooltipModule, ToastModule, SelectButtonModule],
    providers: [DialogService, MessageService],
    templateUrl: './leave-dashboard.html',
    styleUrl: './leave-dashboard.scss'
})
export class LeaveDashboard implements OnInit {
    private leaveService = inject(LeaveService);
    public usersStore = inject(UsersStore);
    private dialogService = inject(DialogService);
    private messageService = inject(MessageService);
    private leaveEventService = inject(LeaveEventService);
    private signalrService = inject(SignalRService);
    private commonService = inject(CommonService);
    private dialogRef: DynamicDialogRef | undefined;

    // Data
    allLeaves = signal<LeaveRecord[]>([]);
    isLoading = signal<boolean>(false);

    // Filters
    searchQuery = signal<string>('');
    selectedDepartmentId = signal<number | null>(null);
    selectedBranchId = signal<number | null>(null);
    selectedDateRange = signal<Date[] | null>(null);

    statusFilter = signal<string>('Pending');
    monthFilter = signal<Date | null>(new Date());

    statusOptions = [
        { label: 'Active', value: 'Pending' },
        { label: 'Approved', value: 'Approved' },
        { label: 'Rejected', value: 'Rejected' },
        { label: 'All', value: 'All' }
    ];

    // Dropdown options
    departments = computed(() => {
        const users = this.usersStore.users().filter((u) => u.user?.isActive !== false);
        const depts = new Map<number, string>();
        users.forEach((u) => {
            u.roles?.forEach((r) => {
                if (r.role?.department) depts.set(r.role.department.id, r.role.department.name);
            });
        });
        return Array.from(depts, ([value, label]) => ({ label, value }));
    });

    branches = computed(() => {
        const users = this.usersStore.users().filter((u) => u.user?.isActive !== false);
        const brs = new Map<number, string>();
        users.forEach((u) => {
            u.roles?.forEach((r) => {
                if (r.branch) brs.set(r.branch.id, r.branch.name);
            });
        });
        return Array.from(brs, ([value, label]) => ({ label, value }));
    });

    // Derived computed
    filteredLeaves = computed(() => {
        let leaves = this.allLeaves();
        const q = this.searchQuery().toLowerCase();
        const deptId = this.selectedDepartmentId();
        const branchId = this.selectedBranchId();
        const dates = this.selectedDateRange();
        const status = this.statusFilter();
        const monthDt = this.monthFilter();
        const allUsers = this.usersStore.users();

        return leaves
            .filter((l) => {
                const u = allUsers.find((user) => user.user.id === l.userId);
                if (u?.user?.isActive === false) return false;

                const name = (u?.user.name || l.user?.name || '').toLowerCase();
                const empId = (u?.user.employeeId || l.user?.employeeId || '').toLowerCase();

                if (q && !name.includes(q) && !empId.includes(q)) return false;

                if (deptId || branchId) {
                    if (!u) return false;
                    const matchesDept = deptId ? u.roles?.some((r) => r.role?.departmentId === deptId) : true;
                    const matchesBranch = branchId ? u.roles?.some((r) => r.branchId === branchId) : true;
                    if (!matchesDept || !matchesBranch) return false;
                }

                if (dates && dates.length === 2 && dates[0] && dates[1]) {
                    const fStart = dates[0].getTime();
                    const fEnd = dates[1].getTime();
                    const lStart = l.start_date || l.roaster_date || 0;
                    const lEnd = l.end_date || l.start_date || l.roaster_date || 0;
                    if (lEnd < fStart || lStart > fEnd) return false;
                }

                if (status && status !== 'All' && l.status !== status) {
                    return false;
                }

                if (monthDt) {
                    const lStart = l.start_date || l.roaster_date;
                    if (lStart) {
                        const lDate = new Date(lStart);
                        if (lDate.getMonth() !== monthDt.getMonth() || lDate.getFullYear() !== monthDt.getFullYear()) {
                            return false;
                        }
                    } else {
                        // If no start date, maybe filter by createdAt?
                        const cDate = new Date(l.createdAt?.toString() || '');
                        if (cDate.getMonth() !== monthDt.getMonth() || cDate.getFullYear() !== monthDt.getFullYear()) {
                            return false;
                        }
                    }
                }

                return true;
            })
            .sort((a, b) => (b.start_date || b.roaster_date || 0) - (a.start_date || a.roaster_date || 0));
    });

    ngOnInit() {
        this.usersStore.load();
        this.fetchLeaves();

        this.signalrService.onLeaveRefresh$.subscribe((refresh) => {
            if (refresh) {
                this.fetchLeaves();
            }
        });
    }

    fetchLeaves() {
        this.isLoading.set(true);
        this.leaveService.getAllLeaves().subscribe({
            next: (res) => {
                if (res.success) this.allLeaves.set(res.data);
                this.isLoading.set(false);
            },
            error: () => this.isLoading.set(false)
        });
    }

    msToDateStr(ms: number | null | undefined): string {
        if (!ms) return 'N/A';
        return new Date(ms).toLocaleDateString();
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

    /**
     * Returns the leave duration in days.
     * Prefers stored total_leave_duration_days; falls back to calculating
     * weekdays between start_date and end_date when value is 0 or null.
     */
    computeDays(leave: LeaveRecord): number {
        if (leave.total_leave_duration_days && leave.total_leave_duration_days > 0) {
            return leave.total_leave_duration_days;
        }
        if (leave.roaster_date && !leave.start_date) return 1;

        const startMs = leave.start_date ?? leave.roaster_date;
        const endMs = leave.end_date ?? leave.start_date ?? leave.roaster_date;
        if (!startMs || !endMs) return 0;

        const start = new Date(startMs);
        start.setHours(0, 0, 0, 0);
        const end = new Date(endMs);
        end.setHours(0, 0, 0, 0);
        if (end < start) return 0;

        let days = 0;
        const cur = new Date(start);
        while (cur <= end) {
            const dow = cur.getDay();
            if (dow !== 0 && dow !== 6) days++;
            cur.setDate(cur.getDate() + 1);
        }
        return days || 1;
    }

    getUser(userId: number) {
        return this.usersStore.users().find((u) => u.user.id === userId)?.user;
    }

    // ── Delegate ("Assign Responsibilities To") helpers ───────
    delegateStatusLabel(leave: LeaveRecord): string {
        if (leave.isReviewAccepted) return 'Accepted';
        if (leave.isReviewRejected) return 'Declined';
        return 'Awaiting response';
    }

    delegateStatusClass(leave: LeaveRecord): string {
        if (leave.isReviewAccepted) return 'delegate-accepted';
        if (leave.isReviewRejected) return 'delegate-declined';
        return 'delegate-pending';
    }

    getAvatar(userId: number, fallbackName?: string): string {
        const user = this.getUser(userId);
        return this.commonService.getAvatarUrl(user?.imgUrl, user?.name || fallbackName, {
            size: 80,
            background: 'random'
        });
    }

    openLeaveOverview(userId: number) {
        const user = this.getUser(userId);
        const userName = user?.name || 'Unknown Employee';
        this.dialogRef = this.dialogService.open(LeaveOverview, {
            showHeader: false,
            width: '95vw',
            style: { maxWidth: '1200px' },
            data: { userId, userName },
            modal: true,
            contentStyle: { overflow: 'auto', padding: '0' }
        });
    }

    // ── Modern dialog-based approve / reject ─────────────────────────────────

    openActionDialog(leave: LeaveRecord, mode: 'approve' | 'reject') {
        this.dialogRef = this.dialogService.open(LeaveActionDialog, {
            showHeader: false,
            modal: true,
            dismissableMask: true,
            contentStyle: { padding: '0', borderRadius: '1.5rem', overflow: 'hidden' },
            style: { borderRadius: '1.5rem' },
            data: { leave, mode }
        });

        this.dialogRef.onClose.subscribe((result) => {
            if (!result) return; // cancelled

            if (result.success) {
                const isApprove = result.mode === 'approve';
                this.messageService.add({
                    severity: isApprove ? 'success' : 'info',
                    summary: isApprove ? 'Leave Approved' : 'Leave Rejected',
                    detail: isApprove ? 'The leave request has been approved.' : 'The leave request has been rejected.',
                    life: 4000
                });
                // Refresh the dashboard list
                this.fetchLeaves();
                // Broadcast event so any open LeaveOverview reloads balance + leaves
                this.leaveEventService.emit({
                    event: isApprove ? 'approved' : 'rejected',
                    leaveId: leave.id,
                    userId: leave.user_id ?? leave.userId
                });
            } else {
                this.messageService.add({
                    severity: 'error',
                    summary: 'Action Failed',
                    detail: result.message || 'Could not complete the action. Please try again.',
                    life: 4000
                });
            }
        });
    }
}
