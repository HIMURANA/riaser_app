import { AccessKeyEnum, ContentKeyEnum } from '@/core/models/permission.model';
import { ManagementReportService } from '@/report/services/management-report.service';
import { MenuStore } from '@/store/user/menu.store';
import { WeekStartService } from '@/shared/services/week-start.service';
import { environment } from '@/environments/environment';
import { SalesReportData, SalesReportSeller, SalesReportTarget } from '@/report/models/sales-report.model';
import { EmployeeCell } from '@/shared/components/employee-cell/employee-cell';
import { BdtAmountPipe } from '@/shared/pipes/bdt-amount.pipe';
import { DurationMinutesPipe } from '@/shared/pipes/duration-minutes.pipe';
import { ApiResponse } from '@/store/master/master.interface';
import { MasterDataStore } from '@/store/master/master-data.store';
import { UserRoleStore } from '@/store/user/user-role.store';
import { UsersStore } from '@/store/user/users.store';
import { CommonModule } from '@angular/common';
import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DatePickerModule } from 'primeng/datepicker';
import { ChartModule } from 'primeng/chart';
import { MessageModule } from 'primeng/message';
import { SelectModule } from 'primeng/select';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { TooltipModule } from 'primeng/tooltip';

const API_BASE = environment.apiBaseUrl;
const MAX_RANGE_DAYS = 366;

type Mode = 'daily' | 'weekly' | 'monthly' | 'custom';
type View = 'performance' | 'funnel' | 'deals';

