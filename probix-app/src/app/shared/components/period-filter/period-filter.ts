import { WeekStartService } from '@/shared/services/week-start.service';
import { CommonModule } from '@angular/common';
import { Component, computed, effect, inject, input, model, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DatePickerModule } from 'primeng/datepicker';

export type PeriodMode = 'daily' | 'weekly' | 'monthly' | 'custom' | 'all';

/** A chosen period as Unix-millisecond bounds: from is inclusive, to is exclusive. Both null = all time. */
export interface PeriodRange {
    mode: PeriodMode;
    from: number | null;
    to: number | null;
    label: string;
}

const MODE_LABEL: Record<PeriodMode, string> = { daily: 'Daily', weekly: 'Weekly', monthly: 'Monthly', custom: 'Custom', all: 'All' };
const startOfDay = (d: Date) => new Date(d.getFullYear(), d.getMonth(), d.getDate());
const addDays = (d: Date, n: number) => {
    const r = startOfDay(d);
    r.setDate(r.getDate() + n);
    return r;
};

/**
 * Daily / Weekly / Monthly / Custom / All date filter with a previous-next stepper. Weeks start on the day after the weekly
 * off days (Time Clock settings), not on Monday. Bind the result with [(range)].
 */
@Component({
    selector: 'app-period-filter',
    imports: [CommonModule, FormsModule, DatePickerModule],
    template: `
        <div class="pf">
            <div class="pf-modes" role="group" aria-label="Period">
                @for (m of modes(); track m) {
                <button type="button" [class.on]="mode() === m" (click)="setMode(m)">{{ labels[m] }}</button>
                }
            </div>

            @if (mode() === 'custom') {
            <p-datepicker [ngModel]="customRange()" (ngModelChange)="customRange.set($event)" selectionMode="range" [showIcon]="true" [showButtonBar]="true" [readonlyInput]="true" dateFormat="dd M yy" placeholder="Start – end date" appendTo="body" class="pf-range" />
            } @else if (mode() !== 'all') {
            <div class="pf-step">
                <button type="button" (click)="step(-1)" aria-label="Previous"><i class="pi pi-angle-left"></i></button>
                <span class="pf-label"><i class="pi pi-calendar"></i> {{ range().label }}</span>
                <button type="button" (click)="step(1)" [disabled]="!canGoNext()" aria-label="Next"><i class="pi pi-angle-right"></i></button>
            </div>
            } @else {
            <span class="pf-all"><i class="pi pi-infinity"></i> Every date</span>
            }
        </div>
    `,
    styles: `
        .pf { display: flex; flex-wrap: wrap; align-items: center; gap: 0.6rem; }
        .pf-modes { display: inline-flex; padding: 3px; border-radius: 999px; background: color-mix(in srgb, var(--p-primary-color, #10b981) 10%, transparent); }
        .pf-modes button { border: 0; background: transparent; padding: 0.4rem 0.9rem; border-radius: 999px; font-size: 0.82rem; font-weight: 600; color: var(--text-color-secondary); cursor: pointer; transition: background 0.15s, color 0.15s; }
        .pf-modes button:hover { color: var(--text-color); }
        .pf-modes button.on { background: var(--p-primary-color, #10b981); color: var(--p-primary-contrast-color, #fff); box-shadow: 0 1px 4px rgba(0, 0, 0, 0.12); }
        .pf-step { display: inline-flex; align-items: center; gap: 0.25rem; padding: 3px; border-radius: 999px; border: 1px solid var(--surface-border, #e2e8f0); background: var(--surface-card, #fff); }
        .pf-step button { width: 2rem; height: 2rem; border: 0; border-radius: 50%; background: transparent; color: var(--text-color); cursor: pointer; }
        .pf-step button:hover:not(:disabled) { background: var(--surface-hover, #f1f5f9); }
        .pf-step button:disabled { opacity: 0.35; cursor: default; }
        .pf-label { min-width: 9.5rem; text-align: center; font-size: 0.85rem; font-weight: 600; white-space: nowrap; }
        .pf-label i { margin-right: 0.35rem; color: var(--p-primary-color, #10b981); font-size: 0.8rem; }
        .pf-all { font-size: 0.85rem; font-weight: 600; color: var(--text-color-secondary); }
        .pf-all i { margin-right: 0.35rem; }
        @media (max-width: 575px) { .pf { width: 100%; } .pf-modes { width: 100%; justify-content: space-between; } .pf-modes button { flex: 1; padding: 0.4rem 0.2rem; } .pf-step { width: 100%; justify-content: space-between; } .pf-label { min-width: 0; flex: 1; } }
    `
})
export class PeriodFilter {
    private weeks = inject(WeekStartService);

