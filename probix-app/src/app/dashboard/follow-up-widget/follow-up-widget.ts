import { phoneMatches } from '@/shared/utils/phone';
import { FollowUpCountdown } from '@/shared/components/follow-up-countdown/follow-up-countdown';
import { Component, computed, effect, ElementRef, inject, Input, OnDestroy, OnInit, signal, ViewChild } from '@angular/core';
import { Router } from '@angular/router';
import { DialogService } from 'primeng/dynamicdialog';
import { openLeadOverview } from '@/lead-management/components/lead-overview/lead-overview';
import { MasterDataStore } from '@/store/master/master-data.store';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { DialogModule } from 'primeng/dialog';
import { InputMaskModule } from 'primeng/inputmask';
import { InputTextModule } from 'primeng/inputtext';
import { ButtonModule } from 'primeng/button';
import { CarouselModule } from 'primeng/carousel';
import { BadgeModule } from 'primeng/badge';
import { CardModule } from 'primeng/card';
import { SelectModule } from 'primeng/select';
import { UsersStore } from '@/store/user/users.store';
import { DashboardStore } from '@/store/master/dashboard-data.store';
import { UserNamePipe } from '@/shared/pipes/user-name.pipe';
import { FollowUpTypeOptions, PurposeOptions, ProductOnboardStatus, OnboardActivity } from '@/product/models/product.model';
import { OptionLabelPipe } from '@/shared/pipes/option-label.pipe';
import { propertyTypeNamePipe } from '@/shared/pipes/property-type-name.pipe';
import { ScheduleDialogComponent } from '@/lead-management/components/schedule-dialog/schedule-dialog.component';
import { ProductService } from '@/product/services/product.service';
import { LeadService } from '@/lead-management/services/lead.service';
import { LeadActivityStatus, LeadProgressRequest, LeadSteps } from '@/lead-management/models/lead.model';
import { Steps } from '@/product/models/product.model';
import { MessageService } from 'primeng/api';
import { UserRoleStore } from '@/store/user/user-role.store';
import { MenuStore } from '@/store/user/menu.store';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { TooltipModule } from 'primeng/tooltip';
import { TimelineModule } from 'primeng/timeline';
import { TagModule } from 'primeng/tag';
import { TextareaModule } from 'primeng/textarea';
import { environment } from '@/environments/environment';
import { DepartmentEnum } from '@/shared/constants/util.constant';
import { LeadKyc } from '@/lead-management/components/lead-kyc/lead-kyc';
import { LeadProgress } from '@/lead-management/components/lead-progress/lead-progress';
import { FeatureAndAmenities } from '@/product/components/feature-and-amenities/feature-and-amenities';
import { PriceAndCommission } from '@/product/components/price-and-commission/price-and-commission';
import { PropertyMedia } from '@/product/components/property-media/property-media';
import { PropertyMou } from '@/product/components/property-mou/property-mou';
import { OnboardRequest } from '@/product/components/onboard-request/onboard-request';
import { OnboardApprove } from '@/product/components/onboard-approve/onboard-approve';
import { debounceTime, distinctUntilChanged, Observable, of, Subject, switchMap, takeUntil } from 'rxjs';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';

@Component({
    selector: 'follow-up-widget',
    standalone: true,
    imports: [
        FollowUpCountdown,
        UserNamePipe,
        OptionLabelPipe,
        propertyTypeNamePipe,
        CommonModule,
        FormsModule,
        DialogModule,
        InputTextModule,
        InputMaskModule,
        ButtonModule,
        CarouselModule,
        BadgeModule,
        CardModule,
        SelectModule,
        TooltipModule,
        TimelineModule,
        TagModule,
        TextareaModule,
        IconFieldModule,
        InputIconModule,
        ScheduleDialogComponent
    ],
    providers: [DialogService],
    templateUrl: './follow-up-widget.html',
    styleUrl: './follow-up-widget.scss'
})
export class FollowUpWidget implements OnInit, OnDestroy {
    userRoleStore = inject(UserRoleStore);
    usersStore = inject(UsersStore);
    dashboardStore = inject(DashboardStore);
    productService = inject(ProductService);
    leadService = inject(LeadService);
    messageService = inject(MessageService);
    router = inject(Router);
    menuStore = inject(MenuStore);
    private dialogService = inject(DialogService);
    private masterDataStore = inject(MasterDataStore);

    contentKeyEnum = ContentKeyEnum;
    permissionEnum = PermissionEnum;

