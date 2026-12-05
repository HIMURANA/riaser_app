import { ContentKeyEnum, PermissionEnum, AccessKeyEnum } from '@/core/models/permission.model';
import { environment } from '@/environments/environment';
import { Lead, LeadActivityStatus, LeadProgressRequest, LeadSteps } from '@/lead-management/models/lead.model';
import { LeadService } from '@/lead-management/services/lead.service';
import { LeadRegistrationRow } from '@/lead-management/models/lead-registration.model';
import { LeadRegistrationService } from '@/lead-management/services/lead-registration.service';
import { PurposeEnum, PurposeOptions } from '@/product/models/product.model';
import { DepartmentEnum } from '@/shared/constants/util.constant';
import { phoneMatches } from '@/shared/utils/phone';
import { ApiResponse } from '@/store/master/master.interface';
import { MenuStore } from '@/store/user/menu.store';
import { UserRoleStore } from '@/store/user/user-role.store';
import { LeadSourceStore } from '@/store/lead/lead-source.store';
import { UsersStore } from '@/store/user/users.store';
import { CommonModule } from '@angular/common';
import { httpResource } from '@angular/common/http';
import { Component, OnDestroy, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterModule } from '@angular/router';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { DialogService, DynamicDialogModule, DynamicDialogRef } from 'primeng/dynamicdialog';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { InputTextModule } from 'primeng/inputtext';
import { MessageModule } from 'primeng/message';
import { PaginatorModule } from 'primeng/paginator';
import { SelectModule } from 'primeng/select';
import { SelectButtonModule } from 'primeng/selectbutton';
import { Skeleton } from 'primeng/skeleton';
import { TextareaModule } from 'primeng/textarea';
import { ToastModule } from 'primeng/toast';
import { TooltipModule } from 'primeng/tooltip';
import { LeadAssignDialog, LeadHandOverMode } from '../lead-assign-dialog/lead-assign-dialog';
import { LeadKyc } from '../lead-kyc/lead-kyc';
import { openLeadOverview } from '../lead-overview/lead-overview';
import { LeadProgress } from '../lead-progress/lead-progress';
import { LeadRowCard } from '../lead-row-card/lead-row-card';
import { RegistrationEditDialog } from '../registration-edit-dialog/registration-edit-dialog';
import { TokenEditDialog } from '../token-edit-dialog/token-edit-dialog';
import { LeadSlaSummary } from '../lead-sla-summary/lead-sla-summary';

const API_BASE = environment.apiBaseUrl;

type MissedFilter = '' | 'any' | 'first' | 'schedule' | 'nofollowup';

/**
 * The sales advisor's to-do list: leads by pipeline stage. A lead whose first follow-up was missed stays in the seller's list
 * as view-only (it also stays after a transfer, disabled) until a manager reassigns or transfers it. Managers (Lead Manage
 * permission) can filter by missed follow-up and hand leads to another seller.
 */
@Component({
    selector: 'app-lead-follow-up',
    imports: [
        CommonModule,
        RouterModule,
        FormsModule,
        ButtonModule,
        DialogModule,
        DynamicDialogModule,
        IconFieldModule,
        InputIconModule,
        InputTextModule,
        MessageModule,
        PaginatorModule,
        SelectModule,
        SelectButtonModule,
        Skeleton,
        TextareaModule,
        ToastModule,
        TooltipModule,
        LeadRowCard,
        LeadSlaSummary,
        LeadAssignDialog,
        RegistrationEditDialog,
        TokenEditDialog
    ],
    providers: [DialogService],
    templateUrl: './lead-follow-up.html',
    styleUrl: './lead-follow-up.scss'
})
export class LeadFollowUp implements OnDestroy {
    menuStore = inject(MenuStore);
    private userRoleStore = inject(UserRoleStore);
    private usersStore = inject(UsersStore);
    private dialogService = inject(DialogService);
    private messageService = inject(MessageService);
    private leadService = inject(LeadService);
    private registrationService = inject(LeadRegistrationService);
    private route = inject(ActivatedRoute);
    private router = inject(Router);

    purposeOptions = PurposeOptions.filter((o) => this.menuStore.allowsPurpose(o.value)); // only the role's business lines
    leadActivityStatus = LeadActivityStatus;
    private ref?: DynamicDialogRef;

