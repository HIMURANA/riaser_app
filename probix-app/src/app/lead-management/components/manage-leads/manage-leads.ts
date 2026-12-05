import { environment } from '@/environments/environment';
import { isCrmDemo } from '@/environments/demo-brand';
import { ContentKeyEnum, PermissionEnum, AccessKeyEnum } from '@/core/models/permission.model';
import { Lead, LeadStateCounts } from '@/lead-management/models/lead.model';
import { OptionItem, PurposeEnum, PurposeOptions } from '@/product/models/product.model';
import { PeriodFilter, PeriodRange } from '@/shared/components/period-filter/period-filter';
import { DepartmentEnum } from '@/shared/constants/util.constant';
import { ApiResponse } from '@/store/master/master.interface';
import { MenuStore } from '@/store/user/menu.store';
import { UserRoleStore } from '@/store/user/user-role.store';
import { LeadSourceStore } from '@/store/lead/lead-source.store';
import { UsersStore } from '@/store/user/users.store';
import { CommonModule } from '@angular/common';
import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterModule } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { DialogService, DynamicDialogModule } from 'primeng/dynamicdialog';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { InputTextModule } from 'primeng/inputtext';
import { MessageModule } from 'primeng/message';
import { PaginatorModule } from 'primeng/paginator';
import { SelectModule } from 'primeng/select';
import { SelectButtonModule } from 'primeng/selectbutton';
import { Skeleton } from 'primeng/skeleton';
import { ToastModule } from 'primeng/toast';
import { TooltipModule } from 'primeng/tooltip';
import { LeadAssignDialog, LeadHandOverMode } from '../lead-assign-dialog/lead-assign-dialog';
import { openLeadOverview } from '../lead-overview/lead-overview';
import { LeadRowCard } from '../lead-row-card/lead-row-card';
import { phoneMatches } from '@/shared/utils/phone';

const API_BASE = environment.apiBaseUrl;

type LeadState = 'new' | 'assigned' | 'missed' | 'all' | 'junk';
type Sort = 'newest' | 'oldest';

/**
 * Customer Care's lead list: every lead stays here after it is assigned. Filter by when it was entered (this month by default),
 * by where it stands (new / assigned / missed follow-up / all) and by who has it. New leads are assigned, assigned ones are
 * transferred, and leads whose seller missed the follow-up can be reassigned or transferred.
 */
@Component({
    selector: 'app-manage-leads',
    imports: [
        CommonModule,
        RouterModule,
        FormsModule,
        ButtonModule,
        DynamicDialogModule,
        IconFieldModule,
        InputIconModule,
        InputTextModule,
        MessageModule,
        PaginatorModule,
        SelectModule,
        SelectButtonModule,
        Skeleton,
        ToastModule,
        TooltipModule,
        PeriodFilter,
        LeadRowCard,
        LeadAssignDialog
    ],
    providers: [DialogService],
    templateUrl: './manage-leads.html',
    styleUrl: './manage-leads.scss'
})
export class ManageLeads {
    menuStore = inject(MenuStore);
    private usersStore = inject(UsersStore);
    private userRoleStore = inject(UserRoleStore);
    private dialogService = inject(DialogService);
    private router = inject(Router);
    private route = inject(ActivatedRoute);

    contentKeyEnum = ContentKeyEnum;
    permissionEnum = PermissionEnum;
    purposeOptions = PurposeOptions.filter((o) => this.menuStore.allowsPurpose(o.value)); // only the role's business lines

    readonly isJunk = this.route.snapshot.data['type'] === 'JUNK';
    /** Arrived from a deep link (dashboard widget) looking for one lead: show every date and state. */
    private readonly targeted = !!this.route.snapshot.queryParams['search'];
    readonly initialMode = this.targeted ? 'all' : 'monthly';

    pageTitle = this.isJunk ? 'Junk leads' : 'Lead list';

    purpose = signal<string>(this.route.snapshot.queryParams['purpose']?.toString() || ((this.menuStore.allowedPurposes()[0] as PurposeEnum | undefined) ?? PurposeEnum.Sell));
    period = signal<PeriodRange>({ mode: 'monthly', from: null, to: null, label: '' });
    // The CRM demo opens on "Assigned" (its data has few unassigned leads, an empty first tab looks broken in a sales demo).
    state = signal<LeadState>(this.isJunk ? 'junk' : this.targeted ? 'all' : isCrmDemo ? 'assigned' : 'new');
    seller = signal<number | null>(null);
    creator = signal<number | null>(null);
    search = signal<string>(this.route.snapshot.queryParams['search']?.toString() ?? '');
    sort = signal<Sort>('newest');
    first = signal(0);
    rows = signal(10);

