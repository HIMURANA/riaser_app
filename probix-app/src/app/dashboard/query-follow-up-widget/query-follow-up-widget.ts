import { Component, computed, inject, OnDestroy, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { httpResource } from '@angular/common/http';
import { ButtonModule } from 'primeng/button';
import { BadgeModule } from 'primeng/badge';
import { SelectModule } from 'primeng/select';
import { TooltipModule } from 'primeng/tooltip';
import { TextareaModule } from 'primeng/textarea';
import { DialogModule } from 'primeng/dialog';
import { Skeleton } from 'primeng/skeleton';
import { TagModule } from 'primeng/tag';
import { TimelineModule } from 'primeng/timeline';
import { MessageService } from 'primeng/api';
import { Subject, debounceTime, distinctUntilChanged, of, switchMap, takeUntil } from 'rxjs';
import { DatePickerModule } from 'primeng/datepicker';
import {
    AdQueryActivityLabels, AdQueryDetail, AdQueryStage, AdQueryStageOptions, AdQueryStatus
} from '@/lead-management/models/ad-query.model';
import { DepartmentEnum } from '@/shared/constants/util.constant';
import { AdQueryService } from '@/lead-management/services/ad-query.service';
import { ContentKeyEnum, PermissionEnum, AccessKeyEnum } from '@/core/models/permission.model';
import { MenuStore } from '@/store/user/menu.store';
import { UserRoleStore } from '@/store/user/user-role.store';
import { UsersStore } from '@/store/user/users.store';

@Component({
    selector: 'app-query-follow-up-widget',
    standalone: true,
    imports: [CommonModule, FormsModule, ButtonModule, BadgeModule, SelectModule, TooltipModule, TextareaModule, DialogModule, DatePickerModule, Skeleton, TagModule, TimelineModule],
    templateUrl: './query-follow-up-widget.html',
    styleUrl: './query-follow-up-widget.scss'
})
export class QueryFollowUpWidget implements OnInit, OnDestroy {
    private adQueryService = inject(AdQueryService);
    private messageService = inject(MessageService);
    menuStore = inject(MenuStore);
    userRoleStore = inject(UserRoleStore);
    usersStore = inject(UsersStore);

    contentKeyEnum = ContentKeyEnum;
    permissionEnum = PermissionEnum;

    currentDateTime = Date.now();
    private clock = setInterval(() => (this.currentDateTime = Date.now()), 60000);
    private destroy$ = new Subject<void>();
    private searchSubject = new Subject<string>();

    ngOnDestroy(): void {
        clearInterval(this.clock);
        this.destroy$.next();
        this.destroy$.complete();
    }

    ngOnInit(): void {
        this.searchSubject.pipe(debounceTime(350), distinctUntilChanged(), takeUntil(this.destroy$)).subscribe(() => this.loadPanel());
        this.loadPanel();
        this.adQueryService.assignees().subscribe({ next: (res) => this.people.set(res?.data ?? []), error: () => this.people.set([]) });
    }

    // ── State ─────────────────────────────────────────────────────────────────
    items = signal<any[]>([]);
    loading = signal(false);
    selectedQueue = signal<'new' | 'today' | 'overdue' | 'tomorrow' | 'all'>('today');
    searchText = signal('');
    selectedAssigneeId = signal<number | null>(null);

    // Schedule popup
    scheduleDialogVisible = signal(false);
    schedulingQuery = signal<any>(null);
    scheduleDateTime = signal<Date | null>(null);
    scheduleNote = signal('');
    isSaving = signal(false);

    // Full query detail popup (same information and actions as the queries inbox).
    queryDetailDialogVisible = signal(false);
    selectedQueryId = signal<number | null>(null);
    queryDetail = httpResource<{ success: boolean; data: AdQueryDetail }>(() =>
        this.selectedQueryId() ? this.adQueryService.detailUrl(this.selectedQueryId()!) : undefined
    );
    queryDetailData = computed(() => this.queryDetail.value()?.data);
    queryDetailAction: 'call' | 'junk' | 'convert' | 'assign' | 'schedule' | null = null;
    queryDetailText = '';
    queryDetailWhen: Date | null = null;
    queryDetailPersonId: number | null = null;
    queryDetailBusy = false;
    queryDetailSubmitted = false;
    queryDetailMinDate = new Date();
    statusEnum = AdQueryStatus;
    activityLabels = AdQueryActivityLabels;

    // Junk popup
    junkDialogVisible = signal(false);
    junkingQuery = signal<any>(null);
    junkReason = signal('');
    isJunking = signal(false);

    /** Everybody's follow-ups plus the agent filter; without it the panel shows only the user's own. */
    canSeeAll = computed(() => this.menuStore.hasPermission(ContentKeyEnum.AdQueryViewAll, PermissionEnum.Write));
    canWork = computed(() => this.menuStore.hasPermission(ContentKeyEnum.AdQuery, PermissionEnum.Write));
    canAssign = computed(() => this.menuStore.hasPermission(ContentKeyEnum.AdQueryAssign, PermissionEnum.Write));
    canExplore = computed(() => this.menuStore.hasPermission(ContentKeyEnum.AdCampaign, PermissionEnum.Read));
    canConvert = computed(() => this.menuStore.hasPermission(ContentKeyEnum.AdQueryConvert, PermissionEnum.Write));

    /** The number on every tab, counted by the server with the same query each tab lists (same as the lead panel). */
    tabCounts = signal<Record<'new' | 'overdue' | 'today' | 'tomorrow' | 'all', number>>({ new: 0, overdue: 0, today: 0, tomorrow: 0, all: 0 });

    /** Only the people who receive form queries (Customer Care and QC) — the same list and choices as the Form Queries page. */
    people = signal<{ id: number; name: string }[]>([]);
    assigneeOptions = computed(() => [
        { label: 'Everyone', value: 0 },
        { label: 'Not assigned', value: -1 },
        ...this.people().map((p) => ({ label: p.name, value: p.id }))
    ]);


    // ── Load ──────────────────────────────────────────────────────────────────
    loadPanel(refreshCounts = true): void {
        if (refreshCounts) this.loadCounts();
        this.loading.set(true);
        this.adQueryService
            .getFollowUpsPanel({
                queue: this.selectedQueue(),
                assigneeId: this.selectedAssigneeId(),
                search: this.searchText() || null
            })
            .subscribe({
                next: (res) => {
                    this.loading.set(false);
                    this.items.set(res?.data ?? []);
                },
                error: () => {
                    this.loading.set(false);
                    this.items.set([]);
                }
            });
    }

    /** Refreshes the tab numbers; they follow the agent / search filters but not the selected tab. */
    private loadCounts(): void {
        this.adQueryService.getFollowUpsPanelCounts({ assigneeId: this.selectedAssigneeId(), search: this.searchText() || null }).subscribe({
            next: (res) => {
                if (res?.data) this.tabCounts.set({ new: 0, overdue: 0, today: 0, tomorrow: 0, all: 0, ...res.data });
            },
            error: () => {} // keep the previous numbers; the list itself still loads
        });
    }

    onQueueChange(queue: 'new' | 'today' | 'overdue' | 'tomorrow' | 'all'): void {
        this.selectedQueue.set(queue);
        this.loadPanel(false); // the tab numbers don't depend on the selected tab
    }

    onSearchInput(value: string): void {
        this.searchText.set(value);
        this.searchSubject.next(value);
    }

    onAssigneeChange(): void {
        this.loadPanel();
    }

    openQuery(query: any): void {
        this.selectedQueryId.set(Number(query.id));
        this.queryDetailAction = null;
        this.queryDetailText = '';
        this.queryDetailWhen = null;
        this.queryDetailPersonId = null;
        this.queryDetailSubmitted = false;
        this.queryDetailMinDate = new Date();
        this.queryDetailDialogVisible.set(true);
    }

    closeQueryDetail(): void {
        this.queryDetailDialogVisible.set(false);
        this.selectedQueryId.set(null);
        this.queryDetailAction = null;
        this.loadPanel();
    }

    stage = (s?: AdQueryStage | null) => this.stageOptions.find(o => o.value === s);

    due(item: { dueAt?: number | null; isOverdue: boolean }): string {
        if (!item.dueAt) return '';
        const mins = Math.round(Math.abs(item.dueAt - Date.now()) / 60000);
        const span = mins < 60 ? `${mins} min` : mins < 1440 ? `${Math.round(mins / 60)} h` : `${Math.round(mins / 1440)} d`;
        return item.isOverdue ? `${span} overdue` : `in ${span}`;
    }

    whatsapp(phone?: string | null): string | null {
        if (!phone) return null;
        const digits = phone.replace(/\D/g, '');
        return digits ? `https://wa.me/${digits.startsWith('880') ? digits : '88' + digits}` : null;
    }

    prettyQuestion(q: string): string {
        const t = (q || '').replace(/[_-]+/g, ' ').replace(/\s+/g, ' ').replace(/\?+$/, '').trim();
        return t ? t.charAt(0).toUpperCase() + t.slice(1) : 'Answer';
    }

    prettyAnswer(a: string): string {
        return (a || '').replace(/_+/g, ' ').replace(/\s+/g, ' ').trim();
    }

    visibleAnswers(all: { question: string; answer: string }[] = []) {
        return all.filter(a => !/^(full[ _-]?name|name|phone([ _-]?number)?|mobile|email|e-?mail)$/i.test((a.question || '').trim()));
    }

    answerKind(a: string): 'phone' | 'email' | 'url' | 'long' | 'text' {
        const v = (a || '').trim();
        if (/^https?:\/\//i.test(v)) return 'url';
        if (/^\+?[0-9][0-9\s-]{7,}$/.test(v)) return 'phone';
        if (/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(v)) return 'email';
        return v.length > 60 ? 'long' : 'text';
    }

    startQueryDetailAction(action: 'call' | 'junk' | 'convert' | 'assign' | 'schedule'): void {
        this.queryDetailAction = action;
        this.queryDetailText = '';
        this.queryDetailWhen = null;
        this.queryDetailPersonId = action === 'assign' ? (this.queryDetailData()?.assignee?.id ?? null) : null;
        this.queryDetailSubmitted = false;
        this.queryDetailMinDate = new Date();
    }

    setQueryStage(stage: AdQueryStage): void {
        const q = this.queryDetailData();
        if (!q) return;
        this.queryDetailBusy = true;
        this.adQueryService.classify(q.id, stage, null).subscribe({
            next: () => { this.queryDetailBusy = false; this.queryDetail.reload(); this.loadPanel(); },
            error: (err) => { this.queryDetailBusy = false; this.messageService.add({ severity: 'error', summary: 'Error', detail: err?.error?.message ?? 'Could not update classification' }); }
        });
    }

    submitQueryDetailAction(): void {
        const q = this.queryDetailData();
        const action = this.queryDetailAction;
        if (!q || !action) return;
        this.queryDetailSubmitted = true;
        let request;
        switch (action) {
            case 'call':
                // The next follow-up is optional: a call with just a note still counts as the follow-up done.
                request = this.adQueryService.call(q.id, this.queryDetailText.trim() || null, this.queryDetailWhen?.getTime() ?? null);
                break;
            case 'schedule':
                if (!this.queryDetailWhen) return;
                request = this.adQueryService.schedule(q.id, this.queryDetailWhen.getTime(), this.queryDetailText.trim() || null);
                break;
            case 'junk':
                if (!this.queryDetailText.trim()) return;
                request = this.adQueryService.junk(q.id, this.queryDetailText.trim());
                break;
            case 'assign':
                if (!this.queryDetailPersonId) return;
                request = this.adQueryService.assign(q.id, this.queryDetailPersonId);
                break;
            case 'convert':
                if (!this.queryDetailPersonId) return;
                request = this.adQueryService.convert(q.id, this.queryDetailPersonId, this.queryDetailText.trim() || null);
                break;
        }
        this.queryDetailBusy = true;
        request.subscribe({
            next: () => {
                this.queryDetailBusy = false;
                this.queryDetailAction = null;
                this.messageService.add({ severity: 'success', summary: 'Saved', detail: action === 'convert' ? 'Lead created and handed to sales.' : 'Query updated.' });
                this.queryDetail.reload();
                this.loadPanel();
            },
            error: (err) => {
                this.queryDetailBusy = false;
                this.messageService.add({ severity: 'error', summary: 'Error', detail: err?.error?.message ?? 'Could not update query' });
            }
        });
    }

    reopenQuery(): void {
        const q = this.queryDetailData();
        if (!q) return;
        this.queryDetailBusy = true;
        this.adQueryService.reopen(q.id).subscribe({
            next: () => { this.queryDetailBusy = false; this.queryDetail.reload(); this.loadPanel(); },
            error: (err) => { this.queryDetailBusy = false; this.messageService.add({ severity: 'error', summary: 'Error', detail: err?.error?.message ?? 'Could not reopen query' }); }
        });
    }

    initials(name: string | null | undefined): string {
        const parts = (name || '').trim().split(/\s+/).filter(Boolean);
        return ((parts[0]?.[0] ?? '') + (parts.length > 1 ? parts[parts.length - 1][0] : '')).toUpperCase() || '?';
    }

    call(phone: string | null | undefined): void {
        if (phone) window.location.href = `tel:${phone}`;
    }

    // ── Schedule ──────────────────────────────────────────────────────────────
    openSchedule(query: any): void {
        this.schedulingQuery.set(query);
        this.scheduleDateTime.set(null);
        this.scheduleNote.set('');
        this.minNext = new Date();
        this.scheduleDialogVisible.set(true);
    }

    saveSchedule(): void {
        const query = this.schedulingQuery();
        const dt = this.scheduleDateTime();
        if (!query || !dt) return;
        this.isSaving.set(true);
        this.adQueryService.schedule(query.id, dt.getTime(), this.scheduleNote() || null).subscribe({
            next: (res) => {
                this.isSaving.set(false);
                if (res.success) {
                    this.messageService.add({ severity: 'success', summary: 'Scheduled', detail: 'Follow-up scheduled' });
                    this.scheduleDialogVisible.set(false);
                    this.loadPanel();
                } else {
                    this.messageService.add({ severity: 'error', summary: 'Error', detail: (res as any).message ?? 'Failed' });
                }
            },
            error: (err) => {
                this.isSaving.set(false);
                this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message ?? 'Something went wrong' });
            }
        });
    }

    // ── Call log ──────────────────────────────────────────────────────────────
    // A call is only logged together with the next step: either the next follow-up time, or handing it to sales as a lead.
    stageOptions = AdQueryStageOptions;
    callDialogVisible = signal(false);
    callQuery = signal<any>(null);
    callNote = signal('');
    callNext = signal<Date | null>(null);
    callStage = signal<AdQueryStage | null>(null);
    makeLead = signal(false);
    salesPersonId = signal<number | null>(null);
    callSubmitted = signal(false);
    isCallSaving = signal(false);
    minNext = new Date();

    salesPeople = computed(() =>
        this.usersStore
            .users()
            .filter((u: any) => u.user?.isActive !== false && u.roles?.some((r: any) => this.menuStore.roleInPool(r?.roleId, AccessKeyEnum.PoolSalesAdvisor)))
            .map((u: any) => ({ label: u.user.name, value: u.user.id }))
    );

    openCall(query: any): void {
        this.callQuery.set(query);
        this.callNote.set('');
        this.callNext.set(null);
        this.callStage.set(query.stage ?? null);
        this.makeLead.set(false);
        this.salesPersonId.set(null);
        this.callSubmitted.set(false);
        this.minNext = new Date();
        this.callDialogVisible.set(true);
    }

    /** Quick presets for the next follow-up time. */
    setScheduleIn(hours: number): void {
        this.scheduleDateTime.set(new Date(Date.now() + hours * 3_600_000));
    }

    setNextIn(hours: number): void {
        this.callNext.set(new Date(Date.now() + hours * 3_600_000));
    }

    saveCall(): void {
        const q = this.callQuery();
        if (!q) return;
        this.callSubmitted.set(true);
        const lead = this.makeLead();
        const next = this.callNext();
        if (lead && !this.salesPersonId()) return; // the next follow-up is optional; only handing to sales needs a person

        const note = this.callNote().trim() || null;
        const stage = this.callStage();
        this.isCallSaving.set(true);
        this.adQueryService
            .call(q.id, note, lead || !next ? null : next.getTime())
            .pipe(
                switchMap(() => (stage ? this.adQueryService.classify(q.id, stage, null) : of(null))),
                switchMap(() => (lead ? this.adQueryService.convert(q.id, this.salesPersonId()!, note) : of(null)))
            )
            .subscribe({
                next: () => {
                    this.isCallSaving.set(false);
                    this.callDialogVisible.set(false);
                    this.messageService.add({ severity: 'success', summary: lead ? 'Lead created' : 'Call logged', detail: lead ? 'Handed to the sales person.' : next ? 'Next follow-up is set.' : 'Note saved. No follow-up scheduled.' });
                    this.loadPanel();
                },
                error: (err) => {
                    this.isCallSaving.set(false);
                    this.messageService.add({ severity: 'error', summary: 'Error', detail: err?.error?.message ?? err?.error?.error ?? 'Something went wrong' });
                    this.loadPanel();
                }
            });
    }

    // ── Junk ──────────────────────────────────────────────────────────────────
    openJunk(query: any): void {
        this.junkingQuery.set(query);
        this.junkReason.set('');
        this.junkDialogVisible.set(true);
    }

    saveJunk(): void {
        const query = this.junkingQuery();
        if (!query || !this.junkReason()) return;
        this.isJunking.set(true);
        this.adQueryService.junk(query.id, this.junkReason()).subscribe({
            next: (res) => {
                this.isJunking.set(false);
                if (res.success) {
                    this.messageService.add({ severity: 'success', summary: 'Junked', detail: 'Query moved to junk' });
                    this.junkDialogVisible.set(false);
                    this.loadPanel();
                } else {
                    this.messageService.add({ severity: 'error', summary: 'Error', detail: (res as any).message ?? 'Failed' });
                }
            },
            error: (err) => {
                this.isJunking.set(false);
                this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message ?? 'Something went wrong' });
            }
        });
    }
}