    private q = this.route.snapshot.queryParams;
    purpose = signal<string>(this.q['purpose']?.toString() || ((this.menuStore.allowedPurposes()[0] as PurposeEnum | undefined) ?? PurposeEnum.Sell));
    status = signal<number>(this.q['status'] != null ? +this.q['status'] : LeadActivityStatus.Assign);
    missed = signal<MissedFilter>('');
    seller = signal<number | null>(null);
    search = signal<string>(this.q['search']?.toString() ?? '');
    first = signal(0);
    rows = signal(10);

    /** Pipeline stages, in order. "New lead" is the Assign (and Transfer) bucket. */
    stages = LeadSteps.filter((s) => !s.disable).map((s) => ({ value: s.value, label: s.label, icon: s.icon }));

    missedOptions: { value: MissedFilter; label: string; hint: string; icon: string }[] = [
        { value: '', label: 'All', hint: 'Every lead in this stage', icon: 'pi pi-list' },
        { value: 'any', label: 'Missed follow-up', hint: 'The first follow-up was missed, or a scheduled one is overdue', icon: 'pi pi-exclamation-triangle' },
        { value: 'first', label: 'First follow-up missed', hint: 'The seller did not follow up before the deadline after getting the lead', icon: 'pi pi-times-circle' },
        { value: 'schedule', label: 'Schedule overdue', hint: 'A follow-up the seller scheduled has passed without being done', icon: 'pi pi-calendar-times' },
        { value: 'nofollowup', label: 'No follow-up planned', hint: 'Still in the pipeline but nothing is planned. Every lead is followed up until it is registered or junked.', icon: 'pi pi-calendar-minus' }
    ];

    leads = httpResource<ApiResponse<Lead[]>>(() => {
        const params = [`purpose=${this.purpose()}`];
        // Transfer (2) counts as Assign (3): both are "new lead" for the person who got it.
        const s = this.status() === LeadActivityStatus.Transfer ? LeadActivityStatus.Assign : this.status();
        params.push(`status=${s}`);
        if (this.seller() != null) params.push(`seller=${this.seller()}`);
        if (this.missed()) params.push(`missed=${this.missed()}`);
        return `${API_BASE}/lead?${params.join('&')}`;
    });

    items = computed(() => {
        const term = this.search().trim().toLowerCase();
        const list = this.leads.value()?.data ?? [];
        const filtered = !term
            ? list
            : list.filter(
                  (l) =>
                      // Phone ignores formatting: "01675827778" finds "+880 1675-827778".
                      phoneMatches(l.clientInformation?.phone, term) ||
                      [l.id, l.clientInformation?.fullName, l.clientInformation?.phone, l.clientRequirement?.areaName, l.clientRequirement?.propertyTypeName, l.comment].some((v) => String(v ?? '').toLowerCase().includes(term))
              );
        // Newest first: the lead that reached this seller last is on top.
        const arrived = (l: Lead) => l.leadAssign?.createdAt ?? l.latestLeadActivity?.createdAt ?? l.createdAt ?? 0;
        return [...filtered].sort((x, y) => arrived(y) - arrived(x) || y.id - x.id);
    });
    pageItems = computed(() => this.items().slice(this.first(), this.first() + this.rows()));

    // ---- who may do what ------------------------------------------------------------------------
    /** Follow up, move forward, junk: anyone with the follow-up permission (and not on a view-only lead). */
    canWork = computed(() => this.menuStore.hasPermission(ContentKeyEnum.LeadFollowUp, PermissionEnum.Write));
    /** Reassign / transfer / filter by seller: QC, sales managers and above. */
    canHandOver = computed(() => this.menuStore.hasPermission(ContentKeyEnum.LeadMange, PermissionEnum.Write));
    sellerOptions = computed(() =>
        this.usersStore
            .users()
            .filter((u) => u.user?.isActive !== false && u.roles.some((r) => this.menuStore.roleInPool(r.roleId, AccessKeyEnum.PoolSalesAdvisor)))
            .map((u) => ({ label: u.user.name, value: u.user.id }))
    );

