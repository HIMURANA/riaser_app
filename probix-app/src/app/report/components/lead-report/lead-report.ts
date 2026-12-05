import { AccessKeyEnum, ContentKeyEnum } from '@/core/models/permission.model';
import { ManagementReportService } from '@/report/services/management-report.service';
import { MenuStore } from '@/store/user/menu.store';
import { WeekStartService } from '@/shared/services/week-start.service';
import { environment } from '@/environments/environment';
import { LeadOriginGroup, LeadReportData, LeadReportSeller } from '@/report/models/lead-report.model';
import { EmployeeCell } from '@/shared/components/employee-cell/employee-cell';
import { BdtAmountPipe } from '@/shared/pipes/bdt-amount.pipe';
import { DurationMinutesPipe } from '@/shared/pipes/duration-minutes.pipe';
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
import { MessageModule } from 'primeng/message';
import { SelectModule } from 'primeng/select';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { TooltipModule } from 'primeng/tooltip';

const API_BASE = environment.apiBaseUrl;
const MAX_RANGE_DAYS = 366;

type Mode = 'daily' | 'weekly' | 'monthly' | 'custom';
type View = 'overview' | 'sources' | 'queries' | 'sellers' | 'requirements' | 'leads';

const pad = (n: number) => n.toString().padStart(2, '0');
const toParam = (d: Date) => `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
const startOfDay = (d: Date) => new Date(d.getFullYear(), d.getMonth(), d.getDate());
const addDays = (d: Date, n: number) => {
    const r = startOfDay(d);
    r.setDate(r.getDate() + n);
    return r;
};

@Component({
    selector: 'app-lead-report',
    imports: [CommonModule, FormsModule, TableModule, TagModule, SelectModule, DatePickerModule, ChartModule, MessageModule, TooltipModule, EmployeeCell, BdtAmountPipe, DurationMinutesPipe],
    templateUrl: './lead-report.html',
    styleUrls: ['../sales-report/sales-report.scss', './lead-report.scss']
})
export class LeadReport {
    private readonly menuStore = inject(MenuStore);
    private mgmtReport = inject(ManagementReportService);
    private mgmtMenu = inject(MenuStore);
    /** The management report PDF of this module is only offered to people who may open the Management Report. */
    canExportPdf = computed(() => this.mgmtMenu.hasPermission('management_report', 'read'));
    exportingPdf = signal(false);

    exportPdf() {
        const r = this.range();
        this.mgmtReport.exportModule('leads', r.from, r.to, (b) => this.exportingPdf.set(b));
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
        { value: 'overview', label: 'Life cycle', icon: 'pi pi-filter' },
        { value: 'sources', label: 'Sources & origin', icon: 'pi pi-share-alt' },
        { value: 'queries', label: 'Form queries', icon: 'pi pi-inbox' },
        { value: 'sellers', label: 'Seller activity', icon: 'pi pi-phone' },
        { value: 'requirements', label: 'Requirements', icon: 'pi pi-home' },
        { value: 'leads', label: 'Lead list', icon: 'pi pi-list' }
    ];

    mode = signal<Mode>('monthly');
    anchor = signal<Date>(this.today);
    customRange = signal<Date[] | null>(null);
    branchId = signal<number | null>(null);
    sellerId = signal<number | null>(null);
    view = signal<View>('overview');
    showHelp = signal(false);

    // ---- who is looking -------------------------------------------------------------------------
    private role = computed(() => this.userRoleStore.roles()?.[0]?.role);
    /** Data scope of lead_report (Role Permission screen): own = only my leads, branch = my branch. */
    private scope = computed(() => this.menuStore.dataScope(ContentKeyEnum.LeadReport));
    isOwnOnly = computed(() => this.scope() === 'own');
    isBranchScoped = computed(() => this.scope() === 'branch');
    canPickBranch = computed(() => !this.isOwnOnly() && !this.isBranchScoped());
    canPickSeller = computed(() => !this.isOwnOnly());

    branchOptions = computed(() => this.masterData.items().branches.map((b) => ({ label: b.name ?? `Branch ${b.id}`, value: b.id })));

    sellerOptions = computed(() => {
        const branch = this.branchId();
        return this.usersStore
            .users()
            .filter((u) => u.user?.isActive !== false && u.roles.some((r) => this.menuStore.roleInPool(r.roleId, AccessKeyEnum.PoolSalesAdvisor) && (branch == null || r.branchId == branch)))
            .map((u) => ({ label: u.user.name, value: u.user.id }));
    });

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
        if (error || !from || !to) return null;
        const p = [`fromDate=${toParam(from)}`, `toDate=${toParam(to)}`];
        if (this.canPickBranch() && this.branchId() != null) p.push(`branchId=${this.branchId()}`);
        if (this.canPickSeller() && this.sellerId() != null) p.push(`userId=${this.sellerId()}`);
        return p.join('&');
    });

    report = httpResource<ApiResponse<LeadReportData>>(() => (this.query() ? `${API_BASE}/lead-report?${this.query()}` : undefined));
    data = computed(() => this.report.value()?.data ?? null);
    sellers = computed(() => this.data()?.sellers ?? []);

    errorMessage = computed(() => {
        const err = this.report.error() as HttpErrorResponse | undefined;
        return err ? (err.error?.message ?? 'Could not load the report. Please try again.') : null;
    });

    /** Funnel bars: width relative to the first step; conversion relative to the previous step. */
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

    /** Query funnel: forms filled -> called -> made a lead -> registered (the leads that began as ad forms). */
    queryFunnel = computed(() => {
        const q = this.data()?.queries;
        if (!q) return [];
        const steps = [
            { stage: 'Form filled', reached: q.received },
            { stage: 'Called', reached: q.called },
            { stage: 'Prospect', reached: q.prospect },
            { stage: 'Made a lead', reached: q.madeLeads }
        ];
        const top = steps[0].reached || 0;
        return steps.map((s, i) => ({
            ...s,
            widthPct: top ? Math.max(4, Math.round((s.reached / top) * 100)) : 0,
            ofTotal: top ? Math.round((s.reached / top) * 100) : 0,
            fromPrev: i > 0 && steps[i - 1].reached ? Math.round((s.reached / steps[i - 1].reached) * 100) : null
        }));
    });

    originShare = computed(() => {
        const k = this.data()?.kpi;
        const total = k?.newLeads ?? 0;
        const pct = (n: number) => (total ? Math.round((n / total) * 100) : 0);
        return [
            { group: 'Marketing' as LeadOriginGroup, label: 'From marketing', icon: 'pi pi-megaphone', count: k?.marketingLeads ?? 0, pct: pct(k?.marketingLeads ?? 0), cls: 'c-indigo' },
            { group: 'Sales' as LeadOriginGroup, label: 'By sales people', icon: 'pi pi-briefcase', count: k?.salesLeads ?? 0, pct: pct(k?.salesLeads ?? 0), cls: 'c-green' },
            { group: 'Other' as LeadOriginGroup, label: 'Other / admin', icon: 'pi pi-users', count: k?.otherLeads ?? 0, pct: pct(k?.otherLeads ?? 0), cls: 'c-amber' }
        ];
    });

    trendChart = computed(() => {
        const trend = this.data()?.trend ?? [];
        const label = (s: string) => (s.length === 7 ? new Date(+s.slice(0, 4), +s.slice(5) - 1, 1).toLocaleDateString('en-GB', { month: 'short', year: '2-digit' }) : new Date(s).toLocaleDateString('en-GB', { day: '2-digit', month: 'short' }));
        return {
            labels: trend.map((t) => label(t.date)),
            datasets: [
                { label: 'Marketing', data: trend.map((t) => t.marketing), backgroundColor: 'rgba(99, 102, 241, 0.8)', borderRadius: 4 },
                { label: 'Sales', data: trend.map((t) => t.sales), backgroundColor: 'rgba(16, 185, 129, 0.8)', borderRadius: 4 },
                { label: 'Other', data: trend.map((t) => t.other), backgroundColor: 'rgba(245, 158, 11, 0.8)', borderRadius: 4 }
            ]
        };
    });

    sourceChart = computed(() => {
        const s = this.data()?.sources ?? [];
        const palette = ['#6366f1', '#10b981', '#f59e0b', '#0ea5e9', '#ec4899', '#8b5cf6', '#14b8a6', '#f97316', '#64748b', '#84cc16'];
        return { labels: s.map((x) => x.name), datasets: [{ data: s.map((x) => x.leads), backgroundColor: s.map((_, i) => palette[i % palette.length]) }] };
    });

    stackedOptions = {
        maintainAspectRatio: false,
        plugins: { legend: { position: 'bottom' } },
        scales: { x: { stacked: true }, y: { stacked: true, beginAtZero: true, ticks: { precision: 0 } } }
    };
    doughnutOptions = { maintainAspectRatio: false, plugins: { legend: { position: 'right' } }, cutout: '62%' };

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
        this.sellerId.set(null);
    }

    reset() {
        this.mode.set('monthly');
        this.anchor.set(this.today);
        this.customRange.set(null);
        this.branchId.set(null);
        this.sellerId.set(null);
    }

    stageSeverity(stage: string): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
        switch (stage) {
            case 'Registration':
                return 'success';
            case 'Token':
            case 'HighProspect':
                return 'info';
            case 'Junk':
                return 'danger';
            case 'Hold':
                return 'warn';
            default:
                return 'secondary';
        }
    }

    stageLabel(stage: string): string {
        return stage.replace(/([A-Z])/g, ' $1').trim();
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
        const rows: (string | number)[][] = [['Lead', 'Date', 'Client', 'Source', 'Facebook ad', 'Origin', 'Entered by', 'Assigned to', 'Purpose', 'Area', 'Stage']];
        for (const l of d.leads) rows.push([l.id, new Date(l.createdAt).toLocaleDateString('en-GB'), l.clientName, l.sourceName, l.campaign ?? '', l.group, name(l.createdBy), name(l.assignee), l.purpose, l.area ?? '', this.stageLabel(l.stage)]);
        const esc = (v: unknown) => `"${String(v).replace(/"/g, '""')}"`;
        const csv = rows.map((r) => r.map(esc).join(',')).join('\n');
        const a = document.createElement('a');
        a.href = URL.createObjectURL(new Blob(['﻿' + csv], { type: 'text/csv;charset=utf-8;' }));
        a.download = `lead-report_${toParam(this.range().from ?? this.today)}_${toParam(this.range().to ?? this.today)}.csv`;
        a.click();
        URL.revokeObjectURL(a.href);
    }

    trackSeller(_: number, s: LeadReportSeller) {
        return s.userId;
    }
}