    sortOptions = [
        { label: 'Newest first', value: 'newest' as Sort },
        { label: 'Oldest first', value: 'oldest' as Sort }
    ];

    // ---- data -----------------------------------------------------------------------------------
    private ready = computed(() => this.period().mode === 'all' || this.period().label !== '');

    private filterQuery = computed(() => {
        const p = this.period();
        const q: string[] = [`purpose=${this.purpose()}`];
        if (p.from != null) q.push(`from=${p.from}`);
        if (p.to != null) q.push(`to=${p.to}`);
        if (this.seller() != null) q.push(`seller=${this.seller()}`);
        if (this.creator() != null) q.push(`customerCareId=${this.creator()}`);
        // When searching, send search to server so it can apply phone-key matching.
        const s = this.search().trim();
        if (s) q.push(`search=${encodeURIComponent(s)}`);
        return q;
    });

    leads = httpResource<ApiResponse<Lead[]>>(() => (this.ready() ? `${API_BASE}/lead?${[...this.filterQuery(), `state=${this.state()}`].join('&')}` : undefined));
    counts = httpResource<ApiResponse<LeadStateCounts>>(() => (this.ready() && !this.isJunk ? `${API_BASE}/lead/counts?${this.filterQuery().join('&')}` : undefined));

    items = computed(() => {
        const term = this.search().trim().toLowerCase();
        let list = this.leads.value()?.data ?? [];
        // Server already filtered by phone/name. Client-side fallback for non-phone fields (area, type, comment, assignee).
        if (term) {
            const digits = term.replace(/\D/g, '');
            const isPhoneSearch = digits.length >= 3 && digits === term.replace(/[^\d+\-() ]/g, '').replace(/\D/g, '');
            if (!isPhoneSearch) {
                // Only apply client-side filter for non-phone fields
                list = list.filter((l) =>
                    [l.id, l.clientInformation?.fullName, l.clientInformation?.phone, l.clientRequirement?.areaName, l.clientRequirement?.propertyTypeName, l.comment, this.nameOf(l.leadAssign?.assignTo)].some((v) => {
                        const sv = String(v ?? '').toLowerCase();
                        return sv.includes(term) || phoneMatches(String(v ?? ''), term);
                    })
                );
            }
        }
        const dir = this.sort() === 'newest' ? -1 : 1;
        return [...list].sort((a, b) => (a.createdAt - b.createdAt) * dir);
    });

    pageItems = computed(() => this.items().slice(this.first(), this.first() + this.rows()));

    tabs = computed(() => {
        const c = this.counts.value()?.data;
        return [
            { value: 'new' as LeadState, label: 'New', hint: 'Entered, nobody has it yet', icon: 'pi pi-inbox', count: c?.new, cls: 'blue' },
            { value: 'assigned' as LeadState, label: 'Assigned', hint: 'Given to a seller', icon: 'pi pi-user-edit', count: c?.assigned, cls: 'green' },
            { value: 'missed' as LeadState, label: 'Missed follow-up', hint: 'The seller missed the first follow-up, or a scheduled one is overdue', icon: 'pi pi-exclamation-triangle', count: c?.missed, cls: 'red' },
            { value: 'all' as LeadState, label: 'All', hint: 'Every lead, new or assigned', icon: 'pi pi-list', count: c?.all, cls: 'grey' }
        ];
    });

    // ---- who may do what ------------------------------------------------------------------------
    canAssign = computed(() => this.menuStore.hasPermission(ContentKeyEnum.AssignLead, PermissionEnum.Write));
    canCall = computed(() => this.menuStore.hasPermission(ContentKeyEnum.LeadFollowUp, PermissionEnum.Write));
    /** Customer care people who entered leads (for the "entered by" filter). */
    creatorOptions = computed<OptionItem[]>(() =>
        this.usersStore
            .users()
            .filter((u) => u.user?.isActive !== false && u.roles.some((r) => this.menuStore.roleInPool(r.roleId, AccessKeyEnum.PoolMarketing) || this.menuStore.roleInPool(r.roleId, AccessKeyEnum.PoolSalesAdvisor)))
            .map((u) => ({ label: u.user.name, value: String(u.user.id) }))
    );
    sellerOptions = computed(() =>
        this.usersStore
            .users()
            .filter((u) => u.user?.isActive !== false && u.roles.some((r) => this.menuStore.roleInPool(r.roleId, AccessKeyEnum.PoolSalesAdvisor)))
            .map((u) => ({ label: u.user.name, value: u.user.id }))
    );
    /** The "entered by" filter is for people who see everybody's leads. */
    canFilterCreator = computed(() => this.canAssign() && this.menuStore.dataScope(ContentKeyEnum.LeadMange, false) !== 'own');

