import { Component, computed, DestroyRef, effect, inject, OnDestroy, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { httpResource } from '@angular/common/http';
import { catchError, map, of, switchMap } from 'rxjs';
import { VoiceRecorder } from '@/shared/components/voice-recorder/voice-recorder';
import { ActivatedRoute, Router } from '@angular/router';
import { MessageService } from 'primeng/api';
import { DialogService, DynamicDialogModule } from 'primeng/dynamicdialog';
import { ButtonModule } from 'primeng/button';
import { DatePickerModule } from 'primeng/datepicker';
import { SelectButton } from 'primeng/selectbutton';
import { DialogModule } from 'primeng/dialog';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { InputTextModule } from 'primeng/inputtext';
import { MessageModule } from 'primeng/message';
import { PaginatorModule } from 'primeng/paginator';
import { Select } from 'primeng/select';
import { Skeleton } from 'primeng/skeleton';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { TextareaModule } from 'primeng/textarea';
import { TimelineModule } from 'primeng/timeline';
import { TooltipModule } from 'primeng/tooltip';

import { ApiResponse } from '@/store/master/master.interface';
import { MenuStore } from '@/store/user/menu.store';
import { UsersStore } from '@/store/user/users.store';
import { ContentKeyEnum, PermissionEnum, AccessKeyEnum } from '@/core/models/permission.model';
import { DepartmentEnum } from '@/shared/constants/util.constant';
import {
    AdQueryActivityLabels, AdQueryDetail, AdQueryListItem, AdQueryPage, AdQueryRelated, AdQueryStage, AdQueryStageOptions, AdQueryStatus, AdQueryUserRef
} from '../../models/ad-query.model';
import { AdQueryService } from '../../services/ad-query.service';
import { AdCampaignService } from '@/media/services/ad-campaign.service';
import { AdCampaignListItem } from '@/media/models/campaign.model';
import { CampaignPerformance } from '@/media/components/campaign-performance/campaign-performance';

type View = 'open' | 'overdue' | 'converted' | 'junk' | 'duplicate' | 'repeat';
type Period = 'today' | 'week' | 'month' | 'custom' | 'all';
type Action = 'call' | 'junk' | 'convert' | 'assign' | 'schedule' | 'duplicate';

function errorText(err: any): string {
    return err?.error?.message || err?.error?.error || err?.message || 'Something went wrong.';
}

/**
 * Call-center inbox of Facebook lead-form queries. Each one has an office-time deadline (Settings); the caller logs calls,
 * marks it junk or normal / prospect / high-prospect, and converts the promising ones into a lead for a sales person.
 */
@Component({
    selector: 'app-ad-query-list',
    imports: [
        VoiceRecorder,
        CommonModule, FormsModule, ButtonModule, DatePickerModule, DialogModule, IconFieldModule, InputIconModule, InputTextModule,
        DynamicDialogModule, MessageModule, PaginatorModule, Select, SelectButton, Skeleton, TableModule, TagModule, TextareaModule, TimelineModule, TooltipModule
    ],
    providers: [DialogService],
    templateUrl: './ad-query-list.html'
})
export class AdQueryList implements OnInit, OnDestroy {
    private service = inject(AdQueryService);
    private campaignService = inject(AdCampaignService);
    private messageService = inject(MessageService);
    private dialogService = inject(DialogService);
    private route = inject(ActivatedRoute);
    private router = inject(Router);
    private destroyRef = inject(DestroyRef);
    menuStore = inject(MenuStore);
    usersStore = inject(UsersStore);

    statusEnum = AdQueryStatus;
    stageEnum = AdQueryStage;
    stageOptions = AdQueryStageOptions;
    activityLabels = AdQueryActivityLabels;

    canWork = computed(() => this.menuStore.hasPermission(ContentKeyEnum.AdQuery, PermissionEnum.Write));
    canAssign = computed(() => this.menuStore.hasPermission(ContentKeyEnum.AdQueryAssign, PermissionEnum.Write));
    /** Only people who run the ads (SEO, ad_campaign) can open the campaign a query came from. */
    canExplore = computed(() => this.menuStore.hasPermission(ContentKeyEnum.AdCampaign, PermissionEnum.Read));
    canConvert = computed(() => this.menuStore.hasPermission(ContentKeyEnum.AdQueryConvert, PermissionEnum.Write));

    /** SEO and QC pick whose queries to look at; SEO also narrows to one live ad. */
    canFilterPerson = computed(() => this.canAssign());
    canFilterCampaign = computed(() => this.canExplore());

    view = signal<View>('open');
    mine = signal(false);

    // Period: today by default; the overdue tile ignores it on the server.
    periodOptions = [
        { label: 'Today', value: 'today' as Period },
        { label: 'Last 7 days', value: 'week' as Period },
        { label: 'Last 30 days', value: 'month' as Period },
        { label: 'Custom', value: 'custom' as Period },
        { label: 'All time', value: 'all' as Period }
    ];
    period = signal<Period>('today');
    customRange = signal<Date[] | null>(null);
    assigneeFilter = signal<number | null>(null);
    campaignFilter = signal<number | null>(null);
    sourceFilter = signal<number | null>(null);
    sourceOptions = [{ id: 0, name: 'All sources' }, { id: 1, name: 'Facebook ads' }, { id: 2, name: 'Website enquiries' }];

    /** [from, to) in Unix ms for the chosen period, or nulls for all time. */
    private range = computed<{ from: number | null; to: number | null }>(() => {
        const startOfDay = (d: Date) => new Date(d.getFullYear(), d.getMonth(), d.getDate()).getTime();
        const day = 86_400_000;
        const today = startOfDay(new Date());
        switch (this.period()) {
            case 'today': return { from: today, to: today + day };
            case 'week': return { from: today - 6 * day, to: today + day };
            case 'month': return { from: today - 29 * day, to: today + day };
            case 'custom': {
                const [a, b] = this.customRange() ?? [];
                if (!a) return { from: null, to: null };
                return { from: startOfDay(a), to: startOfDay(b ?? a) + day };
            }
            default: return { from: null, to: null };
        }
    });
    periodLabel = computed(() => {
        const p = this.period();
        if (p === 'custom' && !this.customRange()?.[0]) return 'Pick a start and end date';
        return { today: 'Received today', week: 'Received in the last 7 days', month: 'Received in the last 30 days', custom: 'Received in the chosen dates', all: 'Every query, any date' }[p];
    });

    private people = httpResource<ApiResponse<AdQueryUserRef[]>>(() => this.canFilterPerson() ? this.service.assigneesUrl() : undefined);
    personOptions = computed(() => [
        { id: 0, name: 'Everyone' }, { id: -1, name: 'Not assigned' }, ...(this.people.value()?.data ?? [])
    ]);
    private liveAds = httpResource<ApiResponse<AdCampaignListItem[]>>(() =>
        this.canFilterCampaign() ? this.campaignService.listUrl([], '', false, 'live') : undefined);
    campaignOptions = computed(() => [{ id: 0, name: 'All ads' }, ...(this.liveAds.value()?.data ?? []).map(c => ({ id: c.id, name: c.name }))]);
    search = signal('');
    page = signal(1);
    pageSize = 25;
    private searchTimer?: ReturnType<typeof setTimeout>;

    list = httpResource<ApiResponse<AdQueryPage>>(() =>
        this.service.listUrl({
            view: this.view(), mine: this.mine(), search: this.search(), page: this.page(), pageSize: this.pageSize,
            assigneeId: this.assigneeFilter(), campaignId: this.campaignFilter(), source: this.sourceFilter(), from: this.range().from, to: this.range().to
        }));

    counts = computed(() => this.list.value()?.data?.counts);
    items = computed(() => this.list.value()?.data?.items ?? []);
    total = computed(() => this.list.value()?.data?.total ?? 0);

    // Detail dialog
    openId = signal<number | null>(null);
    detail = httpResource<ApiResponse<AdQueryDetail>>(() => this.openId() ? this.service.detailUrl(this.openId()!) : undefined);
    d = computed(() => (this.openId() ? this.detail.value()?.data : undefined));

    /** Same client (same phone): other queries and the lead, whatever their status. */
    related = httpResource<ApiResponse<AdQueryRelated>>(() => (this.openId() ? this.service.relatedUrl(this.openId()!) : undefined));
    rel = computed(() => (this.openId() ? this.related.value()?.data : undefined));
    /** Only worth offering when something earlier exists: an existing lead, or a query that arrived before this one. */
    canMarkDuplicate = computed(() => {
        const r = this.rel();
        const id = this.openId();
        return !!r && !!id && (!!r.leadId || r.queries.some((x) => x.id < id));
    });

    followUpPeople = httpResource<ApiResponse<AdQueryUserRef[]>>(() => (this.openId() || this.bulkOpenSig() ? this.service.assigneesUrl() : undefined));
    /** Change-person list for one query: the person already following it up is left out. */
    assignOptions = computed(() => (this.followUpPeople.value()?.data ?? []).filter((p) => p.id !== this.d()?.assignee?.id));

    // Several queries to one person
    selected: AdQueryListItem[] = [];
    bulkOpenSig = signal(false);
    get bulkOpen() { return this.bulkOpenSig(); }
    set bulkOpen(v: boolean) { this.bulkOpenSig.set(v); }
    bulkPersonId: number | null = null;
    bulkSubmitted = false;

    openBulk() {
        this.bulkPersonId = null;
        this.bulkSubmitted = false;
        this.bulkOpen = true;
    }

    saveBulk() {
        this.bulkSubmitted = true;
        if (!this.bulkPersonId || this.selected.length === 0) return;
        this.busy = true;
        this.service.assignMany(this.selected.map((q) => q.id), this.bulkPersonId).subscribe({
            next: (res) => {
                this.busy = false;
                this.bulkOpen = false;
                this.selected = [];
                const moved = res.data?.moved ?? 0;
                this.messageService.add({ severity: 'success', summary: 'Done', detail: moved ? `${moved} ${moved === 1 ? 'query' : 'queries'} moved.` : 'Nothing to move: they already follow these up.' });
                this.list.reload();
            },
            error: (err) => {
                this.busy = false;
                this.messageService.add({ severity: 'error', summary: 'Error', detail: err?.error?.message || 'Could not change the follow-up person.' });
            }
        });
    }
    salesPeople = computed(() => this.usersStore.users()
        .filter(u => u.user?.isActive !== false && u.roles.some(r => this.menuStore.roleInPool(r.roleId, AccessKeyEnum.PoolSalesAdvisor)))
        .map(u => ({ id: u.user.id, name: u.user.name })));

    // Action form
    action: Action | null = null;
    text = '';
    when: Date | null = null;
    personId: number | null = null;
    /** Optional voice note for the sales person (Make lead only). */
    voice: Blob | null = null;
    busy = false;
    submitted = false;
    minDate = new Date();
    today = new Date();

    constructor() {
        this.menuStore.load();
        this.usersStore.load();
        // Page back to 1 when the filters change.
        effect(() => { this.view(); this.mine(); this.search(); this.period(); this.customRange(); this.assigneeFilter(); this.campaignFilter(); this.sourceFilter(); this.page.set(1); }, { allowSignalWrites: true });
    }

    ngOnInit(): void {
        // A notification can link here while the page is already open (the component is reused), so follow ?id= as it changes.
        this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((p) => {
            const id = Number(p.get('id'));
            if (id) {
                this.openId.set(id);
                this.action = null;
            }
        });
    }

    onSearch(value: string) {
        clearTimeout(this.searchTimer);
        this.searchTimer = setTimeout(() => this.search.set(value), 350);
    }

    onPage(e: { page?: number }) {
        this.page.set((e.page ?? 0) + 1);
    }

    exploreCampaign(id?: number | null) {
        if (!id) return;
        this.dialogService.open(CampaignPerformance, {
            header: 'Campaign performance',
            data: { id },
            modal: true,
            closable: true,
            dismissableMask: true,
            style: { width: '64rem', 'max-width': '96vw' },
            contentStyle: { 'max-height': '82vh', overflow: 'auto' }
        });
    }

    /** "interested_in_property" -> "Interested in property". */
    prettyQuestion(q: string): string {
        const t = (q || '').replace(/[_-]+/g, ' ').replace(/\s+/g, ' ').replace(/\?+$/, '').trim();
        return t ? t.charAt(0).toUpperCase() + t.slice(1) : 'Answer';
    }

    /** The form's own name / phone / email answers repeat the header, so only the rest are listed. */
    visibleAnswers(all: { question: string; answer: string }[]) {
        return all.filter(a => !/^(full[ _-]?name|name|phone([ _-]?number)?|mobile|email|e-?mail)$/i.test((a.question || '').trim()));
    }

    /** "১–২_কোটি_টাকা" -> "১–২ কোটি টাকা". */
    prettyAnswer(a: string): string {
        return (a || '').replace(/_+/g, ' ').replace(/\s+/g, ' ').trim();
    }

    /** Kind of answer, so the card can show a call link, a mail link or plain text. */
    answerKind(a: string): 'phone' | 'email' | 'url' | 'long' | 'text' {
        const v = (a || '').trim();
        if (/^https?:\/\//i.test(v)) return 'url';
        if (/^\+?[0-9][0-9\s-]{7,}$/.test(v)) return 'phone';
        if (/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(v)) return 'email';
        return v.length > 60 ? 'long' : 'text';
    }

    /** Where a query came from, for the list, the detail and the related list. */
    origin = (q: { source?: number; campaign?: string | null }) => q.campaign || (q.source === 2 ? 'Website enquiry' : 'Facebook lead ad');
    stage = (s?: AdQueryStage | null) => this.stageOptions.find(o => o.value === s);

    /** "in 40 min" / "2 h overdue" relative to now. */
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

    open(item: AdQueryListItem) {
        this.openId.set(item.id);
        this.action = null;
    }

    /** Jump to another query of the same client inside the dialog. */
    openRelated(id: number) {
        this.openId.set(id);
        this.action = null;
    }

    openLead(id: number) {
        this.router.navigate(['/lead/follow-up'], { queryParams: { search: id, status: 0 } });
    }

    closeDetail() {
        this.openId.set(null);
        if (this.route.snapshot.queryParamMap.has('id')) this.router.navigate([], { relativeTo: this.route, queryParams: { id: null }, queryParamsHandling: 'merge', replaceUrl: true });
        this.action = null;
        this.list.reload();
    }

    start(action: Action) {
        this.action = action;
        this.text = '';
        this.when = null;
        this.personId = null;
        this.voice = null;
        this.submitted = false;
        this.minDate = new Date();
    }

    get needsText(): boolean {
        return this.action === 'junk';
    }

    submit() {
        const q = this.d();
        if (!q || !this.action) return;
        this.submitted = true;
        let call;
        switch (this.action) {
            case 'call':
                // The next follow-up is optional: a call with just a note still counts as the follow-up done.
                call = this.service.call(q.id, this.text.trim() || null, this.when?.getTime() ?? null);
                break;
            case 'schedule':
                if (!this.when) return;
                call = this.service.schedule(q.id, this.when.getTime(), this.text.trim() || null);
                break;
            case 'junk':
                if (!this.text.trim()) return;
                call = this.service.junk(q.id, this.text.trim());
                break;
            case 'assign':
                if (!this.personId) return;
                call = this.service.assign(q.id, this.personId);
                break;
            case 'duplicate':
                call = this.service.markDuplicate(q.id);
                break;
            case 'convert':
                if (!this.personId) return;
                call = this.withVoiceNote(q.id, this.service.convert(q.id, this.personId, this.text.trim() || null));
                break;
        }
        this.run(call, this.action === 'convert' ? 'Lead created and handed to the sales person.' : 'Saved.');
    }

    setStage(stage: AdQueryStage) {
        const q = this.d();
        if (q) this.run(this.service.classify(q.id, stage, null), 'Marked as ' + this.stage(stage)?.label?.toLowerCase() + '.');
    }

    reopen() {
        const q = this.d();
        if (q) this.run(this.service.reopen(q.id), 'Reopened.');
    }

    /** After the lead is made, sends the voice note. A failed upload keeps the lead and only warns (it can't undo the lead). */
    private withVoiceNote(id: number, convert: ReturnType<AdQueryService['call']>): ReturnType<AdQueryService['call']> {
        const voice = this.voice;
        if (!voice) return convert;
        return convert.pipe(
            switchMap((res) =>
                this.service.uploadVoiceNote(id, voice).pipe(
                    map(() => res),
                    catchError((err) => {
                        this.messageService.add({ severity: 'warn', summary: 'Voice note not saved', detail: 'The lead was made, but the voice note failed: ' + errorText(err), life: 8000 });
                        return of(res);
                    })
                )
            )
        );
    }

    private run(call: ReturnType<AdQueryService['call']>, done: string) {
        this.busy = true;
        call.subscribe({
            next: () => {
                this.busy = false;
                this.action = null;
                this.messageService.add({ severity: 'success', summary: 'Done', detail: done });
                this.detail.reload();
                this.related.reload();
                this.list.reload();
            },
            error: (err) => {
                this.busy = false;
                // Making a lead from a duplicate is refused but the query is now marked Duplicate: show that state.
                if (err?.status === 409) {
                    this.action = null;
                    this.detail.reload();
                    this.related.reload();
                    this.list.reload();
                }
                this.messageService.add({ severity: 'error', summary: 'Error', detail: errorText(err) });
            }
        });
    }

    ngOnDestroy(): void {
        clearTimeout(this.searchTimer);
    }
}
