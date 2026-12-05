import { CommonModule } from '@angular/common';
import { Component, computed, inject, OnDestroy, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { InputTextModule } from 'primeng/inputtext';
import { PaginatorModule, PaginatorState } from 'primeng/paginator';
import { ProgressBarModule } from 'primeng/progressbar';
import { SelectModule } from 'primeng/select';
import { SkeletonModule } from 'primeng/skeleton';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { Subject, debounceTime } from 'rxjs';

import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { BdtAmountPipe } from '@/shared/pipes/bdt-amount.pipe';
import { MenuStore } from '@/store/user/menu.store';
import { FollowUpCounts, FollowUpView, PersonOption, PropertySubmission, sourceLabel, statusLabel, statusSeverity } from '../../models/submission.model';
import { SubmissionService } from '../../services/submission.service';
import { SubmissionDetail } from '../submission-detail/submission-detail';

const ALL_PEOPLE = 0;

/**
 * Call-center panel for owners who submitted a property on the website. New submissions are assigned automatically;
 * the caller phones the owner, logs the call with the next call time, and either sends a genuine owner to a product
 * person for onboarding or rejects the submission.
 */
@Component({
    selector: 'app-submission-follow-up',
    imports: [CommonModule, FormsModule, ButtonModule, IconFieldModule, InputIconModule, InputTextModule, PaginatorModule, ProgressBarModule, SelectModule, SkeletonModule, TagModule, ToastModule, ToggleSwitchModule, BdtAmountPipe, SubmissionDetail],
    providers: [MessageService],
    templateUrl: './submission-follow-up.html'
})
export class SubmissionFollowUp implements OnInit, OnDestroy {
    private service = inject(SubmissionService);
    private route = inject(ActivatedRoute);
    private router = inject(Router);
    private messages = inject(MessageService);
    menuStore = inject(MenuStore);

    sourceLabel = sourceLabel;
    sourceOptions = [
        { id: '', name: 'Any source' },
        { id: 'Website', name: 'Website' },
        { id: 'MetaAd', name: 'Facebook ads' }
    ];
    source = signal('');
    statusLabel = statusLabel;
    statusSeverity = statusSeverity;

    /** Everybody's queue (not only mine) — controlled by the "see all" permission. */
    canSeeAll = computed(() => this.menuStore.hasPermission(ContentKeyEnum.SubmissionFollowUpViewAll, PermissionEnum.Write));

    view = signal<FollowUpView>('open');
    search = signal('');
    mine = signal(false);
    person = signal<number>(ALL_PEOPLE);
    page = signal(1);
    pageSize = signal(20);

    items = signal<PropertySubmission[]>([]);
    total = signal(0);
    counts = signal<FollowUpCounts>({ new: 0, today: 0, overdue: 0, scheduled: 0, qualified: 0, open: 0 });
    loading = signal(true);
    loadFailed = signal(false);
    people = signal<PersonOption[]>([]);
    openId = signal<number | null>(null);

    personOptions = computed(() => [{ id: ALL_PEOPLE, name: 'Everyone' }, { id: -1, name: 'Unassigned' }, ...this.people()]);

    tiles = computed(() => {
        const c = this.counts();
        const t = (key: FollowUpView, label: string, count: number, icon: string, tone: string, hint: string) => ({ key, label, count, icon, tone, hint });
        return [
            t('overdue', 'Overdue', c.overdue, 'pi pi-exclamation-circle', 'text-red-500', 'Call-back time has passed'),
            t('today', 'Due today', c.today, 'pi pi-clock', 'text-amber-500', 'Calls promised for today'),
            t('new', 'New', c.new, 'pi pi-bell', 'text-sky-500', 'Never called yet'),
            t('scheduled', 'Scheduled', c.scheduled, 'pi pi-calendar', 'text-violet-500', 'Call-back set for later'),
            t('qualified', 'Waiting for onboarding', c.qualified, 'pi pi-send', 'text-emerald-500', 'Owner confirmed, not yet added as a property'),
            t('open', 'All open', c.open, 'pi pi-inbox', 'text-primary', 'Everything still being followed up')
        ];
    });

    private search$ = new Subject<void>();
    private seq = 0;

    constructor() {
        this.search$.pipe(debounceTime(350)).subscribe(() => this.reload());
    }

    ngOnInit(): void {
        const view = this.route.snapshot.queryParamMap.get('view') as FollowUpView | null;
        if (view && ['open', 'new', 'today', 'overdue', 'scheduled', 'qualified', 'all'].includes(view)) this.view.set(view);
        // ?open=ID comes from the "new owner submission" / "overdue" notification links.
        const open = Number(this.route.snapshot.queryParamMap.get('open'));
        if (open) this.openId.set(open);
        if (this.canSeeAll()) this.service.callCenterPeople().subscribe({ next: (r) => this.people.set(r.data ?? []), error: () => this.people.set([]) });
        this.load();
    }

    ngOnDestroy(): void {
        this.search$.complete();
    }

    onSearch(v: string) {
        this.search.set(v);
        this.search$.next();
    }

    setView(v: FollowUpView) {
        this.view.set(v);
        this.reload();
    }

    reload() {
        this.page.set(1);
        this.load();
    }

    onPage(e: PaginatorState) {
        this.pageSize.set(e.rows ?? 20);
        this.page.set((e.page ?? 0) + 1);
        this.load();
    }

    load() {
        const seq = ++this.seq;
        this.loading.set(true);
        this.loadFailed.set(false);
        this.service
            .followUps({ view: this.view(), mine: this.mine(), search: this.search(), assigned_to: this.person() || null, source: this.source() || null, page: this.page(), page_size: this.pageSize() })
            .subscribe({
                next: (res) => {
                    if (seq !== this.seq) return;
                    if (res.success && res.data) {
                        this.items.set(res.data.items);
                        this.total.set(res.data.total);
                        this.counts.set(res.data.counts);
                    } else {
                        this.loadFailed.set(true);
                        this.toast(res.message || 'Could not load the follow-ups');
                    }
                    this.loading.set(false);
                },
                error: (err) => {
                    if (seq !== this.seq) return;
                    this.loadFailed.set(true);
                    this.loading.set(false);
                    this.toast(err?.status === 403 ? "You don't have permission to view owner follow-ups." : err?.error?.message || 'Could not load the follow-ups');
                }
            });
    }

    open(s: PropertySubmission) {
        this.openId.set(s.id);
    }

    closeDrawer() {
        this.openId.set(null);
        if (this.route.snapshot.queryParamMap.has('open')) this.router.navigate([], { relativeTo: this.route, queryParams: { open: null }, queryParamsHandling: 'merge', replaceUrl: true });
    }

    /** International form for tel: / WhatsApp links: 01712345678 -> +8801712345678 / 8801712345678. */
    tel(phone: string) {
        const d = (phone || '').replace(/\D/g, '');
        return d.startsWith('880') ? '+' + d : '+88' + d;
    }

    whatsapp(s: PropertySubmission) {
        const d = (s.whatsapp || s.phone || '').replace(/\D/g, '');
        return d ? `https://wa.me/${d.startsWith('880') ? d : '88' + d}` : null;
    }

    /** "in 3 h", "2 days overdue" — a call-back time a caller can act on at a glance. */
    due(s: PropertySubmission): { text: string; tone: 'danger' | 'warn' | 'muted' } {
        if (!s.next_action_at) return { text: s.status === 'New' ? 'Call now — never contacted' : 'No call-back set', tone: s.status === 'New' ? 'warn' : 'muted' };
        const diff = s.next_action_at - Date.now();
        const abs = Math.abs(diff);
        const mins = Math.round(abs / 60000);
        const text = mins < 60 ? `${mins} min` : mins < 60 * 24 ? `${Math.round(mins / 60)} h` : `${Math.round(mins / 1440)} d`;
        return diff < 0 ? { text: `${text} overdue`, tone: 'danger' } : { text: `in ${text}`, tone: diff < 3600000 ? 'warn' : 'muted' };
    }

    private toast(detail: string) {
        this.messages.add({ severity: 'error', summary: 'Error', detail });
    }
}
