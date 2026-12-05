import { Component, computed, effect, inject, signal, untracked } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { finalize } from 'rxjs';

import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { SelectModule } from 'primeng/select';
import { SelectButtonModule } from 'primeng/selectbutton';
import { TextareaModule } from 'primeng/textarea';
import { InputTextModule } from 'primeng/inputtext';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { MessageModule } from 'primeng/message';
import { TooltipModule } from 'primeng/tooltip';
import { TagModule } from 'primeng/tag';
import { DialogService, DynamicDialogModule } from 'primeng/dynamicdialog';

import { LeadService } from '@/lead-management/services/lead.service';
import { LeadJunkRequestItem, LeadJunkRequestStatus, LeadSteps } from '@/lead-management/models/lead.model';
import { PurposeOptions } from '@/product/models/product.model';
import { DepartmentEnum } from '@/shared/constants/util.constant';
import { MenuStore } from '@/store/user/menu.store';
import { UsersStore } from '@/store/user/users.store';
import { ContentKeyEnum, PermissionEnum, AccessKeyEnum } from '@/core/models/permission.model';
import { openLeadOverview } from '../lead-overview/lead-overview';

type Tab = 'pending' | 'decided';
type Scope = 'mine' | 'all' | 'requested';
type Decision = 'approve' | 'reassign';

/**
 * Junk requests. A sales advisor cannot junk a lead: they ask, and the request lands here for whoever assigned the lead
 * (usually the call center agent), together with a call follow-up for the next working day. The agent calls the client,
 * writes what was said, then approves the junk or reassigns the lead. Managers can see and decide everyone's requests.
 */
@Component({
    selector: 'app-junk-requests',
    standalone: true,
    imports: [CommonModule, FormsModule, ButtonModule, DialogModule, SelectModule, SelectButtonModule, TextareaModule, InputTextModule, IconFieldModule, InputIconModule, MessageModule, TooltipModule, TagModule, DynamicDialogModule],
    providers: [DialogService],
    templateUrl: './junk-requests.html',
    styleUrl: './junk-requests.scss'
})
export class JunkRequests {
    private leadService = inject(LeadService);
    private messageService = inject(MessageService);
    private dialogService = inject(DialogService);
    private usersStore = inject(UsersStore);
    menuStore = inject(MenuStore);

    readonly statusEnum = LeadJunkRequestStatus;
    readonly tabOptions = [
        { label: 'Waiting', value: 'pending' as Tab },
        { label: 'Decided', value: 'decided' as Tab }
    ];

    tab = signal<Tab>('pending');
    /** Chosen by the user; null = let the server pick (sellers: their own requests, others: the ones they assigned). */
    scope = signal<Scope | null>(null);
    search = signal('');
    private searchTimer?: ReturnType<typeof setTimeout>;

    loading = signal(false);
    error = signal<string | null>(null);
    rows = signal<LeadJunkRequestItem[]>([]);
    pendingCount = signal(0);
    canSeeAll = signal(false);
    serverScope = signal<Scope>('mine');

    scopeOptions = computed(() =>
        this.serverScope() === 'requested'
            ? [{ label: 'My requests', value: 'requested' as Scope }]
            : [
                  { label: 'Assigned by me', value: 'mine' as Scope },
                  ...(this.canSeeAll() ? [{ label: 'Everyone', value: 'all' as Scope }] : [])
              ]
    );

    canDecide = computed(() => this.menuStore.hasPermission(ContentKeyEnum.JunkRequest, PermissionEnum.Write) && this.serverScope() !== 'requested');

    sellerOptions = computed(() =>
        this.usersStore
            .users()
            .filter((u) => u.user?.isActive !== false && u.roles.some((r) => this.menuStore.roleInPool(r.roleId, AccessKeyEnum.PoolSalesAdvisor)))
            .map((u) => ({ label: u.user.name, value: u.user.id }))
            .sort((a, b) => a.label.localeCompare(b.label))
    );