const pad = (n: number) => n.toString().padStart(2, '0');
const toParam = (d: Date) => `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
const startOfDay = (d: Date) => new Date(d.getFullYear(), d.getMonth(), d.getDate());
const addDays = (d: Date, n: number) => {
    const r = startOfDay(d);
    r.setDate(r.getDate() + n);
    return r;
};

@Component({
    selector: 'app-sales-report',
    imports: [CommonModule, FormsModule, TableModule, TagModule, SelectModule, DatePickerModule, ChartModule, MessageModule, TooltipModule, EmployeeCell, BdtAmountPipe, DurationMinutesPipe],
    templateUrl: './sales-report.html',
    styleUrl: './sales-report.scss'
})
export class SalesReport {
    private readonly menuStore = inject(MenuStore);
    private mgmtReport = inject(ManagementReportService);
    private mgmtMenu = inject(MenuStore);
    /** The management report PDF of this module is only offered to people who may open the Management Report. */
    canExportPdf = computed(() => this.mgmtMenu.hasPermission('management_report', 'read'));
    exportingPdf = signal(false);

    exportPdf() {
        const r = this.range();
        this.mgmtReport.exportModule('sales', r.from, r.to, (b) => this.exportingPdf.set(b));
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
        { value: 'performance', label: 'Sales & targets', icon: 'pi pi-chart-bar' },
        { value: 'funnel', label: 'Leads & follow-ups', icon: 'pi pi-filter' },
        { value: 'deals', label: 'Deals', icon: 'pi pi-list' }
    ];

    mode = signal<Mode>('monthly');
    anchor = signal<Date>(this.today);
    customRange = signal<Date[] | null>(null);
    branchId = signal<number | null>(null);
    sellerId = signal<number | null>(null);
    view = signal<View>('performance');
    showHelp = signal(false);

    // ---- who is looking -------------------------------------------------------------------------
    private role = computed(() => this.userRoleStore.roles()?.[0]?.role);
    /** Data scope of sales_report (Role Permission screen): own = only me, branch = my branch. */
    isAdvisor = computed(() => this.menuStore.dataScope(ContentKeyEnum.SalesReport) === 'own');
    isManager = computed(() => this.menuStore.dataScope(ContentKeyEnum.SalesReport) === 'branch');
    canPickBranch = computed(() => !this.isAdvisor() && !this.isManager());
    canPickSeller = computed(() => !this.isAdvisor());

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

    report = httpResource<ApiResponse<SalesReportData>>(() => (this.query() ? `${API_BASE}/sales-report?${this.query()}` : undefined));
    data = computed(() => this.report.value()?.data ?? null);
    sellers = computed(() => this.data()?.sellers ?? []);
    deals = computed(() => this.data()?.deals ?? []);

    errorMessage = computed(() => {
        const err = this.report.error() as HttpErrorResponse | undefined;
        return err ? (err.error?.message ?? 'Could not load the report. Please try again.') : null;
    });

    /** Target vs achieved per branch, summed over the months in the period. */
    targetCards = computed(() => {
        const d = this.data();
        if (!d) return [];
        const names = new Map(d.branches.map((b) => [b.branchId, b.name ?? `Branch ${b.branchId}`]));
        const byBranch = new Map<number, SalesReportTarget[]>();
        for (const t of d.targets) byBranch.set(t.branchId, [...(byBranch.get(t.branchId) ?? []), t]);

        return [...byBranch.entries()].map(([branchId, rows]) => {
            const target = rows.reduce((a, r) => a + r.target, 0);
            const achieved = rows.reduce((a, r) => a + r.achieved, 0);
            const purposes = ['Sell', 'Rent', 'Land']
                .map((p) => {
                    const pr = rows.filter((r) => r.purpose === p);
                    return { purpose: p, target: pr.reduce((a, r) => a + r.target, 0), achieved: pr.reduce((a, r) => a + r.achieved, 0) };
                })
                .filter((p) => p.target > 0);
            return { branchId, name: names.get(branchId) ?? `Branch ${branchId}`, target, achieved, pct: target ? Math.round((achieved / target) * 100) : 0, purposes };
        });
    });

    chartData = computed(() => {
        const trend = this.data()?.trend ?? [];
        const label = (s: string) => (s.length === 7 ? new Date(+s.slice(0, 4), +s.slice(5) - 1, 1).toLocaleDateString('en-GB', { month: 'short', year: '2-digit' }) : new Date(s).toLocaleDateString('en-GB', { day: '2-digit', month: 'short' }));
        return {
            labels: trend.map((t) => label(t.date)),
            datasets: [
                { type: 'bar', label: 'Deals closed', data: trend.map((t) => t.salesCount), backgroundColor: 'rgba(99, 102, 241, 0.75)', borderRadius: 6, yAxisID: 'y' },
                { type: 'line', label: 'Commission (৳)', data: trend.map((t) => t.commission), borderColor: '#10b981', backgroundColor: '#10b981', tension: 0.35, pointRadius: 2, yAxisID: 'y1' }
            ]
        };
    });

    chartOptions = {
        maintainAspectRatio: false,
        interaction: { mode: 'index', intersect: false },
        plugins: { legend: { position: 'bottom' } },
        scales: {
            y: { beginAtZero: true, ticks: { precision: 0 }, title: { display: true, text: 'Deals' } },
            y1: { beginAtZero: true, position: 'right', grid: { drawOnChartArea: false }, title: { display: true, text: 'Commission' } }
        }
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
        this.sellerId.set(null);
    }

    reset() {
        this.mode.set('monthly');
        this.anchor.set(this.today);
        this.customRange.set(null);
        this.branchId.set(null);
        this.sellerId.set(null);
    }

    branchName(id: number | null | undefined): string {
        return this.masterData.items().branches.find((b) => b.id === id)?.name ?? '—';
    }

    pctClass(p: number | null | undefined): string {
        if (p == null) return '';
        return p >= 100 ? 'good' : p >= 50 ? 'mid' : 'low';
    }

    exportCsv() {
        const users = this.usersStore.users();
        const name = (id: number) => users.find((u) => u.user?.id === id)?.user?.name ?? `User ${id}`;
        const head = ['Seller', 'Branch', 'Deals', 'Sell', 'Rent', 'Land', 'Commission', 'Net commission', 'Deal value', 'Target share', 'Target %', 'Leads assigned', 'Conversion %', 'Follow-ups', 'Completed', 'Overdue', 'SLA in time', 'SLA missed', 'Avg response (min)'];
        const rows = this.sellers().map((s: SalesReportSeller) => [name(s.userId), this.branchName(s.branchId), s.salesCount, s.sellCount, s.rentCount, s.landCount, s.totalCommission, s.netCommission, s.dealValue, Math.round(s.targetShare), s.targetPct ?? '', s.leadsAssigned, s.conversionRate ?? '', s.followUpsTotal, s.followUpsCompleted, s.followUpsOverdue, s.slaOnTime, s.slaMissed, s.avgResponseMinutes ?? '']);
        const esc = (v: unknown) => `"${String(v).replace(/"/g, '""')}"`;
        const csv = [head, ...rows].map((r) => r.map(esc).join(',')).join('\n');
        const blob = new Blob(['﻿' + csv], { type: 'text/csv;charset=utf-8;' });
        const a = document.createElement('a');
        a.href = URL.createObjectURL(blob);
        a.download = `sales-report_${toParam(this.range().from ?? this.today)}_${toParam(this.range().to ?? this.today)}.csv`;
        a.click();
        URL.revokeObjectURL(a.href);
    }
}