    @Input() isLeadFollowUp: boolean = true;

    isLoading = signal(false);
    panelLoading = signal(false);
    panelItems = signal<any[]>([]);

    currentDateTime = new Date().getTime();
    private clock = setInterval(() => (this.currentDateTime = Date.now()), 60000);
    private destroy$ = new Subject<void>();
    private searchSubject = new Subject<string>();

    ngOnDestroy(): void {
        clearInterval(this.clock);
        this.destroy$.next();
        this.destroy$.complete();
    }

    ngOnInit(): void {
        if (this.isLeadFollowUp) {
            // Debounced search → reload panel
            this.searchSubject.pipe(debounceTime(350), distinctUntilChanged(), takeUntil(this.destroy$)).subscribe(() => {
                this.loadPanel();
            });
            this.loadPanel();
        }
    }

    followUpTypeOptions = FollowUpTypeOptions;
    purposeOptions = PurposeOptions;

    scheduleDialogVisible = signal(false);
    isFollowUpDone = signal(false);
    selectedSchedule: any;

    // ── Filters ──────────────────────────────────────────────────────────────
    selectedQueue = signal<'new' | 'today' | 'overdue' | 'tomorrow' | 'all'>('today');
    selectedFilter = signal<'today' | 'tomorrow' | 'all'>('today');
    showOverdueOnly = signal(false);
    searchText = signal('');
    selectedSellerId = signal<number | null>(null);
    selectedProductPersonId = signal<number | null>(null);
    selectedBranchId = signal<number | null>(null);

    /** True when the current user can see all sellers (supervisor / manager). */
    isSupervisor = computed(() => {
        const roles = this.userRoleStore.roles();
        // Seller is Dept 2, AccessLevel 1. Everyone else is a supervisor for this purpose.
        return !roles?.some((r: any) => r?.role?.accessLevel === 1 && r?.role?.departmentId === DepartmentEnum.Sales);
    });

    /** Same rule as the lead list: only people allowed to follow up may see a client's phone number. */
    canCall = computed(() => this.menuStore.hasPermission(ContentKeyEnum.LeadFollowUp, PermissionEnum.Write));

    /** Tooltip for the call icon of a lead follow-up: the phone number for permitted users, nothing for others. */
    callTip(followUp: any): string | null {
        if (!this.canCall()) return null;
        return followUp?.lead?.phone || followUp?.lead?.clientInformation?.phone || null;
    }

    /** Product follow-ups: the property team's own staff only see what they created; everyone else sees all. */
    seesAllProducts = computed(() => {
        const roles = this.userRoleStore.roles();
        return !roles?.some((r: any) => r?.role?.departmentId === DepartmentEnum.Product && (r?.role?.accessLevel ?? 9) <= 2);
    });

    /** The branch filter is only for people who see every follow-up of this kind. */
    showBranchFilter = computed(() => (this.isLeadFollowUp ? this.isSupervisor() : this.seesAllProducts()));
    branchOptions = computed(() => this.masterDataStore.items().branches.map((b) => ({ label: b.name ?? `Branch #${b.id}`, value: b.id })));

    /** Seller options for the filter dropdown. */
    sellerOptions = computed(() =>
        this.usersStore
            .users()
            .filter((u: any) => u.user?.isActive !== false && u.roles?.some((r: any) => r?.role?.departmentId === DepartmentEnum.Sales && r?.role?.accessLevel === 1))
            .map((u: any) => ({ label: u.user.name, value: u.user.id }))
    );

    /** Product persons only (Product dept, access level 2 — same rule as the DC form); data collectors (level 1) are not listed. */
    productPersonOptions = computed(() =>
        this.usersStore
            .users()
            .filter((u: any) => u.user?.isActive !== false && u.roles?.some((r: any) => r?.role?.departmentId === DepartmentEnum.Product && r?.role?.accessLevel === 2))
            .map((u: any) => ({ label: u.user.name, value: u.user.id }))
    );

    // ── Follow-up history popup ──────────────────────────────────────────────
    historyDialogVisible = signal(false);
    historyLoading = signal(false);
    historyItems = signal<any[]>([]);
    historyTitle = signal<string>('');
    historyLead = signal<any>(null);
    historyProduct = signal<any>(null);
    historyHighlightLoading = signal(false);
    historyFollowUp = signal<any>(null);
    mediaUrl = (filename: string) => `${environment.mediaUrl}/${filename}`;

