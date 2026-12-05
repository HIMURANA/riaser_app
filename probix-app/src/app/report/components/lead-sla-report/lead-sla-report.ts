import { environment } from '@/environments/environment';
import { ContentKeyEnum, PermissionEnum, AccessKeyEnum } from '@/core/models/permission.model';
import { LeadAssignDialog, LeadHandOverMode } from '@/lead-management/components/lead-assign-dialog/lead-assign-dialog';
import { openLeadOverview } from '@/lead-management/components/lead-overview/lead-overview';
import { LeadSlaMissedRow, LeadSlaSummaryRow } from '@/lead-management/models/lead-sla.model';
import { EmployeeCell } from '@/shared/components/employee-cell/employee-cell';
import { DurationMinutesPipe } from '@/shared/pipes/duration-minutes.pipe';
import { ApiResponse } from '@/store/master/master.interface';
import { MenuStore } from '@/store/user/menu.store';
import { UserRoleStore } from '@/store/user/user-role.store';
import { UsersStore } from '@/store/user/users.store';
import { CommonModule } from '@angular/common';
import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ToastModule } from 'primeng/toast';
import { ButtonModule } from 'primeng/button';
import { DialogService, DynamicDialogModule } from 'primeng/dynamicdialog';
import { DatePickerModule } from 'primeng/datepicker';
import { MessageModule } from 'primeng/message';
import { SelectModule } from 'primeng/select';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { TooltipModule } from 'primeng/tooltip';

const API_BASE = environment.apiBaseUrl;
const MAX_RANGE_DAYS = 366;

type Period = 'yesterday' | 'week' | 'month' | 'custom';

