import { ManagementReportService } from '@/report/services/management-report.service';
import { MenuStore } from '@/store/user/menu.store';
import { WeekStartService } from '@/shared/services/week-start.service';
import { environment } from '@/environments/environment';
import { MarketingDailyCell, MarketingException, MarketingMember, MarketingReportData } from '@/report/models/marketing-report.model';
import { EmployeeCell } from '@/shared/components/employee-cell/employee-cell';
import { DurationMinutesPipe } from '@/shared/pipes/duration-minutes.pipe';
import { ApiResponse } from '@/store/master/master.interface';
import { UsersStore } from '@/store/user/users.store';
import { CommonModule } from '@angular/common';
import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, effect, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { DatePickerModule } from 'primeng/datepicker';
import { MessageModule } from 'primeng/message';
import { SelectModule } from 'primeng/select';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { TooltipModule } from 'primeng/tooltip';

const API_BASE = environment.apiBaseUrl;
const MAX_RANGE_DAYS = 93;

type Mode = 'daily' | 'weekly' | 'monthly' | 'custom';
type View = 'attention' | 'team' | 'daily' | 'work' | 'ads';

const pad = (n: number) => n.toString().padStart(2, '0');
const toParam = (d: Date) => `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
const startOfDay = (d: Date) => new Date(d.getFullYear(), d.getMonth(), d.getDate());
const addDays = (d: Date, n: number) => {
    const r = startOfDay(d);
    r.setDate(r.getDate() + n);
    return r;
};

/** What each kind of slip is called, how bad it reads, and where to fix it. */
const ISSUE_TYPES: Record<string, { label: string; icon: string; tone: 'bad' | 'warn' | 'info' }> = {
    query_overdue: { label: 'Form query not followed up', icon: 'pi pi-inbox', tone: 'bad' },
    owner_overdue: { label: 'Owner not called back', icon: 'pi pi-home', tone: 'bad' },
    followup_overdue: { label: 'Lead follow-up missed', icon: 'pi pi-phone', tone: 'bad' },
    shoot_late: { label: 'Shoot not done on its day', icon: 'pi pi-camera', tone: 'bad' },
    edit_overdue: { label: 'Editing past its estimate', icon: 'pi pi-pencil', tone: 'bad' },
    work_overdue: { label: 'Planned work not marked done', icon: 'pi pi-briefcase', tone: 'warn' },
    edit_late: { label: 'Editing finished late', icon: 'pi pi-clock', tone: 'warn' },
    edit_no_estimate: { label: 'Editing not planned', icon: 'pi pi-calendar-plus', tone: 'warn' },
    request_waiting: { label: 'Shoot request waiting', icon: 'pi pi-hourglass', tone: 'info' }
};

/**
 * Marketing team scorecard: for every member, what they did in the period (shoots, editing, planned calendar work, form
 * queries, lead follow-ups, data entry) and a list of what slipped. Managers see everyone; members see only themselves.
 */
@Component({
    selector: 'app-marketing-report',
    imports: [CommonModule, FormsModule, RouterLink, TableModule, TagModule, SelectModule, DatePickerModule, MessageModule, TooltipModule, EmployeeCell, DurationMinutesPipe],
    templateUrl: './marketing-report.html',
    styleUrls: ['../sales-report/sales-report.scss', '../lead-report/lead-report.scss', './marketing-report.scss']
})
export class MarketingReport {
    private mgmtReport = inject(ManagementReportService);
    private mgmtMenu = inject(MenuStore);
    /** The management report PDF of this module is only offered to people who may open the Management Report. */
    canExportPdf = computed(() => this.mgmtMenu.hasPermission('management_report', 'read'));
    exportingPdf = signal(false);

    exportPdf() {
        const r = this.range();
        this.mgmtReport.exportModule('marketing', r.from, r.to, (b) => this.exportingPdf.set(b));
    }

    private weeks = inject(WeekStartService);
    private usersStore = inject(UsersStore);
    readonly today = startOfDay(new Date());
    readonly issueTypes = ISSUE_TYPES;

    modes: { value: Mode; label: string }[] = [
        { value: 'daily', label: 'Daily' },
        { value: 'weekly', label: 'Weekly' },
        { value: 'monthly', label: 'Monthly' },
        { value: 'custom', label: 'Custom' }
    ];

    mode = signal<Mode>('weekly');
    anchor = signal<Date>(this.today);
    customRange = signal<Date[] | null>(null);
    memberId = signal<number | null>(null);
    view = signal<View>('attention');
    typeFilter = signal<string | null>(null);
    showHelp = signal(false);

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
        if (this.memberId() != null) p.push(`userId=${this.memberId()}`);
        return p.join('&');
    });

    report = httpResource<ApiResponse<MarketingReportData>>(() => (this.query() ? `${API_BASE}/marketing-report?${this.query()}` : undefined));
    data = computed(() => this.report.value()?.data ?? null);

    errorMessage = computed(() => {
        const err = this.report.error() as HttpErrorResponse | undefined;
        return err ? (err.error?.message ?? 'Could not load the report. Please try again.') : null;
    });

    /** Everyone in the team, remembered from the unfiltered load so the picker keeps all names while one is selected. */
    private known = signal<{ label: string; value: number }[]>([]);
    memberOptions = computed(() => this.known());
    isTeam = computed(() => this.data()?.scope === 'team');

    views = computed<{ value: View; label: string; icon: string; count?: number }[]>(() => [
        { value: 'attention', label: 'Needs attention', icon: 'pi pi-exclamation-triangle', count: this.data()?.kpi.issues },
        { value: 'team', label: 'Team scorecard', icon: 'pi pi-users' },
        { value: 'daily', label: 'Day by day', icon: 'pi pi-calendar' },
        { value: 'work', label: 'Planned work', icon: 'pi pi-briefcase' },
        ...(this.data()?.ads ? [{ value: 'ads' as View, label: 'Ads & queries', icon: 'pi pi-megaphone' }] : [])
    ]);

    exceptions = computed(() => {
        const t = this.typeFilter();
        return (this.data()?.exceptions ?? []).filter((e) => !t || e.type === t);
    });

    issueChips = computed(() => {
        const counts = this.data()?.issueCounts ?? {};
        return Object.keys(ISSUE_TYPES)
            .filter((k) => counts[k])
            .map((k) => ({ type: k, count: counts[k], ...ISSUE_TYPES[k] }));
    });

    /** Day-by-day: darker cell = more done that day. */
    private maxCell = computed(() => Math.max(1, ...(this.data()?.daily.rows ?? []).flatMap((r) => r.cells.map((c) => c.total))));

    dailyRows = computed(() => {
        const d = this.data();
        if (!d) return [];
        const byId = new Map(d.members.map((m) => [m.userId, m]));
        return d.daily.rows.map((r) => ({ ...r, member: byId.get(r.userId)!, total: r.cells.reduce((a, c) => a + c.total, 0), idleDays: r.cells.filter((c, i) => !c.total && !this.isWeekend(d.daily.days[i])).length }));
    });

    constructor() {
        this.usersStore.load();
        effect(() => {
            const d = this.data();
            if (d && d.scope === 'team' && this.memberId() == null) this.known.set(d.members.map((m) => ({ label: m.name, value: m.userId })));
        });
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

    reset() {
        this.mode.set('weekly');
        this.anchor.set(this.today);
        this.customRange.set(null);
        this.memberId.set(null);
        this.typeFilter.set(null);
    }

    toggleType(t: string) {
        this.typeFilter.set(this.typeFilter() === t ? null : t);
    }

    // ---- display helpers ------------------------------------------------------------------------
    issueOf = (type: string) => ISSUE_TYPES[type] ?? { label: type, icon: 'pi pi-info-circle', tone: 'info' as const };

    /** 90 -> "1h 30m", 3000 -> "2d 2h". */
    lateText(minutes: number): string {
        const m = Math.max(0, Math.round(minutes));
        if (m < 60) return `${m}m`;
        if (m < 1440) return `${Math.floor(m / 60)}h ${m % 60}m`;
        const h = Math.floor((m % 1440) / 60);
        return `${Math.floor(m / 1440)}d ${h}h`;
    }

    link(e: MarketingException): { path: string[]; query?: Record<string, number> } {
        switch (e.refKind) {
            case 'owner':
                return { path: ['/product/submission-follow-up'], query: { open: e.refId } };
            case 'query':
                return { path: ['/lead/queries'], query: { id: e.refId } };
            case 'lead':
                return { path: ['/lead/edit', String(e.refId)] };
            case 'request':
                return { path: ['/media/requests'], query: { id: e.refId } };
            default:
                return { path: ['/media/calendar'] };
        }
    }

    isWeekend(day: string): boolean {
        const w = new Date(day).getDay();
        return w === 5; // Friday is the weekly off day; the office schedule can differ, so this only softens the idle count
    }

    dayLabel(day: string): string {
        const d = new Date(day);
        return d.toLocaleDateString('en-GB', { day: '2-digit', month: 'short' });
    }

    weekday(day: string): string {
        return new Date(day).toLocaleDateString('en-GB', { weekday: 'short' }).slice(0, 2);
    }

    cellShade(c: MarketingDailyCell): string {
        if (!c.total) return 'h0';
        const ratio = c.total / this.maxCell();
        return ratio > 0.75 ? 'h4' : ratio > 0.5 ? 'h3' : ratio > 0.25 ? 'h2' : 'h1';
    }

    cellTip(c: MarketingDailyCell, day: string): string {
        if (!c.total) return `${this.dayLabel(day)}: nothing recorded`;
        const parts = [
            c.shoot && `${c.shoot} shoot${c.shoot > 1 ? 's' : ''}`,
            c.edit && `${c.edit} edit${c.edit > 1 ? 's' : ''} finished`,
            c.work && `${c.work} planned task${c.work > 1 ? 's' : ''} done`,
            c.query && `${c.query} query action${c.query > 1 ? 's' : ''}`,
            c.followup && `${c.followup} lead follow-up${c.followup > 1 ? 's' : ''}`,
            c.entry && `${c.entry} entr${c.entry > 1 ? 'ies' : 'y'}`
        ].filter(Boolean);
        return `${this.dayLabel(day)}: ${parts.join(', ')}`;
    }

    memberScoreTone(m: MarketingMember): 'ok' | 'warn' | 'bad' {
        if (m.lateIssues > 0 || m.queries.overdue > 0) return 'bad';
        if (m.issues > 0 || m.actions === 0) return 'warn';
        return 'ok';
    }

    maxPlanned = computed(() => Math.max(1, ...(this.data()?.workByKind ?? []).map((k) => k.planned)));

    exportCsv() {
        const d = this.data();
        if (!d) return;
        const rows: (string | number)[][] = [
            ['Member', 'Role', 'Actions', 'Active days', 'Shoots done', 'Shoots late', 'Edits done', 'Edits overdue', 'Edits finished late', 'Avg edit hours', 'Planned tasks', 'Tasks done', 'Tasks overdue', 'Planned hours', 'Queries assigned', 'Queries contacted', 'Queries overdue', 'Avg query response (min)', 'Follow-ups done', 'Follow-ups overdue', 'SLA missed', 'Products entered', 'Leads entered', 'Onboard actions', 'Issues']
        ];
        for (const m of d.members)
            rows.push([m.name, m.role, m.actions, m.activeDays, m.shoots.done, m.shoots.late, m.edits.done, m.edits.overdue, m.edits.lateDone, m.edits.avgHours ?? '', m.work.planned, m.work.done, m.work.overdue, m.work.hours, m.queries.assigned, m.queries.contacted, m.queries.overdue, m.queries.avgResponseMinutes ?? '', m.followUps.done, m.followUps.overdue, m.followUps.slaMissed, m.entries.products, m.entries.leads, m.entries.onboard, m.issues]);
        const esc = (v: unknown) => `"${String(v).replace(/"/g, '""')}"`;
        const csv = rows.map((r) => r.map(esc).join(',')).join('\n');
        const a = document.createElement('a');
        a.href = URL.createObjectURL(new Blob(['﻿' + csv], { type: 'text/csv;charset=utf-8;' }));
        a.download = `marketing-report_${toParam(this.range().from ?? this.today)}_${toParam(this.range().to ?? this.today)}.csv`;
        a.click();
        URL.revokeObjectURL(a.href);
    }
}