    // ── Sold Out / Junk confirm ──────────────────────────────────────────────
    soldOutConfirmVisible = signal(false);
    isSoldOutSaving = signal(false);

    junkConfirmVisible = signal(false);
    junkRemark = signal('');
    isJunkSaving = signal(false);

    // ── Full remark popup ────────────────────────────────────────────────────
    remarkDialogVisible = signal(false);
    selectedRemark = signal('');

    // ── Chat thread helpers ──────────────────────────────────────────────────
    private threadEl?: ElementRef<HTMLElement>;
    private historyRequest = 0;

    @ViewChild('thread') set threadRef(el: ElementRef<HTMLElement> | undefined) {
        this.threadEl = el;
        this.scrollThreadToEnd();
    }

    private scrollThreadToEnd(): void {
        setTimeout(() => {
            const el = this.threadEl?.nativeElement;
            if (el) el.scrollTop = el.scrollHeight;
        }, 80);
    }

    userName(id: number | null | undefined): string {
        if (!id) return '';
        return this.usersStore.users().find((u: any) => u?.user?.id === id)?.user?.name ?? '';
    }

    initials(name: string | null | undefined): string {
        const parts = (name || '').trim().split(/\s+/).filter(Boolean);
        return ((parts[0]?.[0] ?? '') + (parts.length > 1 ? parts[parts.length - 1][0] : '')).toUpperCase() || '?';
    }

    typeLabel(type: number | string): string {
        return this.followUpTypeOptions.find((o) => o.value === String(type))?.label ?? 'Follow-up';
    }

    leadStageOption(status: number | null | undefined): any {
        return LeadSteps.find((step) => step.value === Number(status)) ?? LeadSteps.find((step) => step.value === 3);
    }

    leadStageLabel(status: number | null | undefined): string {
        return this.leadStageOption(status)?.label ?? 'New Lead';
    }

    productStageOption(followUp: any): any {
        const status = Number(followUp?.currentStage ?? followUp?.product?.currentStage);
        return Steps.find((step) => step.value === status) ?? { label: this.productStageLabel(followUp), icon: 'pi pi-list', color: '#64748b' };
    }

    copyId(value: number | string | null | undefined, label: string): void {
        if (value == null || !navigator.clipboard) return;
        navigator.clipboard.writeText(String(value)).then(() =>
            this.messageService.add({ severity: 'success', summary: 'Copied', detail: `${label} copied to clipboard` })
        );
    }

    productStageLabel(followUp: any): string {
        const product = followUp?.product ?? {};
        const activities = product.productOnboardActivities ?? product.activities ?? [];
        const latest = activities.length ? [...activities].sort((a: any, b: any) => (b.createdAt ?? b.CreatedAt ?? 0) - (a.createdAt ?? a.CreatedAt ?? 0))[0] : null;
        const directLabel = product.currentStageLabel ?? followUp.currentStageLabel;
        if (directLabel) return directLabel;
        const status = product.currentStage ?? followUp.currentStage ?? product.lastStatus?.status ?? product.lastStatus?.Status ?? product.lastStatus ?? product.latestStatus ?? latest?.status ?? latest?.Status;
        return Steps.find((step) => step.value === Number(status))?.label ?? '';
    }

    // ── Advance the current lead/property step directly from the dashboard ──
    stageDialogVisible = signal(false);
    stageSaving = signal(false);
    stageTarget = signal<any>(null);
    stageOptions = signal<{ label: string; value: number }[]>([]);
    selectedStage = signal<number | null>(null);

    openAdvanceStage(followUp: any): void {
        this.stageTarget.set(followUp);
        const leadId = Number(followUp?.leadId || followUp?.lead?.id);
        if (this.isLeadFollowUp) {
            const current = Number(followUp?.lead?.latestStatus ?? followUp?.lead?.latestLeadActivity?.status ?? followUp?.latestStatus);
            const next = this.nextLeadStage(current);
            if (!leadId || next == null) {
                this.messageService.add({ severity: 'info', summary: 'No next step', detail: 'This lead has no available next pipeline step.' });
                return;
            }
            // Use the same stage-specific forms as the lead to-do list. Do not write a
            // bare activity from the dashboard because KYC and progress need form data.
            this.openLeadNextStep(leadId, current);
            return;
        }

        const propertyId = Number(followUp?.propertyId || followUp?.product?.id || followUp?.product?.propertyId);
        const current = Number(followUp?.currentStage ?? followUp?.product?.currentStage ?? 0);
        if (!propertyId) {
            this.messageService.add({ severity: 'error', summary: 'Missing property', detail: 'The property id is not available for this follow-up.' });
            return;
        }
        const next = this.nextProductStage(current);
        if (next == null) {
            this.messageService.add({ severity: 'info', summary: 'No next step', detail: 'This property has no available next onboarding step.' });
            return;
        }
        // Use the same step-specific product forms as the product to-do list.
        this.openProductNextStep(propertyId, next);
    }

