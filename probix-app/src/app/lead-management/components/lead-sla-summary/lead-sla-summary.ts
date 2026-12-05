import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { environment } from '@/environments/environment';
import { LeadSlaSummaryRow } from '@/lead-management/models/lead-sla.model';
import { EmployeeCell } from '@/shared/components/employee-cell/employee-cell';
import { DurationMinutesPipe } from '@/shared/pipes/duration-minutes.pipe';
import { ApiResponse } from '@/store/master/master.interface';
import { MenuStore } from '@/store/user/menu.store';
import { UserRoleStore } from '@/store/user/user-role.store';
import { CommonModule } from '@angular/common';
import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { TooltipModule } from 'primeng/tooltip';

const API_BASE = environment.apiBaseUrl;
const STORAGE_KEY = 'lead-sla-summary';

type Period = 'yesterday' | 'week' | 'month';

const pad = (n: number) => n.toString().padStart(2, '0');
const toParam = (d: Date) => `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;

/**
 * "Follow-up speed" panel on the to-do list: per-seller on-time count, misses and average office time
 * to first follow-up. Only shown to QC, sales managers/heads, admins, and roles granted the
 * "Follow-up Speed" permission; collapsible, and the open/closed state is remembered per browser.
 */
@Component({
    selector: 'app-lead-sla-summary',
    imports: [CommonModule, RouterLink, TableModule, TagModule, TooltipModule, EmployeeCell, DurationMinutesPipe],
    templateUrl: './lead-sla-summary.html',
    styleUrl: './lead-sla-summary.scss'
})
export class LeadSlaSummary {
    private menuStore = inject(MenuStore);
    private userRoleStore = inject(UserRoleStore);

    private readonly QC_SUPERVISOR_ROLE_ID = 11;

    periods: { value: Period; label: string; days: number }[] = [
        { value: 'yesterday', label: 'Last day', days: 1 },
        { value: 'week', label: 'Weekly', days: 7 },
        { value: 'month', label: 'Monthly', days: 30 }
    ];

    period = signal<Period>('week');
    open = signal(this.readOpen());
    showHelp = signal(false);

    canView = computed(() => {
        const role = this.userRoleStore.roles()?.[0]?.role;
        const byRole = !!role && (role.accessLevel >= 100 || (role.departmentId == 2 && role.accessLevel >= 2) || role.id === this.QC_SUPERVISOR_ROLE_ID);
        return byRole || this.menuStore.hasPermission(ContentKeyEnum.LeadFollowUpSpeed, PermissionEnum.Read);
    });

    canOpenReport = computed(() => this.menuStore.hasMenu('lead_follow_up_sla'));

    /** Completed days only: the window always ends yesterday. */
    range = computed(() => {
        const days = this.periods.find((p) => p.value === this.period())!.days;
        const to = new Date();
        to.setDate(to.getDate() - 1);
        const from = new Date(to);
        from.setDate(from.getDate() - (days - 1));
        return { from, to };
    });

    summary = httpResource<ApiResponse<LeadSlaSummaryRow[]>>(() => {
        if (!this.canView() || !this.open()) return undefined;
        const { from, to } = this.range();
        return `${API_BASE}/lead-sla/summary?fromDate=${toParam(from)}&toDate=${toParam(to)}`;
    });

    rows = computed(() => this.summary.value()?.data ?? []);

    totals = computed(() => {
        const rows = this.rows();
        const responded = rows.reduce((a, r) => a + r.responded, 0);
        return {
            assigned: rows.reduce((a, r) => a + r.totalAssigned, 0),
            missed: rows.reduce((a, r) => a + r.missed, 0),
            avg: responded ? rows.reduce((a, r) => a + (r.avgResponseMinutes ?? 0) * r.responded, 0) / responded : null
        };
    });

    errorMessage = computed(() => {
        const err = this.summary.error() as HttpErrorResponse | undefined;
        return err ? (err.error?.message ?? 'Could not load follow-up speed. Please try again.') : null;
    });

    toggle() {
        this.open.set(!this.open());
        try {
            localStorage.setItem(STORAGE_KEY, this.open() ? 'open' : 'closed');
        } catch {
            /* remembering the state is a convenience only */
        }
    }

    missRate(row: LeadSlaSummaryRow): number {
        return row.totalAssigned ? Math.round((row.missed / row.totalAssigned) * 100) : 0;
    }

    private readOpen(): boolean {
        try {
            return localStorage.getItem(STORAGE_KEY) !== 'closed';
        } catch {
            return true;
        }
    }
}
