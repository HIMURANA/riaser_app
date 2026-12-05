import { CommonModule } from '@angular/common';
import { Component, computed, inject, OnDestroy, OnInit, signal } from '@angular/core';
import { Router } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { SkeletonModule } from 'primeng/skeleton';
import { whatsappLink } from '@/recruitment/models/candidate.model';
import { ScheduleItem, stepTypeIcon } from '@/recruitment/models/hiring.model';
import { HiringService } from '@/recruitment/services/hiring.service';

type Tab = 'overdue' | 'today' | 'week';

const DAY_MS = 86_400_000;
const MAX_ROWS = 5;
const REFRESH_MS = 5 * 60_000;

/** Dashboard card: the tests and interviews coming up, with one-tap contact and a jump to the candidate. */
@Component({
    selector: 'app-upcoming-interviews-widget',
    standalone: true,
    imports: [CommonModule, ButtonModule, SkeletonModule],
    templateUrl: './upcoming-interviews-widget.html'
})
export class UpcomingInterviewsWidget implements OnInit, OnDestroy {
    private service = inject(HiringService);
    private router = inject(Router);

    stepTypeIcon = stepTypeIcon;
    whatsappLink = whatsappLink;
    maxRows = MAX_ROWS;

    items = signal<ScheduleItem[]>([]);
    loading = signal(true);
    error = signal<string | null>(null);
    private picked = signal<Tab | null>(null);
    private timer: ReturnType<typeof setInterval> | null = null;

    private startOfToday(): number {
        const d = new Date();
        d.setHours(0, 0, 0, 0);
        return d.getTime();
    }

    private bucket(item: ScheduleItem): Tab | 'later' {
        const today = this.startOfToday();
        if (item.scheduled_at < today) return 'overdue';
        if (item.scheduled_at < today + DAY_MS) return 'today';
        if (item.scheduled_at < today + 8 * DAY_MS) return 'week';
        return 'later';
    }

    counts = computed(() => {
        const all = this.items();
        const n = (b: Tab) => all.filter((i) => this.bucket(i) === b).length;
        return { overdue: n('overdue'), today: n('today'), week: n('week'), total: all.length };
    });

    /** The tab shown: the user's choice, otherwise the most useful one (today, then the week, then overdue). */
    activeTab = computed<Tab>(() => {
        const picked = this.picked();
        const c = this.counts();
        if (picked) return picked;
        if (c.today > 0) return 'today';
        if (c.week > 0) return 'week';
        if (c.overdue > 0) return 'overdue';
        return 'today';
    });

    tabs = computed(() => {
        const c = this.counts();
        return [
            { key: 'overdue' as Tab, label: 'Overdue', count: c.overdue, danger: true },
            { key: 'today' as Tab, label: 'Today', count: c.today, danger: false },
            { key: 'week' as Tab, label: 'Next 7 days', count: c.week, danger: false }
        ].filter((t) => t.key !== 'overdue' || t.count > 0);
    });

    inTab = computed(() => this.items().filter((i) => this.bucket(i) === this.activeTab()));
    visible = computed(() => this.inTab().slice(0, MAX_ROWS));
    hiddenCount = computed(() => Math.max(0, this.inTab().length - MAX_ROWS));

    /** The very next interview from now, highlighted so it can't be missed. */
    nextId = computed(() => {
        const now = Date.now();
        return this.items().find((i) => i.scheduled_at >= now)?.candidate_step_id ?? null;
    });

    /** For the empty state: when the next one is, if there is one. */
    nextAfterEmpty = computed(() => {
        const now = Date.now();
        const next = this.items().find((i) => i.scheduled_at >= now);
        return next ? { at: next.scheduled_at, name: next.candidate_name } : null;
    });

    ngOnInit(): void {
        this.load();
        this.timer = setInterval(() => this.load(true), REFRESH_MS);
    }

    ngOnDestroy(): void {
        if (this.timer) clearInterval(this.timer);
    }

    load(silent = false) {
        if (!silent) this.loading.set(true);
        this.service.getSchedule().subscribe({
            next: (res) => {
                if (res.success) {
                    this.items.set(res.data ?? []);
                    this.error.set(null);
                } else this.error.set(res.message || 'Could not load interviews');
                this.loading.set(false);
            },
            error: (err) => {
                this.error.set(err?.error?.message || 'Could not load interviews');
                this.loading.set(false);
            }
        });
    }

    pick(tab: Tab) {
        this.picked.set(tab);
    }

    isLink(value: string | null): boolean {
        return !!value && /^https?:\/\//i.test(value.trim());
    }

    /** "in 2 hours" / "3 days ago" — quicker to read than a clock time. */
    relative(ms: number): string {
        const diff = ms - Date.now();
        const abs = Math.abs(diff);
        const mins = Math.round(abs / 60_000);
        const hours = Math.round(abs / 3_600_000);
        const days = Math.round(abs / DAY_MS);
        const text = mins < 60 ? `${Math.max(mins, 1)} min` : hours < 24 ? `${hours} hour${hours === 1 ? '' : 's'}` : `${days} day${days === 1 ? '' : 's'}`;
        return diff >= 0 ? `in ${text}` : `${text} ago`;
    }

    /** Label for the date column: "Today", "Tomorrow" or "Tue 14 Oct". */
    dayLabel(ms: number): string {
        const today = this.startOfToday();
        if (ms >= today && ms < today + DAY_MS) return 'Today';
        if (ms >= today + DAY_MS && ms < today + 2 * DAY_MS) return 'Tomorrow';
        return new Date(ms).toLocaleDateString('en-GB', { weekday: 'short', day: 'numeric', month: 'short' });
    }

    open(item: ScheduleItem) {
        this.router.navigate(['/recruitment/candidates', item.candidate_id]);
    }

    viewAll() {
        this.router.navigate(['/recruitment/schedule']);
    }
}