    private nextProductStage(status: number): number | null {
        switch (status) {
            case ProductOnboardStatus.DataCollect:
            case ProductOnboardStatus.ApproveForListing: return ProductOnboardStatus.AddFeatureAndAmenities;
            case ProductOnboardStatus.AddFeatureAndAmenities: return ProductOnboardStatus.AddPricingAndCommission;
            case ProductOnboardStatus.AddPricingAndCommission: return ProductOnboardStatus.VisualDone;
            case ProductOnboardStatus.VisualDone: return ProductOnboardStatus.MouDone;
            case ProductOnboardStatus.MouDone: return ProductOnboardStatus.OnboardRequest;
            case ProductOnboardStatus.OnboardRequest: return ProductOnboardStatus.ApproveOnboard;
            default: return null;
        }
    }

    private nextLeadStage(status: number): number | null {
        switch (status) {
            case LeadActivityStatus.Assign:
            case LeadActivityStatus.Transfer: return LeadActivityStatus.KYC;
            case LeadActivityStatus.KYC: return LeadActivityStatus.Prospect;
            case LeadActivityStatus.Prospect: return LeadActivityStatus.HighProspect;
            case LeadActivityStatus.HighProspect: return LeadActivityStatus.Token;
            case LeadActivityStatus.Token: return LeadActivityStatus.Registration;
            default: return null;
        }
    }

    private openLeadNextStep(leadId: number, currentStatus: number): void {
        const nextStatus = this.nextLeadStage(currentStatus);
        if (nextStatus == null) return;
        const config = { closable: false, data: { leadId, status: nextStatus } };
        if (currentStatus === LeadActivityStatus.Assign || currentStatus === LeadActivityStatus.Transfer) {
            this.leadService.find(String(leadId)).subscribe({
                next: (res: any) => {
                    const lead = res?.data ?? res;
                    const ref = this.dialogService.open(LeadKyc, { closable: false, data: { lead } });
                    ref?.onClose.subscribe(() => this.loadPanel());
                },
                error: (err) => this.messageService.add({ severity: 'error', summary: 'Unable to open KYC', detail: err?.error?.message ?? 'Lead details could not be loaded.' })
            });
            return;
        }
        const ref = this.dialogService.open(LeadProgress, config);
        ref?.onClose.subscribe(() => this.loadPanel());
    }

    private openProductNextStep(propertyId: number, status: number): void {
        const config = { closable: false, data: { propertyId } };
        const ref = status <= ProductOnboardStatus.ApproveForListing
            ? this.dialogService.open(FeatureAndAmenities, config)
            : status === ProductOnboardStatus.AddFeatureAndAmenities
                ? this.dialogService.open(PriceAndCommission, config)
                : status === ProductOnboardStatus.AddPricingAndCommission
                    ? this.dialogService.open(PropertyMedia, config)
                    : status === ProductOnboardStatus.VisualDone
                        ? this.dialogService.open(PropertyMou, config)
                        : status === ProductOnboardStatus.MouDone
                            ? this.dialogService.open(OnboardRequest, config)
                            : status === ProductOnboardStatus.OnboardRequest
                                ? this.dialogService.open(OnboardApprove, config)
                                : null;
        ref?.onClose.subscribe(() => this.dashboardStore.load());
    }