    // ---- selection + hand-over ------------------------------------------------------------------
    selected = signal<Set<number>>(new Set());
    selectedIds = computed(() => [...this.selected()]);
    selectedLeads = computed(() => this.items().filter((l) => this.selected().has(l.id)));
    assignOpen = signal(false);
    assignMode = signal<LeadHandOverMode>('transfer');
    assignIds = signal<number[]>([]);

    bulkReassign = computed(() => this.selectedLeads().length > 0 && this.selectedLeads().every((l) => (l.missedKind ?? 0) > 0));

    junkOpen = signal(false);
    junkLeadId: number | null = null;
    junkReason = '';

    constructor() {
        this.userRoleStore.load();
        this.usersStore.load();
        this.menuStore.load();
        inject(LeadSourceStore).load();
        // A notification can point here while this page is already open: the component is reused, so follow the link's params.
        this.route.queryParamMap.pipe(takeUntilDestroyed()).subscribe((p) => {
            const purpose = p.get('purpose');
            const status = p.get('status');
            if (purpose && purpose !== this.purpose()) this.purpose.set(purpose);
            if (status != null && +status !== this.status()) this.status.set(+status);
            const search = p.get('search') ?? '';
            if (search !== this.search()) this.search.set(search);
            this.first.set(0);
        });
    }

    // ---- filters --------------------------------------------------------------------------------
    setPurpose(p: string) {
        if (!p) return;
        this.purpose.set(p);
        this.reset();
        this.router.navigate([], { relativeTo: this.route, queryParams: { purpose: p, search: null }, queryParamsHandling: 'merge' });
    }

    setStatus(s: number) {
        this.status.set(s);
        this.reset();
        this.router.navigate([], { relativeTo: this.route, queryParams: { status: s, search: null }, queryParamsHandling: 'merge' });
    }

    setMissed(m: MissedFilter) {
        this.missed.set(m);
        this.reset();
    }

