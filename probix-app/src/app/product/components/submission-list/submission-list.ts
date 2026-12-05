import { CommonModule } from '@angular/common';
import { Component, computed, inject, OnDestroy, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { DatePickerModule } from 'primeng/datepicker';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { InputTextModule } from 'primeng/inputtext';
import { ProgressBarModule } from 'primeng/progressbar';
import { SelectModule } from 'primeng/select';
import { SkeletonModule } from 'primeng/skeleton';
import { TableLazyLoadEvent, TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { TooltipModule } from 'primeng/tooltip';
import { Subject, debounceTime } from 'rxjs';

import { ContentKeyEnum, PermissionEnum, AccessKeyEnum } from '@/core/models/permission.model';
import { BdtAmountPipe } from '@/shared/pipes/bdt-amount.pipe';
import { MenuStore } from '@/store/user/menu.store';
import { UsersStore } from '@/store/user/users.store';
import { SubmissionService } from '../../services/submission.service';
import { SubmissionDetail } from '../submission-detail/submission-detail';
import { PropertySubmission, SUBMISSION_LEVELS, SUBMISSION_STATUSES, SubmissionLevel, SubmissionStatus, levelLabel, levelSeverity, nextAction, statusLabel, statusSeverity } from '../../models/submission.model';

const UNASSIGNED = -1;

/** Inbox of unverified property submissions that arrived from the public website. */
@Component({
    selector: 'app-submission-list',
    imports: [CommonModule, FormsModule, ButtonModule, DatePickerModule, IconFieldModule, InputIconModule, InputTextModule, ProgressBarModule, SelectModule, SkeletonModule, TableModule, TagModule, ToastModule, ToggleSwitchModule, TooltipModule, BdtAmountPipe, SubmissionDetail],
    providers: [MessageService],
    templateUrl: './submission-list.html'
})
export class SubmissionList implements OnInit, OnDestroy {
    private service = inject(SubmissionService);
    private route = inject(ActivatedRoute);
    private router = inject(Router);
    private messages = inject(MessageService);
    usersStore = inject(UsersStore);
    menuStore = inject(MenuStore);

    contentKeyEnum = ContentKeyEnum;
    permissionEnum = PermissionEnum;
    statusLabel = statusLabel;
    statusSeverity = statusSeverity;
    levelLabel = levelLabel;
    levelSeverity = levelSeverity;
    nextAction = nextAction;
    statusOptions = SUBMISSION_STATUSES;
    levelOptions = SUBMISSION_LEVELS;

    items = signal<PropertySubmission[]>([]);
    total = signal(0);
    statusCounts = signal<Partial<Record<SubmissionStatus, number>>>({});
    loading = signal(true);
    loadFailed = signal(false);

    first = signal(0);
    rows = signal(20);
    sortField = signal('created');
    sortDir = signal<'asc' | 'desc'>('desc');

    search = signal('');
    status = signal<SubmissionStatus | null>(null);
    level = signal<SubmissionLevel | null>(null);
    agent = signal<number | null>(null);
    duplicatesOnly = signal(false);
    dateRange = signal<Date[] | null>(null);

    openId = signal<number | null>(null);

    private search$ = new Subject<void>();
    private requestSeq = 0;

    /** Active employees who can take a submission: the data-collection team first, otherwise everyone active. */
    agentOptions = computed(() => {
        const users = this.usersStore.users().filter((u) => u.user?.isActive !== false);
        const team = users.filter((u) => u.roles?.some((r) => this.menuStore.roleInPool(r.roleId, AccessKeyEnum.PoolProductTeam)));
        return (team.length ? team : users).map((u) => ({ id: u.user.id as number, label: u.user.name as string })).sort((a, b) => a.label.localeCompare(b.label));
    });
    agentFilterOptions = computed(() => [{ id: UNASSIGNED, label: 'Unassigned' }, ...this.agentOptions()]);

    tiles = computed(() => {
        const c = this.statusCounts();
        const all = Object.values(c).reduce((a, b) => a + (b ?? 0), 0);
        const t = (key: SubmissionStatus | null, label: string, count: number, icon: string, tone: string) => ({ key, label, count, icon, tone });
        return [
            t(null, 'All', all, 'pi pi-inbox', 'text-primary'),
            t('New', 'New', c.New ?? 0, 'pi pi-bell', 'text-sky-500'),
            t('Contacted', 'Contacted', (c.Contacted ?? 0) + (c.InformationCollection ?? 0), 'pi pi-phone', 'text-amber-500'),
            t('Qualified', 'Qualified', c.Qualified ?? 0, 'pi pi-check-circle', 'text-emerald-500'),
            t('Converted', 'Converted', c.Converted ?? 0, 'pi pi-check-square', 'text-violet-500')
        ];
    });

    filterCount = computed(() => [this.status(), this.level(), this.agent(), this.duplicatesOnly() || null, this.dateRange()?.[0]].filter((v) => v !== null && v !== undefined).length);

    constructor() {
        this.usersStore.load();
        // Debounced re-query for the free-text search.
        this.search$.pipe(debounceTime(350)).subscribe(() => this.reload(true));
    }

    ngOnInit(): void {
        // The table's first lazy event performs the initial load. ?open=ID (from the "assigned to you" notification) opens that submission.
        const open = Number(this.route.snapshot.queryParamMap.get('open'));
        if (open) this.openId.set(open);
    }

    ngOnDestroy(): void {
        this.search$.complete();
    }

    onSearch(v: string) {
        this.search.set(v);
        this.search$.next();
    }

    onLazy(e: TableLazyLoadEvent) {
        this.first.set(e.first ?? 0);
        this.rows.set(e.rows ?? 20);
        if (e.sortField && typeof e.sortField === 'string') {
            this.sortField.set(e.sortField);
            this.sortDir.set(e.sortOrder === 1 ? 'asc' : 'desc');
        }
        this.load();
    }

    /** Any filter change goes back to the first page. */
    reload(resetPage = true) {
        if (resetPage) this.first.set(0);
        this.load();
    }

    setStatus(s: SubmissionStatus | null) {
        this.status.set(s);
        this.reload();
    }

    clearFilters() {
        this.search.set('');
        this.status.set(null);
        this.level.set(null);
        this.agent.set(null);
        this.duplicatesOnly.set(false);
        this.dateRange.set(null);
        this.reload();
    }

    load() {
        const seq = ++this.requestSeq;
        this.loading.set(true);
        this.loadFailed.set(false);
        const range = this.dateRange();
        const agent = this.agent();
        const from = range?.[0] ? new Date(range[0].getFullYear(), range[0].getMonth(), range[0].getDate()).getTime() : null;
        const endDay = range?.[1] ?? range?.[0];
        const to = endDay ? new Date(endDay.getFullYear(), endDay.getMonth(), endDay.getDate(), 23, 59, 59, 999).getTime() : null;

        this.service
            .list({
                search: this.search(),
                status: this.status(),
                level: this.level(),
                assigned_to: agent != null && agent !== UNASSIGNED ? agent : null,
                unassigned: agent === UNASSIGNED,
                duplicates: this.duplicatesOnly(),
                from,
                to,
                sort: this.sortField(),
                dir: this.sortDir(),
                page: Math.floor(this.first() / this.rows()) + 1,
                page_size: this.rows()
            })
            .subscribe({
                next: (res) => {
                    if (seq !== this.requestSeq) return; // a newer request superseded this one
                    if (res.success && res.data) {
                        this.items.set(res.data.items);
                        this.total.set(res.data.total);
                        this.statusCounts.set(res.data.status_counts ?? {});
                    } else {
                        this.loadFailed.set(true);
                        this.toast('error', res.message || 'Could not load submissions');
                    }
                    this.loading.set(false);
                },
                error: (err) => {
                    if (seq !== this.requestSeq) return;
                    this.loadFailed.set(true);
                    this.loading.set(false);
                    this.toast('error', err?.status === 403 ? "You don't have permission to view public submissions." : err?.error?.message || 'Could not load submissions');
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

    onChanged() {
        this.load();
    }

    levelTone(score: number) {
        return score >= 85 ? 'success' : score >= 60 ? 'success' : score >= 30 ? 'warn' : 'danger';
    }

    private toast(severity: 'success' | 'error', detail: string) {
        this.messages.add({ severity, summary: severity === 'error' ? 'Error' : 'Done', detail });
    }
}