    saveAdvanceStage(): void {
        const target = this.stageTarget();
        const status = this.selectedStage();
        if (!target || status == null) return;
        const currentStatus = this.isLeadFollowUp
            ? Number(target?.lead?.latestStatus ?? target?.lead?.latestLeadActivity?.status ?? target?.latestStatus)
            : Number(target?.currentStage ?? target?.product?.currentStage ?? 0);
        const nextStatus = this.isLeadFollowUp ? this.nextLeadStage(currentStatus) : this.nextProductStage(currentStatus);
        if (nextStatus == null || status !== nextStatus) return;
        this.stageSaving.set(true);
        const request = this.isLeadFollowUp
            ? this.leadService.onProgress({ lead_id: Number(target.leadId || target.lead?.id), status, remarks: 'Stage advanced from dashboard' })
            : this.productService.addOnboardActivity({ productIds: [Number(target.propertyId || target.product?.id || target.product?.propertyId)], status });
        request.subscribe({
            next: (res: any) => {
                this.stageSaving.set(false);
                if (res?.success !== false) {
                    this.stageDialogVisible.set(false);
                    this.historyDialogVisible.set(false);
                    this.messageService.add({ severity: 'success', summary: 'Stage updated', detail: 'The next step was saved.' });
                    this.isLeadFollowUp ? this.loadPanel() : this.dashboardStore.load();
                } else {
                    this.messageService.add({ severity: 'error', summary: 'Update failed', detail: res?.message ?? 'Could not update the stage.' });
                }
            },
            error: (err) => {
                this.stageSaving.set(false);
                this.messageService.add({ severity: 'error', summary: 'Update failed', detail: err?.error?.message ?? 'Could not update the stage.' });
            }
        });
    }

    typeIcon(type: number | string): string {
        switch (String(type)) {
            case '1': return 'pi-phone';
            case '2': return 'pi-users';
            case '3': return 'pi-map-marker';
            case '4': return 'pi-image';
            default: return 'pi-comment';
        }
    }

    sameDay(a: number, b: number): boolean {
        return new Date(a).toDateString() === new Date(b).toDateString();
    }

    isOpened(item: any): boolean {
        const f = this.historyFollowUp();
        return !!f?.id && f.id === item?.id && !item?.isCompleted;
    }

    historyPhone = computed<string>(() => {
        if (this.isLeadFollowUp) return this.historyLead()?.clientInformation?.phone ?? this.historyFollowUp()?.lead?.clientInformation?.phone ?? this.historyFollowUp()?.lead?.phone ?? '';
        const p = this.historyProduct();
        const f = this.historyFollowUp()?.product;
        return p?.sellerPhone || p?.referrerPhone || f?.sellerPhone || f?.referrerPhone || '';
    });

    isImage(file: string): boolean {
        return /\.(jpg|jpeg|png|gif)$/i.test(file);
    }

    historyStatus(item: any): 'Completed' | 'Missed' | 'Upcoming' {
        if (item?.isCompleted) return 'Completed';
        return item?.followUpDate < this.currentDateTime ? 'Missed' : 'Upcoming';
    }

    historySeverity(item: any): 'success' | 'danger' | 'info' {
        const status = this.historyStatus(item);
        return status === 'Completed' ? 'success' : status === 'Missed' ? 'danger' : 'info';
    }

    productAddress(product: any): string {
        if (!product) return '—';
        const parts: string[] = [];
        if (product.houseNo) parts.push(`House ${product.houseNo}`);
        if (product.road) parts.push(`Road ${product.road}`);
        if (product.areaName) parts.push(product.areaName);
        if (product.cityName) parts.push(product.cityName);
        if (product.zoneName) parts.push(product.zoneName);
        return parts.length ? parts.join(', ') : '—';
    }

    requirementAddress(req: any): string {
        if (!req) return '—';
        const parts = [req.areaName, req.cityName, req.zone].filter((p) => p && String(p).trim().length);
        return parts.length ? parts.join(', ') : '—';
    }

    budgetRange(req: any): string {
        if (!req) return '—';
        if (req.minBudget && req.maxBudget) return `${req.minBudget} – ${req.maxBudget}`;
        return req.minBudget || req.maxBudget || '—';
    }

    sizeRange(req: any): string {
        if (!req) return '—';
        if (req.minSize && req.maxSize) return `${req.minSize} – ${req.maxSize}`;
        return req.minSize || req.maxSize || '—';
    }

    users = this.usersStore.users();

    // ── Product follow-ups (product mode still uses dashboardStore) ─────────
    /** Product follow-ups after the branch / product-person / search filters, before the tab's date rule. */
    private productBase = computed(() => {
        let filtered: any[] = this.dashboardStore.data()?.productFollowUps ?? [];
        const branch = this.selectedBranchId();
        if (branch) filtered = filtered.filter((f: any) => f.product?.branchId === branch);
        const productPerson = this.selectedProductPersonId();
        if (productPerson) filtered = filtered.filter((f: any) => f.product?.productPersonId === productPerson || f.product?.productPerson?.id === productPerson || f.createdBy === productPerson);
        const term = this.searchText().trim().toLowerCase();
        if (term) {
            filtered = filtered.filter((f: any) => [f.product?.sellerName, f.product?.referrerName, f.product?.sellerPhone, f.product?.referrerPhone, f.product?.propertyId, f.propertyId, f.remarks].some((v) => String(v ?? '').toLowerCase().includes(term)) || phoneMatches(f.product?.sellerPhone, term) || phoneMatches(f.product?.referrerPhone, term));
        }
        return filtered;
    });