    // ---- selection + hand-over ------------------------------------------------------------------
    selected = signal<Set<number>>(new Set());
    selectedIds = computed(() => [...this.selected()]);
    selectedLeads = computed(() => this.items().filter((l) => this.selected().has(l.id)));

    assignOpen = signal(false);
    assignMode = signal<LeadHandOverMode>('assign');
    assignIds = signal<number[]>([]);

    /** What can be done to the whole selection: all new -> assign, all missed -> reassign/transfer, otherwise transfer. */
    bulk = computed(() => {
        const sel = this.selectedLeads();
        if (!sel.length) return null;
        if (sel.every((l) => !l.leadAssign)) return { assign: true, reassign: false, transfer: false };
        if (sel.every((l) => !!l.leadAssign)) return { assign: false, reassign: sel.every((l) => (l.missedKind ?? 0) > 0), transfer: true };
        return { assign: false, reassign: false, transfer: false, mixed: true };
    });

    constructor() {
        this.userRoleStore.load();
        this.usersStore.load();
        this.menuStore.load();
        inject(LeadSourceStore).load();
    }

    nameOf(id: number | null | undefined): string {
        return id ? (this.usersStore.users().find((u) => u.user?.id === id)?.user?.name ?? '') : '';
    }

    // ---- actions --------------------------------------------------------------------------------
    setPurpose(p: string) {
        if (!p) return;
        this.purpose.set(p);
        this.first.set(0);
        this.selected.set(new Set());
        this.router.navigate([], { relativeTo: this.route, queryParams: { purpose: p, search: null }, queryParamsHandling: 'merge' });
    }

    setState(s: LeadState) {
        this.state.set(s);
        this.first.set(0);
        this.selected.set(new Set());
    }

    onFilterChange() {
        this.first.set(0);
        this.selected.set(new Set());
    }

    onPage(e: { first?: number; rows?: number }) {
        this.first.set(e.first ?? 0);
        if (e.rows) this.rows.set(e.rows);
    }

    toggle(id: number, on: boolean) {
        const next = new Set(this.selected());
        on ? next.add(id) : next.delete(id);
        this.selected.set(next);
    }

    allOnPageSelected = computed(() => this.pageItems().length > 0 && this.pageItems().every((l) => this.selected().has(l.id)));

    togglePage(on: boolean) {
        const next = new Set(this.selected());
        this.pageItems().forEach((l) => (on ? next.add(l.id) : next.delete(l.id)));
        this.selected.set(next);
    }

    clearSelection() {
        this.selected.set(new Set());
    }

    hand(mode: LeadHandOverMode, ids: number[]) {
        this.assignMode.set(mode);
        this.assignIds.set(ids);
        this.assignOpen.set(true);
    }

    reload() {
        this.leads.reload();
        this.counts.reload();
        this.selected.set(new Set());
    }

    showOverview(lead: Lead) {
        openLeadOverview(this.dialogService, lead.id, lead);
    }

    edit(lead: Lead) {
        this.router.navigate(['lead/edit', lead.id]);
    }

    exportCsv() {
        const rows: (string | number)[][] = [['Lead', 'Entered', 'Client', ...(this.canCall() ? ['Phone'] : []), 'Purpose', 'Type', 'Area', 'Assigned to', 'Missed follow-up']];
        for (const l of this.items()) {
            rows.push([
                l.id,
                new Date(l.createdAt).toLocaleString('en-GB'),
                l.clientInformation?.fullName,
                ...(this.canCall() ? [l.clientInformation?.phone] : []),
                String(l.clientRequirement?.purpose),
                l.clientRequirement?.propertyTypeName ?? '',
                l.clientRequirement?.areaName ?? '',
                this.nameOf(l.leadAssign?.assignTo),
                (l.missedKind ?? 0) > 0 ? 'Yes' : ''
            ] as (string | number)[]);
        }
        const esc = (v: unknown) => `"${String(v ?? '').replace(/"/g, '""')}"`;
        const a = document.createElement('a');
        a.href = URL.createObjectURL(new Blob(['﻿' + rows.map((r) => r.map(esc).join(',')).join('\n')], { type: 'text/csv;charset=utf-8;' }));
        a.download = `leads_${this.state()}_${new Date().toISOString().slice(0, 10)}.csv`;
        a.click();
        URL.revokeObjectURL(a.href);
    }
}
