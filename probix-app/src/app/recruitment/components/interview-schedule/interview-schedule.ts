import { CommonModule } from '@angular/common';
import { Clipboard } from '@angular/cdk/clipboard';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { SkeletonModule } from 'primeng/skeleton';
import { ToastModule } from 'primeng/toast';
import { whatsappLink } from '../../models/candidate.model';
import { STEP_TYPE_OPTIONS, ScheduleItem, stepTypeIcon } from '../../models/hiring.model';
import { HiringService } from '../../services/hiring.service';

type WhenFilter = 'all' | 'overdue' | 'today' | 'upcoming';

interface Group {
    key: string;
    title: string;
    hint: string | null;
    tone: 'overdue' | 'today' | 'later';
    items: ScheduleItem[];
}

const HELP_KEY = 'probix.interview-schedule.help-hidden';
const DAY_MS = 86_400_000;

/** Everything scheduled and still waiting for a result: overdue, today, then upcoming days. */
@Component({
    selector: 'app-interview-schedule',
    imports: [CommonModule, FormsModule, ButtonModule, IconFieldModule, InputIconModule, InputTextModule, SelectModule, SkeletonModule, ToastModule],
    providers: [MessageService],
    templateUrl: './interview-schedule.html'
})
export class InterviewSchedule implements OnInit {
    private service = inject(HiringService);
    private router = inject(Router);
    private clipboard = inject(Clipboard);
    private messageService = inject(MessageService);

    stepTypeIcon = stepTypeIcon;
    whatsappLink = whatsappLink;
    typeOptions = [{ label: 'All types', value: null as string | null }, ...STEP_TYPE_OPTIONS.map((o) => ({ label: o.label, value: o.value as string | null }))];

    items = signal<ScheduleItem[]>([]);
    loading = signal(true);
    error = signal<string | null>(null);
    search = signal('');
    whenFilter = signal<WhenFilter>('all');
    typeFilter = signal<string | null>(null);
    circularFilter = signal<string | null>(null);
    helpHidden = signal(this.readHelpHidden());

    private startOfToday = () => {
        const d = new Date();
        d.setHours(0, 0, 0, 0);
        return d.getTime();
    };

    circularOptions = computed(() => {
        const seen = new Map<string, string>();
        for (const i of this.items()) if (i.job_circular_code) seen.set(i.job_circular_code, `${i.job_circular_code} · ${i.job_circular_title}`);
        return [{ label: 'All circulars', value: null as string | null }, ...[...seen.entries()].map(([value, label]) => ({ label, value: value as string | null }))];
    });

    private bucket(item: ScheduleItem): 'overdue' | 'today' | 'upcoming' {
        const today = this.startOfToday();
        if (item.scheduled_at < today) return 'overdue';
        if (item.scheduled_at < today + DAY_MS) return 'today';
        return 'upcoming';
    }

    tiles = computed(() => {
        const all = this.items();
        const count = (b: 'overdue' | 'today' | 'upcoming') => all.filter((i) => this.bucket(i) === b).length;
        return [
            { key: 'all' as WhenFilter, label: 'All scheduled', hint: 'Waiting for a result', count: all.length, icon: 'pi pi-calendar', tone: 'text-primary' },
            { key: 'overdue' as WhenFilter, label: 'Overdue', hint: 'Record the result', count: count('overdue'), icon: 'pi pi-exclamation-circle', tone: 'text-red-500' },
            { key: 'today' as WhenFilter, label: 'Today', hint: 'Happening today', count: count('today'), icon: 'pi pi-clock', tone: 'text-amber-500' },
            { key: 'upcoming' as WhenFilter, label: 'Upcoming', hint: 'Coming days', count: count('upcoming'), icon: 'pi pi-forward', tone: 'text-sky-500' }
        ];
    });

    filtered = computed(() => {
        const term = this.search().trim().toLowerCase();
        const when = this.whenFilter();
        const type = this.typeFilter();
        const circular = this.circularFilter();
        return this.items().filter((i) => {
            if (when !== 'all' && this.bucket(i) !== when) return false;
            if (type && i.step_type !== type) return false;
            if (circular && i.job_circular_code !== circular) return false;
            if (!term) return true;
            return [i.candidate_name, i.step_name, i.job_circular_code, i.job_circular_title, i.interviewer, i.venue].some((v) => (v ?? '').toLowerCase().includes(term));
        });
    });