    /** One date rule per tab, shared by the list and its count. Overdue = earlier days; Today = whole day incl. slots already passed. */
    private productInQueue(f: any, queue: string, b: { todayStart: number; todayEnd: number; tomorrowStart: number; tomorrowEnd: number }): boolean {
        const fDate = new Date(f.followUpDate).getTime();
        if (queue === 'overdue') return fDate < b.todayStart && !f.isCompleted;
        if (queue === 'today') return fDate >= b.todayStart && fDate <= b.todayEnd && !f.isCompleted;
        if (queue === 'tomorrow') return fDate >= b.tomorrowStart && fDate <= b.tomorrowEnd;
        return true;
    }

    private dayBounds() {
        const now = new Date();
        const todayStart = new Date(now.getFullYear(), now.getMonth(), now.getDate()).getTime();
        const todayEnd = todayStart + 24 * 60 * 60 * 1000 - 1;
        return { todayStart, todayEnd, tomorrowStart: todayEnd + 1, tomorrowEnd: todayEnd + 24 * 60 * 60 * 1000 };
    }

    filteredProductFollowUps = computed(() => {
        const queue = this.selectedQueue();
        const bounds = this.dayBounds();
        return this.productBase().filter((f: any) => this.productInQueue(f, queue, bounds) && (!this.showOverdueOnly() || this.productInQueue(f, 'overdue', bounds)));
    });

    // ── The number on every tab ─────────────────────────────────────────────
    /** Lead mode: counted by the server with the same query each tab lists. */
    private leadCounts = signal<Record<'new' | 'overdue' | 'today' | 'tomorrow' | 'all', number>>({ new: 0, overdue: 0, today: 0, tomorrow: 0, all: 0 });

    tabCounts = computed(() => {
        if (this.isLeadFollowUp) return this.leadCounts();
        const bounds = this.dayBounds();
        const base = this.productBase();
        const n = (q: string) => base.filter((f: any) => this.productInQueue(f, q, bounds)).length;
        return { new: 0, overdue: n('overdue'), today: n('today'), tomorrow: n('tomorrow'), all: n('all') };
    });

    // ── The items shown in the carousel ─────────────────────────────────────
    filteredFollowUps = computed(() => (this.isLeadFollowUp ? this.panelItems() : this.filteredProductFollowUps()));

    constructor() {
        this.usersStore.load();
        effect(() => {
            this.users = this.usersStore.users();
        });
    }

    // ── Panel API (lead mode only) ────────────────────────────────────────────
    loadPanel(refreshCounts = true): void {
        if (refreshCounts) this.loadCounts();
        this.panelLoading.set(true);
        this.leadService
            .getFollowUpsPanel({
                range: this.selectedFilter(),
                queue: this.selectedQueue(),
                overdue: this.showOverdueOnly(),
                sellerId: this.selectedSellerId(),
                search: this.searchText() || null,
                branchId: this.selectedBranchId()
            })
            .subscribe({
                next: (res: any) => {
                    this.panelLoading.set(false);
                    this.panelItems.set(res?.data ?? []);
                },
                error: () => {
                    this.panelLoading.set(false);
                    // Fallback to dashboardStore data on error
                    const fallback = this.dashboardStore.data()?.leadFollowUps ?? [];
                    this.panelItems.set(fallback);
                }
            });
    }

    /** Refreshes the tab numbers; they follow the seller / branch / search filters but not the selected tab. */
    private loadCounts(): void {
        this.leadService
            .getFollowUpsPanelCounts({ sellerId: this.selectedSellerId(), search: this.searchText() || null, branchId: this.selectedBranchId() })
            .subscribe({
                next: (res: any) => {
                    if (res?.data) this.leadCounts.set({ new: 0, overdue: 0, today: 0, tomorrow: 0, all: 0, ...res.data });
                },
                error: () => {} // keep the previous numbers; the list itself still loads
            });
    }