    /** Which choices to offer (in this order). */
    modes = input<PeriodMode[]>(['daily', 'weekly', 'monthly', 'custom', 'all']);
    /** The choice shown first. */
    initial = input<PeriodMode>('monthly');
    /** Two-way: the chosen period. */
    range = model<PeriodRange>({ mode: 'monthly', from: null, to: null, label: '' });

    labels = MODE_LABEL;
    mode = signal<PeriodMode>('monthly');
    anchor = signal<Date>(startOfDay(new Date()));
    customRange = signal<Date[] | null>(null);
    private today = startOfDay(new Date());

    private computeRange = computed<PeriodRange>(() => {
        const mode = this.mode();
        const a = this.anchor();
        const fmt = (d: Date, year = true) => d.toLocaleDateString('en-GB', { day: '2-digit', month: 'short', ...(year ? { year: 'numeric' } : {}) });
        const bounds = (from: Date, last: Date, label: string): PeriodRange => ({ mode, from: from.getTime(), to: addDays(last, 1).getTime(), label });

        switch (mode) {
            case 'daily':
                return bounds(a, a, a.toDateString() === this.today.toDateString() ? 'Today' : fmt(a));
            case 'weekly': {
                const start = this.weeks.weekStart(a);
                const end = addDays(start, 6);
                return bounds(start, end, `${fmt(start, false)} – ${fmt(end)}`);
            }
            case 'monthly': {
                const first = new Date(a.getFullYear(), a.getMonth(), 1);
                const last = new Date(a.getFullYear(), a.getMonth() + 1, 0);
                return bounds(first, last, first.toLocaleDateString('en-GB', { month: 'long', year: 'numeric' }));
            }
            case 'custom': {
                const r = this.customRange();
                if (!r?.[0]) return { mode, from: null, to: null, label: 'Pick a start and end date' };
                const from = startOfDay(r[0]);
                const to = startOfDay(r[1] ?? r[0]);
                return bounds(from, to, from.getTime() === to.getTime() ? fmt(from) : `${fmt(from, false)} – ${fmt(to)}`);
            }
            default:
                return { mode, from: null, to: null, label: 'All time' };
        }
    });

    canGoNext = computed(() => {
        const r = this.computeRange();
        return !!r.to && r.to <= this.today.getTime();
    });

    constructor() {
        // Start on the requested mode (first allowed one when it isn't offered).
        effect(
            () => {
                const initial = this.initial();
                const allowed = this.modes();
                this.mode.set(allowed.includes(initial) ? initial : allowed[0]);
            },
            { allowSignalWrites: true }
        );
        effect(
            () => {
                const next = this.computeRange();
                const cur = this.range();
                if (cur.mode !== next.mode || cur.from !== next.from || cur.to !== next.to || cur.label !== next.label) this.range.set(next);
            },
            { allowSignalWrites: true }
        );
    }

    setMode(m: PeriodMode) {
        this.mode.set(m);
        if (m !== 'custom') this.anchor.set(this.today);
    }

    step(dir: 1 | -1) {
        const a = this.anchor();
        const m = this.mode();
        const next = m === 'daily' ? addDays(a, dir) : m === 'weekly' ? addDays(a, 7 * dir) : new Date(a.getFullYear(), a.getMonth() + dir, 1);
        this.anchor.set(next > this.today ? this.today : next);
    }
}