    reset() {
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

    // ---- actions --------------------------------------------------------------------------------
    details(lead: Lead) {
        openLeadOverview(this.dialogService, lead.id, lead);
    }

    /** The next step depends on where the lead is: assigned -> KYC, KYC -> prospect, and so on. */
    nextStep(lead: Lead) {
        const status = lead.latestLeadActivity?.status;
        const cfg = (data: object) => ({ closable: false, data });
        switch (status) {
            case LeadActivityStatus.Transfer:
            case LeadActivityStatus.Assign:
                this.ref = this.dialogService.open(LeadKyc, cfg({ lead }));
                break;
            case LeadActivityStatus.KYC:
                this.ref = this.dialogService.open(LeadProgress, cfg({ leadId: lead.id, status: LeadActivityStatus.Prospect }));
                break;
            case LeadActivityStatus.Prospect:
                this.ref = this.dialogService.open(LeadProgress, cfg({ leadId: lead.id, status: LeadActivityStatus.HighProspect }));
                break;
            case LeadActivityStatus.HighProspect:
                this.ref = this.dialogService.open(LeadProgress, cfg({ leadId: lead.id, status: LeadActivityStatus.Token }));
                break;
            case LeadActivityStatus.Token:
                this.ref = this.dialogService.open(LeadProgress, cfg({ leadId: lead.id, status: LeadActivityStatus.Registration }));
                break;
            default:
                return;
        }
        this.ref?.onClose.subscribe(() => this.leads.reload());
    }

    nextStepLabel(lead: Lead): string {
        switch (lead.latestLeadActivity?.status) {
            case LeadActivityStatus.Transfer:
            case LeadActivityStatus.Assign:
                return 'Start KYC';
            case LeadActivityStatus.KYC:
                return 'Prospect';
            case LeadActivityStatus.Prospect:
                return 'High prospect';
            case LeadActivityStatus.HighProspect:
                return 'Token';
            case LeadActivityStatus.Token:
                return 'Register';
            default:
                return 'Next step';
        }
    }

    canMoveForward(lead: Lead): boolean {
        const s = lead.latestLeadActivity?.status;
        if (!s || s < LeadActivityStatus.Transfer || s > LeadActivityStatus.Token) return false;
        // Step forward is permission-driven: the role needs the key of the stage the lead moves to.
        const next = s === LeadActivityStatus.Transfer || s === LeadActivityStatus.Assign ? LeadActivityStatus.KYC : s + 1;
        return this.menuStore.canMoveLead(next);
    }

    // ---- registration edit ----------------------------------------------------------------------
    /** The registration open in the edit dialog. */
    editingRegistration = signal<LeadRegistrationRow | null>(null);
    private loadingRegistrationFor = signal<number | null>(null);

    /** Lead whose token details are open in the dialog. */
    tokenLeadId = signal<number | null>(null);

    isAtToken(lead: Lead): boolean {
        return lead.latestLeadActivity?.status === LeadActivityStatus.Token;
    }

    onTokenSaved() {
        this.tokenLeadId.set(null);
        this.leads.reload();
    }

    isRegistered(lead: Lead): boolean {
        return lead.latestLeadActivity?.status === LeadActivityStatus.Registration;
    }

    isOpeningRegistration(lead: Lead): boolean {
        return this.loadingRegistrationFor() === lead.id;
    }

    /** Opens the edit dialog for the lead's registration (product, amounts, date, note). */
    editRegistration(lead: Lead) {
        if (this.loadingRegistrationFor() != null) return;
        this.loadingRegistrationFor.set(lead.id);
        this.registrationService.list({ from: null, to: null, seller: null, search: '', leadId: lead.id }).subscribe({
            next: (res) => {
                this.loadingRegistrationFor.set(null);
                const row = res.success ? res.data[0] : undefined;
                // No record yet = registered before details were recorded: open the dialog in "add details" mode.
                if (row) this.editingRegistration.set(row);
                else this.addRegistrationForLead.set(lead.id);
            },
            error: (err) => {
                this.loadingRegistrationFor.set(null);
                this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Could not load the registration' });
            }
        });
    }

    /** Lead whose missing registration details are being added. */
    addRegistrationForLead = signal<number | null>(null);

    closeRegistration() {
        this.editingRegistration.set(null);
        this.addRegistrationForLead.set(null);
    }

    onRegistrationSaved() {
        this.closeRegistration();
        this.leads.reload();
    }

    hand(mode: LeadHandOverMode, ids: number[]) {
        this.assignMode.set(mode);
        this.assignIds.set(ids);
        this.assignOpen.set(true);
    }

    reload() {
        this.leads.reload();
        this.selected.set(new Set());
    }

    askJunk(lead: Lead) {
        this.junkLeadId = lead.id;
        this.junkReason = '';
        this.junkOpen.set(true);
    }

    /** Sales advisor: may not junk a lead, only ask the person who assigned it (see LeadJunkRequestController). */
    isSellerRole = computed(() => {
        return this.menuStore.inPool(AccessKeyEnum.PoolSalesAdvisor);
    });

    confirmJunk() {
        if (!this.junkLeadId || !this.junkReason.trim()) return;
        if (this.isSellerRole()) {
            this.leadService.requestJunk({ lead_id: this.junkLeadId, reason: this.junkReason.trim() }).subscribe({
                next: (res) => {
                    if (res.success) {
                        this.messageService.add({ severity: 'success', summary: 'Junk request sent', detail: 'The call center will call the client, then junk or reassign the lead. Until then it is view-only for you.' });
                        this.junkOpen.set(false);
                        this.leads.reload();
                    } else {
                        this.messageService.add({ severity: 'error', summary: 'Not sent', detail: res.message || 'The junk request could not be sent.' });
                    }
                },
                error: (err) => this.messageService.add({ severity: 'error', summary: 'Not sent', detail: err.error?.message || 'Something went wrong' })
            });
            return;
        }
        const payload: LeadProgressRequest = { lead_id: this.junkLeadId, status: LeadActivityStatus.Junk, remarks: this.junkReason.trim() };
        this.leadService.onProgress(payload).subscribe({
            next: (res: ApiResponse<any>) => {
                if (res.success) {
                    this.messageService.add({ severity: 'success', summary: 'Moved to junk', detail: 'The lead was closed as junk.' });
                    this.junkOpen.set(false);
                    this.leads.reload();
                } else {
                    this.messageService.add({ severity: 'error', summary: 'Error', detail: (res as any).message || 'Action failed' });
                }
            },
            error: (err) => this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Something went wrong' })
        });
    }

    ngOnDestroy(): void {
        this.ref?.close();
    }
}