    onQueueChange(queue: 'new' | 'today' | 'overdue' | 'tomorrow' | 'all'): void {
        this.selectedQueue.set(queue);
        this.showOverdueOnly.set(queue === 'overdue');
        if (queue === 'today' || queue === 'tomorrow' || queue === 'all') this.selectedFilter.set(queue);
        if (this.isLeadFollowUp) this.loadPanel(false); // the tab numbers don't depend on the selected tab
    }

    onFilterChange(filter: 'today' | 'tomorrow' | 'all'): void {
        this.onQueueChange(filter);
    }

    onOverdueToggle(): void {
        this.onQueueChange(this.selectedQueue() === 'overdue' ? 'today' : 'overdue');
    }

    onBranchChange(): void {
        if (this.isLeadFollowUp) this.loadPanel();
    }

    onSellerChange(): void {
        if (this.isLeadFollowUp) this.loadPanel();
    }

    onProductPersonChange(): void {
        // Product follow-ups are already loaded with the dashboard payload; filtering is local.
        this.selectedQueue.set(this.selectedQueue());
    }

    onSearchInput(value: string): void {
        this.searchText.set(value);
        this.searchSubject.next(value);
    }

    onCall(phone: string): void {
        if (phone) window.location.href = `tel:${phone}`;
    }

    openRemarkDialog(remark: string) {
        if (!remark) return;
        this.selectedRemark.set(remark);
        this.remarkDialogVisible.set(true);
    }

    onCompleteSchedule(schedule: any) {
        this.selectedSchedule = schedule;
        this.scheduleDialogVisible.set(true);
        this.isFollowUpDone.set(true);
    }

    onScheduleUpdated() {
        if (this.isLeadFollowUp) this.loadPanel();
        else this.dashboardStore.load();
    }

    // ── Follow-up history popup ──────────────────────────────────────────────
    viewHistory(followUp: any): void {
        this.historyItems.set([]);
        this.historyLead.set(null);
        this.historyProduct.set(null);
        this.historyFollowUp.set(followUp);
        this.historyDialogVisible.set(true);
        this.historyLoading.set(true);
        this.historyHighlightLoading.set(true);
        this.currentDateTime = Date.now();
        const req = ++this.historyRequest;

        if (this.isLeadFollowUp) {
            const leadId = followUp.leadId || followUp.lead?.id || followUp.lead_id;
            this.historyTitle.set(followUp?.lead?.clientName || followUp?.lead?.clientInformation?.fullName || 'Lead Follow-up History');

            this.leadService.getDetails(leadId).subscribe({
                next: (res: any) => {
                    if (req !== this.historyRequest) return;
                    this.historyLoading.set(false);
                    this.historyHighlightLoading.set(false);
                    const schedules = res?.data?.schedules ?? res?.data?.Schedules ?? [];
                    this.historyItems.set([...schedules].sort((a, b) => (a.followUpDate ?? 0) - (b.followUpDate ?? 0)));
                    this.scrollThreadToEnd();
                    this.historyLead.set(res?.data?.lead ?? null);
                },
                error: () => {
                    this.historyLoading.set(false);
                    this.historyHighlightLoading.set(false);
                    this.historyItems.set([]);
                }
            });
        } else {
            const propertyId = followUp.propertyId || followUp.product?.id || followUp.product?.propertyId;
            this.historyTitle.set(followUp?.product?.sellerName ?? followUp?.product?.referrerName ?? 'Product Follow-up History');

            this.productService.getBasicInfoFull(propertyId).subscribe({
                next: (res) => {
                    if (req !== this.historyRequest) return;
                    this.historyHighlightLoading.set(false);
                    this.historyProduct.set(res?.success ? res.data : null);
                },
                error: () => {
                    this.historyHighlightLoading.set(false);
                    this.historyProduct.set(null);
                }
            });

            this.productService.getFollowUpHistory(propertyId).subscribe({
                next: (res) => {
                    if (req !== this.historyRequest) return;
                    this.historyLoading.set(false);
                    const schedules = res?.data ?? [];
                    this.historyItems.set([...schedules].sort((a: any, b: any) => (a.followUpDate ?? 0) - (b.followUpDate ?? 0)));
                    this.scrollThreadToEnd();
                },
                error: () => {
                    this.historyLoading.set(false);
                    this.historyItems.set([]);
                }
            });
        }
    }

    /** Lead details: the same window the to-do list opens. */
    openLeadDetails(followUp: any): void {
        const leadId = followUp?.leadId || followUp?.lead?.id || followUp?.lead_id;
        if (!leadId) return;
        const ref = openLeadOverview(this.dialogService, leadId);
        ref?.onClose.subscribe(() => this.loadPanel());
    }

