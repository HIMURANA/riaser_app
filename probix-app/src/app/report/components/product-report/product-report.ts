import { AccessKeyEnum, ContentKeyEnum } from '@/core/models/permission.model';
import { ManagementReportService } from '@/report/services/management-report.service';
import { MenuStore } from '@/store/user/menu.store';
import { WeekStartService } from '@/shared/services/week-start.service';
import { environment } from '@/environments/environment';
import { ProductHealth, ProductReportData } from '@/report/models/product-report.model';
import { EmployeeCell } from '@/shared/components/employee-cell/employee-cell';
import { BdtAmountPipe } from '@/shared/pipes/bdt-amount.pipe';
import { MasterDataStore } from '@/store/master/master-data.store';
import { ApiResponse } from '@/store/master/master.interface';
import { UserRoleStore } from '@/store/user/user-role.store';
import { UsersStore } from '@/store/user/users.store';
import { CommonModule } from '@angular/common';
import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ChartModule } from 'primeng/chart';
import { DatePickerModule } from 'primeng/datepicker';
import { InputNumberModule } from 'primeng/inputnumber';
import { MessageModule } from 'primeng/message';
import { SelectModule } from 'primeng/select';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { TooltipModule } from 'primeng/tooltip';

const API_BASE = environment.apiBaseUrl;
const MAX_RANGE_DAYS = 366;

type Mode = 'daily' | 'weekly' | 'monthly' | 'custom';
type View = 'overview' | 'inventory' | 'persons' | 'collectors' | 'followups' | 'sold' | 'pipeline';