    // Decision dialog
    target = signal<LeadJunkRequestItem | null>(null);
    decision: Decision = 'approve';
    note = '';
    assignTo: number | null = null;
    submitted = false;
    busy = signal(false);
    readonly decisionOptions = [
        { label: 'Approve junk', value: 'approve' as Decision, icon: 'pi pi-trash' },
        { label: 'Reassign lead', value: 'reassign' as Decision, icon: 'pi pi-user-edit' }
    ];

    constructor() {
        this.usersStore.load();
        effect(() => {
            // reload whenever the tab, scope or (debounced) search changes
            this.tab();
            this.scope();
            this.search();
            untracked(() => this.load());
        });
    }

    load() {
        this.loading.set(true);
        this.error.set(null);
        this.leadService
            .junkRequests(this.tab(), this.scope() ?? undefined, this.search())
            .pipe(finalize(() => this.loading.set(false)))
            .subscribe({
                next: (res) => {
                    if (res?.success === false) {
                        this.error.set(res.message || 'Could not load the junk requests.');
                        return;
                    }
                    this.rows.set(res.data ?? []);
                    this.pendingCount.set(res.pendingCount ?? 0);
                    this.canSeeAll.set(!!res.canSeeAll);
                    this.serverScope.set(res.scope);
                },
                error: (err) => this.error.set(err?.error?.message || 'Could not load the junk requests.')
            });
    }

    onSearch(value: string) {
        clearTimeout(this.searchTimer);
        this.searchTimer = setTimeout(() => this.search.set(value), 350);
    }

    purposeLabel(p?: number | null) {
        return PurposeOptions.find((o) => o.value === String(p))?.label ?? '';
    }

    stepLabel(s?: number | null) {
        return LeadSteps.find((x) => x.value == s)?.label ?? 'New lead';
    }

    /** Waiting time in a short form: "3 h", "2 d". */
    waited(ms: number) {
        const h = Math.max(0, Math.floor((Date.now() - ms) / 3_600_000));
        return h < 24 ? `${h} h` : `${Math.floor(h / 24)} d`;
    }

    callDue(r: LeadJunkRequestItem) {
        return !r.followUpDone && !!r.followUpDate && r.followUpDate <= Date.now();
    }

    call(phone?: string | null) {
        if (phone) window.location.href = `tel:${phone}`;
    }

    view(r: LeadJunkRequestItem) {
        openLeadOverview(this.dialogService, r.leadId);
    }

    openDecision(r: LeadJunkRequestItem, decision: Decision) {
        this.target.set(r);
        this.decision = decision;
        this.note = '';
        this.assignTo = r.requestedBy;
        this.submitted = false;
    }

    closeDecision() {
        this.target.set(null);
    }

    get noteMissing() {
        return !this.note.trim();
    }

    submitDecision() {
        const r = this.target();
        if (!r || this.busy()) return;
        this.submitted = true;
        if (this.noteMissing || (this.decision === 'reassign' && !this.assignTo)) return;

        const call =
            this.decision === 'approve'
                ? this.leadService.approveJunk(r.id, { note: this.note.trim() })
                : this.leadService.reassignJunkRequest(r.id, { note: this.note.trim(), assign_to: this.assignTo! });

        this.busy.set(true);
        call.pipe(finalize(() => this.busy.set(false))).subscribe({
            next: (res) => {
                if (res?.success === false) {
                    this.messageService.add({ severity: 'error', summary: 'Not saved', detail: res.message || 'Action failed.' });
                    return;
                }
                this.messageService.add({
                    severity: 'success',
                    summary: this.decision === 'approve' ? 'Moved to junk' : 'Lead reassigned',
                    detail: this.decision === 'approve' ? `Lead #${r.leadId} is now junk.` : `Lead #${r.leadId} was given to ${this.sellerOptions().find((s) => s.value === this.assignTo)?.label ?? 'the seller'}.`
                });
                this.closeDecision();
                this.load();
            },
            error: (err) => {
                this.messageService.add({ severity: 'error', summary: 'Not saved', detail: err?.error?.message || 'Something went wrong.' });
                if (err?.status === 409) {
                    this.closeDecision();
                    this.load();
                }
            }
        });
    }
}