    closeHistory(): void {
        this.historyDialogVisible.set(false);
    }

    markDoneFromHistory(): void {
        const followUp = this.historyFollowUp();
        if (!followUp) return;
        this.historyDialogVisible.set(false);
        this.onCompleteSchedule(followUp);
    }

    // ── Product: Sold Out ──────────────────────────────────────────────────────
    private resolveProductId(): number | null {
        const followUp = this.historyFollowUp();
        const id = followUp?.propertyId || followUp?.product?.id || followUp?.product?.propertyId;
        return id ? Number(id) : null;
    }

    confirmSoldOut(): void {
        this.soldOutConfirmVisible.set(true);
    }

    soldOutProduct(): void {
        const productId = this.resolveProductId();
        if (!productId) return;
        this.isSoldOutSaving.set(true);
        const payload: OnboardActivity = { productIds: [productId], status: ProductOnboardStatus.SoldOut };
        this.productService.addOnboardActivity(payload).subscribe({
            next: (res: any) => {
                this.isSoldOutSaving.set(false);
                if (res.success) {
                    this.messageService.add({ severity: 'success', summary: 'Success', detail: 'Property marked Sold Out' });
                    this.soldOutConfirmVisible.set(false);
                    this.historyDialogVisible.set(false);
                    this.dashboardStore.load();
                } else {
                    this.messageService.add({ severity: 'error', summary: 'Error', detail: res.data || 'Action failed' });
                }
            },
            error: (err) => {
                this.isSoldOutSaving.set(false);
                this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Something went wrong' });
            }
        });
    }

    // ── Lead: Move to Junk ────────────────────────────────────────────────────
    private resolveLeadId(): number | null {
        const followUp = this.historyFollowUp();
        const id = followUp?.leadId || followUp?.lead?.id || followUp?.lead_id;
        return id ? Number(id) : null;
    }

    confirmJunk(): void {
        this.junkRemark.set('');
        this.junkConfirmVisible.set(true);
    }

    junkLeadFromHistory(): void {
        const leadId = this.resolveLeadId();
        if (!leadId || !this.junkRemark()) return;
        this.isJunkSaving.set(true);
        const payload: LeadProgressRequest = {
            lead_id: leadId,
            status: LeadActivityStatus.Junk,
            remarks: this.junkRemark()
        };
        // A real (not SLA placeholder) open follow-up must be completed first, using the junk reason as its note.
        const followUp = this.historyFollowUp();
        const scheduleId = followUp && !followUp.isSlaMissed && !followUp.isCompleted ? followUp.id : null;
        let complete$: Observable<any> = of({ success: true });
        if (scheduleId) {
            const formData = new FormData();
            formData.append('id', String(scheduleId));
            formData.append('completed_note', this.junkRemark());
            // junk: the visit may not have happened, so the API must not ask for visited products
            formData.append('closing_as_junk', 'true');
            complete$ =this.leadService.completeSchedule(formData);
        }
        complete$.pipe(switchMap((done: any) => (done?.success === false ? of(done) : this.leadService.onProgress(payload)))).subscribe({
            next: (res: any) => {
                this.isJunkSaving.set(false);
                if (res.success) {
                    this.messageService.add({ severity: 'success', summary: 'Success', detail: 'Lead moved to Junk' });
                    this.junkConfirmVisible.set(false);
                    this.historyDialogVisible.set(false);
                    this.loadPanel();
                } else {
                    this.messageService.add({ severity: 'error', summary: 'Error', detail: res.data || res.message || 'Action failed' });
                }
            },
            error: (err) => {
                this.isJunkSaving.set(false);
                this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Something went wrong' });
            }
        });
    }

    onNavigate(followUp: any) {
        if (!this.isLeadFollowUp) return;
        const id = followUp.leadId || followUp.lead?.id || followUp.lead_id;
        // The lead list is split into Sell / Rent / Land, so open the tab the lead belongs to.
        const purpose = followUp.lead?.purpose?.toString() || followUp.lead?.clientRequirment?.purpose?.toString() || followUp.lead?.clientRequirement?.purpose?.toString() || '1';
        let path = '/lead/follow-up';
        if (followUp.lead?.latestLeadActivity?.status === 10 || followUp.lead?.status === 10 || followUp.lead?.latestStatus === 10) {
            path = '/lead/junk';
        }
        this.router.navigate([path], { queryParams: { search: id, status: 0, purpose } });
    }
}
