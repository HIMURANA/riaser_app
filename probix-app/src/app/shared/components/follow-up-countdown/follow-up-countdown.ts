import { Component, DestroyRef, computed, inject, input, signal } from '@angular/core';

const DAY = 86_400_000;

/**
 * Live countdown to a follow-up schedule.
 *  - System-created schedules (made on assignment) count down to the deadline the whole time.
 *  - Schedules a seller created themselves only start counting down 1 day before they are due.
 * Renders nothing for completed schedules, or for a manual schedule that is still more than a day away.
 */
@Component({
    selector: 'app-follow-up-countdown',
    template: `
        @if (view(); as v) {
        <span class="fu-cd" [class.warn]="v.level === 'warn'" [class.late]="v.level === 'late'" [class.ok]="v.level === 'ok'">
            <i class="pi" [class.pi-stopwatch]="v.level !== 'late'" [class.pi-exclamation-triangle]="v.level === 'late'"></i>
            {{ v.text }}
        </span>
        }
    `,
    styles: `
        .fu-cd { display: inline-flex; align-items: center; gap: 0.35rem; font-size: 0.75rem; font-weight: 700; padding: 0.15rem 0.55rem; border-radius: 999px; font-variant-numeric: tabular-nums; }
        .fu-cd.ok { background: rgba(34, 197, 94, 0.14); color: #15803d; }
        .fu-cd.warn { background: rgba(245, 158, 11, 0.18); color: #b45309; }
        .fu-cd.late { background: rgba(239, 68, 68, 0.14); color: #b91c1c; }
    `
})
export class FollowUpCountdown {
    /** Schedule / deadline time, Unix ms. */
    dueAt = input.required<number | null | undefined>();
    /** True for schedules the system created when the lead was assigned. */
    auto = input(false);
    completed = input(false);

    private now = signal(Date.now());

    constructor() {
        const timer = setInterval(() => this.now.set(Date.now()), 1000);
        inject(DestroyRef).onDestroy(() => clearInterval(timer));
    }

    view = computed(() => {
        const due = this.dueAt();
        if (!due || this.completed()) return null;

        const remaining = due - this.now();
        if (remaining <= 0) return { level: 'late', text: `Overdue ${this.format(-remaining)}` };
        if (!this.auto() && remaining > DAY) return null;

        return { level: remaining <= 3_600_000 ? 'warn' : 'ok', text: `${this.auto() ? 'Deadline in' : 'Due in'} ${this.format(remaining)}` };
    });

    private format(ms: number): string {
        const s = Math.floor(ms / 1000);
        const d = Math.floor(s / 86400);
        const h = Math.floor((s % 86400) / 3600);
        const m = Math.floor((s % 3600) / 60);
        const sec = s % 60;
        if (d > 0) return `${d}d ${h}h ${m}m`;
        if (h > 0) return `${h}h ${m}m ${sec}s`;
        return `${m}m ${sec}s`;
    }
}