const pad = (n: number) => n.toString().padStart(2, '0');
const toParam = (d: Date) => `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
const startOfDay = (d: Date) => new Date(d.getFullYear(), d.getMonth(), d.getDate());
const addDays = (d: Date, n: number) => {
    const r = startOfDay(d);
    r.setDate(r.getDate() + n);
    return r;
};

export const STAGE_LABELS: Record<string, string> = {
    DataCollected: 'Data collected',
    ApprovedForListing: 'Approved for listing',
    Features: 'Features & amenities',
    Pricing: 'Pricing & commission',
    Visual: 'Visual done',
    Mou: 'MOU done',
    OnboardRequested: 'Onboard requested',
    Onboarded: 'Onboarded (live)',
    SoldOut: 'Sold out',
    Rejected: 'Rejected'
};

@Component({
    selector: 'app-product-report',
    imports: [CommonModule, FormsModule, TableModule, TagModule, SelectModule, DatePickerModule, InputNumberModule, ChartModule, MessageModule, TooltipModule, EmployeeCell, BdtAmountPipe],
    templateUrl: './product-report.html',
    styleUrls: ['../sales-report/sales-report.scss', '../lead-report/lead-report.scss', './product-report.scss']
})
export class ProductReport {
    private readonly menuStore = inject(MenuStore);
    private mgmtReport = inject(ManagementReportService);
    private mgmtMenu = inject(MenuStore);
    /** The management report PDF of this module is only offered to people who may open the Management Report. */
    canExportPdf = computed(() => this.mgmtMenu.hasPermission('management_report', 'read'));
    exportingPdf = signal(false);

    exportPdf() {
        const r = this.range();
        this.mgmtReport.exportModule('collectors', r.from, r.to, (b) => this.exportingPdf.set(b));
    }

    private weeks = inject(WeekStartService);
    private masterData = inject(MasterDataStore);
    private usersStore = inject(UsersStore);
    private userRoleStore = inject(UserRoleStore);

    readonly today = startOfDay(new Date());

    modes: { value: Mode; label: string }[] = [
        { value: 'daily', label: 'Daily' },
        { value: 'weekly', label: 'Weekly' },
        { value: 'monthly', label: 'Monthly' },
        { value: 'custom', label: 'Custom' }
    ];

    views: { value: View; label: string; icon: string }[] = [
        { value: 'overview', label: 'Life cycle', icon: 'pi pi-sitemap' },
        { value: 'inventory', label: 'Live inventory', icon: 'pi pi-building' },
        { value: 'persons', label: 'Product persons', icon: 'pi pi-user-edit' },
        { value: 'collectors', label: 'Data collectors', icon: 'pi pi-database' },
        { value: 'followups', label: 'Follow-up MIS', icon: 'pi pi-exclamation-triangle' },
        { value: 'sold', label: 'Sold out', icon: 'pi pi-check-circle' },
        { value: 'pipeline', label: 'Pipeline & stuck', icon: 'pi pi-list' }
    ];

    purposeOptions = [
        { label: 'Sell', value: 1 },
        { label: 'Rent', value: 2 },
        { label: 'Land', value: 3 }
    ];

    mode = signal<Mode>('monthly');
    anchor = signal<Date>(this.today);
    customRange = signal<Date[] | null>(null);
    branchId = signal<number | null>(null);
    purpose = signal<number | null>(null);
    personId = signal<number | null>(null);
    dcId = signal<number | null>(null);
    stuckDays = signal<number | null>(7);
    view = signal<View>('overview');
    showHelp = signal(false);

    // ---- who is looking -------------------------------------------------------------------------
    private role = computed(() => this.userRoleStore.roles()?.[0]?.role);
    /** Data scope of product_report (Role Permission screen); for own, data collectors see what they collected, others their own products. */
    private ownScope = computed(() => this.menuStore.dataScope(ContentKeyEnum.ProductReport) === 'own');
    isPersonOnly = computed(() => this.ownScope() && !this.menuStore.inPool(AccessKeyEnum.PoolDataCollector));
    isCollectorOnly = computed(() => this.ownScope() && this.menuStore.inPool(AccessKeyEnum.PoolDataCollector));
    canPickBranch = computed(() => !this.isPersonOnly() && !this.isCollectorOnly());
    canPickPerson = computed(() => !this.isPersonOnly());
    canPickCollector = computed(() => !this.isCollectorOnly());

    branchOptions = computed(() => this.masterData.items().branches.map((b) => ({ label: b.name ?? `Branch ${b.id}`, value: b.id })));

    private staff(pool: AccessKeyEnum) {
        const branch = this.branchId();
        return this.usersStore
            .users()
            .filter((u) => u.user?.isActive !== false && u.roles.some((r) => this.menuStore.roleInPool(r.roleId, pool) && (branch == null || r.branchId == branch)))
            .map((u) => ({ label: u.user.name, value: u.user.id }));
    }
    personOptions = computed(() => this.staff(AccessKeyEnum.PoolProductAdvisor));
    collectorOptions = computed(() => this.staff(AccessKeyEnum.PoolDataCollector));

    // ---- period ---------------------------------------------------------------------------------
    range = computed<{ from: Date | null; to: Date | null; error: string | null }>(() => {
        const a = this.anchor();
        switch (this.mode()) {
            case 'daily':
                return { from: a, to: a, error: null };
            case 'weekly': {
                // Weeks start the day after the weekly off days (Time Clock settings), not on Monday.
                const start = this.weeks.weekStart(a);
                const end = addDays(start, 6);
                return { from: start, to: end > this.today ? this.today : end, error: null };
            }
            case 'monthly': {
                const first = new Date(a.getFullYear(), a.getMonth(), 1);
                const last = new Date(a.getFullYear(), a.getMonth() + 1, 0);
                return { from: first, to: last > this.today ? this.today : last, error: null };
            }
        }
        const r = this.customRange();
        if (!r?.[0]) return { from: null, to: null, error: 'Select a start and end date to view the report.' };
        if (!r[1]) return { from: null, to: null, error: 'Now select the end date (click the same day again for a single day).' };
        const from = startOfDay(r[0]);
        const to = startOfDay(r[1]);
        if (to > this.today) return { from: null, to: null, error: 'End date cannot be in the future.' };
        if (from > to) return { from: null, to: null, error: 'Start date cannot be after end date.' };
        if ((to.getTime() - from.getTime()) / 86_400_000 > MAX_RANGE_DAYS) return { from: null, to: null, error: `Date range cannot be longer than ${MAX_RANGE_DAYS} days.` };
        return { from, to, error: null };
    });

    stuckError = computed(() => {
        const v = this.stuckDays();
        return v == null || v < 1 || v > 90 ? 'Enter a number of days between 1 and 90.' : null;
    });

    periodLabel = computed(() => {
        const { from, to } = this.range();
        if (!from || !to) return 'Choose a period';
        const fmt = (d: Date, y = true) => d.toLocaleDateString('en-GB', { day: '2-digit', month: 'short', ...(y ? { year: 'numeric' } : {}) });
        if (this.mode() === 'monthly') return from.toLocaleDateString('en-GB', { month: 'long', year: 'numeric' });
        return from.getTime() === to.getTime() ? fmt(from) : `${fmt(from, false)} – ${fmt(to)}`;
    });

    canGoNext = computed(() => {
        const to = this.range().to;
        return this.mode() !== 'custom' && !!to && to < this.today;
    });

    // ---- data -----------------------------------------------------------------------------------
    private query = computed(() => {
        const { from, to, error } = this.range();
        if (error || !from || !to || this.stuckError()) return null;
        const p = [`fromDate=${toParam(from)}`, `toDate=${toParam(to)}`, `stuckDays=${this.stuckDays()}`];
        if (this.canPickBranch() && this.branchId() != null) p.push(`branchId=${this.branchId()}`);
        if (this.purpose() != null) p.push(`purpose=${this.purpose()}`);
        if (this.canPickPerson() && this.personId() != null) p.push(`productPersonId=${this.personId()}`);
        if (this.canPickCollector() && this.dcId() != null) p.push(`dcId=${this.dcId()}`);
        return p.join('&');
    });

    report = httpResource<ApiResponse<ProductReportData>>(() => (this.query() ? `${API_BASE}/product-report?${this.query()}` : undefined));
    data = computed(() => this.report.value()?.data ?? null);

    errorMessage = computed(() => {
        const err = this.report.error() as HttpErrorResponse | undefined;
        return err ? (err.error?.message ?? 'Could not load the report. Please try again.') : null;
    });

    stageLabel = (s: string) => STAGE_LABELS[s] ?? s;

    pipelineStages = computed(() => {
        const d = this.data();
        if (!d) return [];
        const max = Math.max(1, ...d.stages.map((s) => s.count));
        return d.stages.map((s) => ({ ...s, label: STAGE_LABELS[s.stage] ?? s.stage, widthPct: Math.round((s.count / max) * 100) }));
    });

    funnel = computed(() => {
        const steps = this.data()?.funnel ?? [];
        const top = steps[0]?.reached || 0;
        return steps.map((s, i) => ({
            ...s,
            widthPct: top ? Math.max(4, Math.round((s.reached / top) * 100)) : 0,
            ofTotal: top ? Math.round((s.reached / top) * 100) : 0,
            fromPrev: i > 0 && steps[i - 1].reached ? Math.round((s.reached / steps[i - 1].reached) * 100) : null
        }));
    });

    attention = computed(() => {
        const d = this.data();
        return {
            persons: d?.persons.filter((p) => p.health === 'Attention').length ?? 0,
            collectors: d?.collectors.filter((c) => c.health === 'Attention').length ?? 0,
            watch: (d?.persons.filter((p) => p.health === 'Watch').length ?? 0) + (d?.collectors.filter((c) => c.health === 'Watch').length ?? 0)
        };
    });

    trendChart = computed(() => {
        const trend = this.data()?.trend ?? [];
        const label = (s: string) => (s.length === 7 ? new Date(+s.slice(0, 4), +s.slice(5) - 1, 1).toLocaleDateString('en-GB', { month: 'short', year: '2-digit' }) : new Date(s).toLocaleDateString('en-GB', { day: '2-digit', month: 'short' }));
        return {
            labels: trend.map((t) => label(t.date)),
            datasets: [
                { label: 'Collected', data: trend.map((t) => t.collected), backgroundColor: 'rgba(99, 102, 241, 0.8)', borderRadius: 4 },
                { label: 'Onboarded', data: trend.map((t) => t.onboarded), backgroundColor: 'rgba(16, 185, 129, 0.8)', borderRadius: 4 },
                { label: 'Sold out', data: trend.map((t) => t.soldOut), backgroundColor: 'rgba(245, 158, 11, 0.85)', borderRadius: 4 }
            ]
        };
    });

    barOptions = {
        maintainAspectRatio: false,
        plugins: { legend: { position: 'bottom' } },
        scales: { y: { beginAtZero: true, ticks: { precision: 0 } } }
    };

    constructor() {
        this.usersStore.load();
        this.userRoleStore.load();
    }

    // ---- actions --------------------------------------------------------------------------------
    setMode(m: Mode) {
        this.mode.set(m);
        if (m !== 'custom') this.anchor.set(this.today);
    }

    step(dir: 1 | -1) {
        const a = this.anchor();
        const next = this.mode() === 'daily' ? addDays(a, dir) : this.mode() === 'weekly' ? addDays(a, 7 * dir) : new Date(a.getFullYear(), a.getMonth() + dir, 1);
        this.anchor.set(next > this.today ? this.today : next);
    }

    onBranchChange(id: number | null) {
        this.branchId.set(id);
        this.personId.set(null);
        this.dcId.set(null);
    }

    reset() {
        this.mode.set('monthly');
        this.anchor.set(this.today);
        this.customRange.set(null);
        this.branchId.set(null);
        this.purpose.set(null);
        this.personId.set(null);
        this.dcId.set(null);
        this.stuckDays.set(7);
    }

    healthSeverity(h: ProductHealth): 'success' | 'warn' | 'danger' {
        return h === 'Good' ? 'success' : h === 'Watch' ? 'warn' : 'danger';
    }

    healthLabel(h: ProductHealth): string {
        return h === 'Good' ? 'Working well' : h === 'Watch' ? 'Watch' : 'Needs attention';
    }

    branchName(id: number | null | undefined): string {
        return this.masterData.items().branches.find((b) => b.id === id)?.name ?? '—';
    }

    maxCount(list: { count: number }[] | undefined): number {
        return Math.max(1, ...(list ?? []).map((x) => x.count));
    }

    exportCsv() {
        const d = this.data();
        if (!d) return;
        const users = this.usersStore.users();
        const name = (id: number | null) => (id == null ? '' : (users.find((u) => u.user?.id === id)?.user?.name ?? `User ${id}`));
        const rows: (string | number)[][] = [['Product person', 'Assigned', 'Open', 'Stuck', 'Actions', 'Onboarded', 'Sold', 'Follow-ups due', 'Done', 'Missed', 'Backlog', 'Days since activity', 'Health', 'Reasons']];
        for (const p of d.persons) rows.push([name(p.userId), p.assignedTotal, p.openProducts, p.stuck, p.actions, p.onboarded, p.soldOut, p.followUpsDue, p.followUpsDone, p.followUpsMissed, p.followUpsBacklog, p.daysSinceActivity ?? '', this.healthLabel(p.health), p.flags.join('; ')]);
        rows.push([]);
        rows.push(['Data collector', 'Collected', 'Approved', 'Rejected', 'Pending', 'Approval %', 'Onboarded', 'Sold', 'Last collected (days ago)', 'Health', 'Reasons']);
        for (const c of d.collectors) rows.push([name(c.userId), c.collected, c.approved, c.rejected, c.pendingApproval, c.approvalRate ?? '', c.onboarded, c.soldOut, c.daysSinceCollected ?? '', this.healthLabel(c.health), c.flags.join('; ')]);
        const esc = (v: unknown) => `"${String(v).replace(/"/g, '""')}"`;
        const csv = rows.map((r) => r.map(esc).join(',')).join('\n');
        const a = document.createElement('a');
        a.href = URL.createObjectURL(new Blob(['﻿' + csv], { type: 'text/csv;charset=utf-8;' }));
        a.download = `product-report_${toParam(this.range().from ?? this.today)}_${toParam(this.range().to ?? this.today)}.csv`;
        a.click();
        URL.revokeObjectURL(a.href);
    }
}
