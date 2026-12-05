import { CommonModule } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { ButtonModule } from 'primeng/button';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { SkeletonModule } from 'primeng/skeleton';
import { TooltipModule } from 'primeng/tooltip';
import { LeaveBalanceDetails, LeaveTakenInfo, RosterDutyInfo, RosterMonthInfo } from '../../models/leave.model';
import { LeaveService } from '../../services/leave.service';

const MONTHS = ['January', 'February', 'March', 'April', 'May', 'June', 'July', 'August', 'September', 'October', 'November', 'December'];

interface DutyGroup {
    key: string;
    label: string;
    earned: number;
    duties: RosterDutyInfo[];
}

/**
 * The story behind one leave balance: how it is made up, every leave taken (with dates), and for roster leave the
 * duty days that earned it plus the month-by-month ledger (earned, carried in, used, expired, carried out).
 * Opened from the "Details" button on a balance card (data: { userId, leaveTypeId }).
 */
@Component({
    selector: 'app-leave-balance-details',
    imports: [CommonModule, ButtonModule, SkeletonModule, TooltipModule],
    templateUrl: './leave-balance-details.html'
})
export class LeaveBalanceDetailsView implements OnInit {
    private leaveService = inject(LeaveService);
    private config = inject(DynamicDialogConfig);
    private ref = inject(DynamicDialogRef);

    private userId = this.config.data?.userId as number;
    private leaveTypeId = this.config.data?.leaveTypeId as number;

    year = signal<number | undefined>(undefined);
    loading = signal(true);
    error = signal<string | null>(null);
    details = signal<LeaveBalanceDetails | null>(null);

    isRoster = computed(() => !!this.details()?.leave_type.is_roster);
    rules = computed(() => this.details()?.roster?.rules ?? null);

    /** Duty days grouped by month, newest month first. */
    dutyGroups = computed<DutyGroup[]>(() => {
        const duties = this.details()?.roster?.duties ?? [];
        const map = new Map<string, DutyGroup>();
        for (const d of duties) {
            const key = `${d.year}-${String(d.month).padStart(2, '0')}`;
            if (!map.has(key)) map.set(key, { key, label: this.monthLabel(d.year, d.month), earned: 0, duties: [] });
            const g = map.get(key)!;
            g.duties.push(d);
            g.earned += d.credit;
        }
        return [...map.values()].sort((a, b) => b.key.localeCompare(a.key)).map((g) => ({ ...g, duties: g.duties.sort((a, b) => b.date.localeCompare(a.date)) }));
    });

    /** Months worth showing: skip empty months before the first activity, keep every month from then on. */
    months = computed<RosterMonthInfo[]>(() => {
        const all = this.details()?.roster?.months ?? [];
        const firstActive = all.findIndex((m) => m.earned || m.carried_in || m.used);
        return firstActive < 0 ? all.filter((m) => m.is_current) : all.slice(firstActive);
    });

    currentMonth = computed(() => this.details()?.roster?.months.find((m) => m.is_current) ?? null);
    totalExpired = computed(() => (this.details()?.roster?.months ?? []).reduce((s, m) => s + m.expired, 0));

    ngOnInit(): void {
        this.load();
    }

    load() {
        this.loading.set(true);
        this.error.set(null);
        this.leaveService.getBalanceDetails(this.userId, this.leaveTypeId, this.year()).subscribe({
            next: (res) => {
                if (res.success) {
                    this.details.set(res.data);
                    this.year.set(res.data.year);
                } else {
                    this.error.set(res.message || 'Could not load the details.');
                }
                this.loading.set(false);
            },
            error: (err) => {
                this.error.set(err?.error?.message || 'Could not load the details.');
                this.loading.set(false);
            }
        });
    }

    changeYear(delta: number) {
        const y = this.year();
        if (!y) return;
        this.year.set(y + delta);
        this.load();
    }

    close() {
        this.ref.close();
    }

    // ── Helpers used by the template ──
    monthLabel(year: number, month: number): string {
        return `${MONTHS[month - 1]} ${year}`;
    }

    dutyDate(date: string): Date {
        return new Date(`${date}T00:00:00`);
    }

    /** "5 Oct" or "5 Oct – 7 Oct" */
    leaveRange(l: LeaveTakenInfo): { from: Date | null; to: Date | null; multi: boolean } {
        const from = l.start_date ? new Date(l.start_date) : null;
        const to = l.end_date ? new Date(l.end_date) : null;
        return { from, to, multi: !!from && !!to && from.toDateString() !== to.toDateString() };
    }

    statusClass(status: string): string {
        switch (status) {
            case 'Approved':
                return 'bg-green-500/15 text-green-700 dark:text-green-400';
            case 'Rejected':
                return 'bg-red-500/15 text-red-600';
            case 'Pending':
            case 'Requested':
                return 'bg-amber-500/15 text-amber-700 dark:text-amber-400';
            default:
                return 'bg-surface-200 dark:bg-surface-700 text-muted-color';
        }
    }

    usedPercent(): number {
        const d = this.details();
        return d && d.allocated > 0 ? Math.min(100, Math.round((d.used / d.allocated) * 100)) : 0;
    }

    /** One plain sentence explaining where this balance comes from. */
    origin(): string {
        const d = this.details();
        if (!d) return '';
        const lt = d.leave_type;
        if (lt.is_roster) {
            const r = d.roster?.rules;
            return `Earned by working on a weekly off day or a public holiday: ${r?.half_day_hours ?? 4}+ hours earns half a day and ${r?.full_day_hours ?? 6}+ hours earns a full day. ${d.roster?.duties.length ?? 0} duty day(s) earned ${d.roster?.total_earned ?? 0} day(s) this leave year.`;
        }
        if (d.is_override) return `Set by HR to ${d.allocated} day(s) for this leave year. This is usually a starting balance worked out from the joining date, or a manual adjustment.`;
        if (lt.max_days_allowed) return `A yearly allowance of ${lt.max_days_allowed} day(s). It is restored in full at the start of every leave year and unused days do not carry over.`;
        return 'No yearly limit is set for this leave type, so it is not counted against a fixed allowance.';
    }
}