const pad = (n: number) => n.toString().padStart(2, '0');
const toParam = (d: Date) => `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
const startOfDay = (d: Date) => new Date(d.getFullYear(), d.getMonth(), d.getDate());
const addDays = (d: Date, n: number) => {
    const r = startOfDay(d);
    r.setDate(r.getDate() + n);
    return r;
};

@Component({
    selector: 'app-lead-sla-report',
    imports: [CommonModule, FormsModule, TableModule, TagModule, SelectModule, DatePickerModule, MessageModule, TooltipModule, ToastModule, ButtonModule, DynamicDialogModule, EmployeeCell, DurationMinutesPipe, LeadAssignDialog],
    providers: [DialogService],
    templateUrl: './lead-sla-report.html',
    styleUrl: './lead-sla-report.scss'
})
export class LeadSlaReport {
    usersStore = inject(UsersStore);
    userRoleStore = inject(UserRoleStore);
    private menuStore = inject(MenuStore);
    private dialogService = inject(DialogService);

    /** QC, sales managers and above (Lead Manage permission) can hand a missed lead to someone. */
    canHandOver = computed(() => this.menuStore.hasPermission(ContentKeyEnum.LeadMange, PermissionEnum.Write));
    assignOpen = signal(false);
    assignMode = signal<LeadHandOverMode>('reassign');
    assignIds = signal<number[]>([]);

    /** Reports only cover finished days, so the latest selectable day is yesterday. */
    readonly yesterday = addDays(new Date(), -1);

    periods: { value: Period; label: string; hint: string }[] = [
        { value: 'yesterday', label: 'Last day', hint: 'Yesterday only' },
        { value: 'week', label: 'Weekly', hint: 'Last 7 days' },
        { value: 'month', label: 'Monthly', hint: 'Last 30 days' },
        { value: 'custom', label: 'Custom', hint: 'Pick dates' }
    ];

    period = signal<Period>('week');
    customRange = signal<Date[] | null>(null);
    sellerId = signal<number | null>(null);
    showHelp = signal(true);

    /** A sales advisor only ever sees their own numbers, so the seller filter is pointless for them. */
    canPickSeller = computed(() => {
        return this.menuStore.dataScope(ContentKeyEnum.LeadFollowUpSla) !== 'own' || this.menuStore.dataScope(ContentKeyEnum.LeadFollowUpSpeed) === 'all';
    });

    sellerOptions = computed(() =>
        this.usersStore
            .users()
            .filter((u) => u.user?.isActive !== false && u.roles.some((r) => this.menuStore.roleInPool(r.roleId, AccessKeyEnum.PoolSalesAdvisor)))
            .map((u) => ({ label: u.user.name, value: u.user.id }))
    );

    /** The effective from/to for the chosen period, or an error message when a custom range is invalid. */
    dates = computed<{ from: Date | null; to: Date | null; error: string | null }>(() => {
        const y = this.yesterday;
        switch (this.period()) {
            case 'yesterday':
                return { from: y, to: y, error: null };
            case 'week':
                return { from: addDays(y, -6), to: y, error: null };
            case 'month':
                return { from: addDays(y, -29), to: y, error: null };
        }
        const r = this.customRange();
        if (!r?.[0]) return { from: null, to: null, error: 'Select a start and end date to view the report.' };
        if (!r[1]) return { from: null, to: null, error: 'Now select the end date (click the same day again for a single day).' };
        const from = startOfDay(r[0]);
        const to = startOfDay(r[1]);
        if (to > y) return { from: null, to: null, error: 'Today and future dates are not included. Choose dates up to yesterday.' };
        if (from > to) return { from: null, to: null, error: 'Start date cannot be after end date.' };
        if ((to.getTime() - from.getTime()) / 86_400_000 > MAX_RANGE_DAYS) return { from: null, to: null, error: `Date range cannot be longer than ${MAX_RANGE_DAYS} days.` };
        return { from, to, error: null };
    });

    private query = computed(() => {
        const d = this.dates();
        if (d.error || !d.from || !d.to) return null;
        const params = [`fromDate=${toParam(d.from)}`, `toDate=${toParam(d.to)}`];
        if (this.canPickSeller() && this.sellerId() != null) params.push(`userId=${this.sellerId()}`);
        return params.join('&');
    });

    // Returning undefined keeps httpResource idle while the selected dates are invalid.
    summary = httpResource<ApiResponse<LeadSlaSummaryRow[]>>(() => (this.query() ? `${API_BASE}/lead-sla/summary?${this.query()}` : undefined));
    missed = httpResource<ApiResponse<LeadSlaMissedRow[]>>(() => (this.query() ? `${API_BASE}/lead-sla/missed?${this.query()}` : undefined));

    rows = computed(() => this.summary.value()?.data ?? []);
    missedRows = computed(() => this.missed.value()?.data ?? []);

    totals = computed(() => {
        const rows = this.rows();
        const assigned = rows.reduce((a, r) => a + r.totalAssigned, 0);
        const missed = rows.reduce((a, r) => a + r.missed, 0);
        const followedUp = rows.reduce((a, r) => a + r.followedUp, 0);
        const responded = rows.reduce((a, r) => a + r.responded, 0);
        const weighted = rows.reduce((a, r) => a + (r.avgResponseMinutes ?? 0) * r.responded, 0);
        return {
            assigned,
            missed,
            followedUp,
            missRate: assigned ? Math.round((missed / assigned) * 100) : 0,
            avg: responded ? weighted / responded : null
        };
    });

    /** Human-readable server error (e.g. a validation message) for the loaded resources. */
    errorMessage = computed(() => {
        const err = (this.summary.error() ?? this.missed.error()) as HttpErrorResponse | undefined;
        if (!err) return null;
        return err.error?.message ?? 'Could not load the report. Please try again.';
    });

    constructor() {
        this.usersStore.load();
        this.userRoleStore.load();
        this.menuStore.load();
    }

    details(row: LeadSlaMissedRow) {
        openLeadOverview(this.dialogService, row.leadId);
    }

    hand(mode: LeadHandOverMode, row: LeadSlaMissedRow) {
        this.assignMode.set(mode);
        this.assignIds.set([row.leadId]);
        this.assignOpen.set(true);
    }

    afterHandOver() {
        this.missed.reload();
        this.summary.reload();
    }

    onCustomRange(range: Date[] | null) {
        this.customRange.set(range);
    }

    missRate(row: LeadSlaSummaryRow): number {
        return row.totalAssigned ? Math.round((row.missed / row.totalAssigned) * 100) : 0;
    }

    resetFilters() {
        this.period.set('week');
        this.customRange.set(null);
        this.sellerId.set(null);
    }
}