    groups = computed<Group[]>(() => {
        const today = this.startOfToday();
        const overdue: ScheduleItem[] = [];
        const todayItems: ScheduleItem[] = [];
        const days = new Map<string, { title: string; items: ScheduleItem[] }>();

        for (const item of this.filtered()) {
            const b = this.bucket(item);
            if (b === 'overdue') overdue.push(item);
            else if (b === 'today') todayItems.push(item);
            else {
                const d = new Date(item.scheduled_at);
                const key = `${d.getFullYear()}-${d.getMonth()}-${d.getDate()}`;
                const tomorrow = item.scheduled_at < today + 2 * DAY_MS;
                const title = tomorrow ? 'Tomorrow' : d.toLocaleDateString('en-GB', { weekday: 'long', day: 'numeric', month: 'long' });
                if (!days.has(key)) days.set(key, { title, items: [] });
                days.get(key)!.items.push(item);
            }
        }

        const result: Group[] = [];
        if (overdue.length) result.push({ key: 'overdue', title: 'Overdue', hint: 'The date has passed. Open the candidate and record the result.', tone: 'overdue', items: overdue });
        if (todayItems.length) result.push({ key: 'today', title: 'Today', hint: null, tone: 'today', items: todayItems });
        for (const [key, v] of days) result.push({ key, title: v.title, hint: null, tone: 'later', items: v.items });
        return result;
    });

    hasFilters = computed(() => !!this.search().trim() || this.whenFilter() !== 'all' || !!this.typeFilter() || !!this.circularFilter());

    ngOnInit(): void {
        this.load();
    }

    load() {
        this.loading.set(true);
        this.error.set(null);
        this.service.getSchedule().subscribe({
            next: (res) => {
                if (res.success) this.items.set(res.data ?? []);
                else this.error.set(res.message || 'Could not load the schedule');
                this.loading.set(false);
            },
            error: (err) => {
                this.error.set(err?.error?.message || 'Could not load the schedule');
                this.loading.set(false);
            }
        });
    }

    clearFilters() {
        this.search.set('');
        this.whenFilter.set('all');
        this.typeFilter.set(null);
        this.circularFilter.set(null);
    }

    goCandidates() {
        this.router.navigate(['/recruitment/candidates']);
    }

    open(item: ScheduleItem) {
        this.router.navigate(['/recruitment/candidates', item.candidate_id]);
    }

    isLink(value: string | null): boolean {
        return !!value && /^https?:\/\//i.test(value.trim());
    }

    copy(text: string, what: string) {
        const ok = this.clipboard.copy(text);
        this.messageService.add({ severity: ok ? 'success' : 'error', summary: ok ? 'Copied' : 'Error', detail: ok ? `${what} copied` : 'Copy failed', life: 2500 });
    }

    /** "in 3 hours", "yesterday", "2 days ago" — easier to scan than a bare date. */
    relative(ms: number): string {
        const diff = ms - Date.now();
        const abs = Math.abs(diff);
        const mins = Math.round(abs / 60_000);
        const hours = Math.round(abs / 3_600_000);
        const days = Math.round(abs / DAY_MS);
        const text = mins < 60 ? `${Math.max(mins, 1)} min` : hours < 24 ? `${hours} hour${hours === 1 ? '' : 's'}` : `${days} day${days === 1 ? '' : 's'}`;
        return diff >= 0 ? `in ${text}` : `${text} ago`;
    }

    hideHelp() {
        this.helpHidden.set(true);
        try {
            localStorage.setItem(HELP_KEY, '1');
        } catch {
            /* storage unavailable: the hint simply comes back next visit */
        }
    }

    showHelp() {
        this.helpHidden.set(false);
        try {
            localStorage.removeItem(HELP_KEY);
        } catch {
            /* ignore */
        }
    }

    private readHelpHidden(): boolean {
        try {
            return localStorage.getItem(HELP_KEY) === '1';
        } catch {
            return false;
        }
    }
}
