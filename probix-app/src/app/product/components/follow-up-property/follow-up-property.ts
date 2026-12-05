import { TEXT_OR_PHONE } from '@/shared/utils/phone';
import { Component, computed, effect, inject, OnDestroy, OnInit, signal, ViewChild } from '@angular/core';
import { CommonModule } from '@angular/common';
import { httpResource } from '@angular/common/http';
import { ActivatedRoute, RouterModule } from '@angular/router';

import { ApiResponse } from '@/store/master/master.interface';
import { environment } from '@/environments/environment';
import { Skeleton } from 'primeng/skeleton';
import { MessageModule } from 'primeng/message';
import { Table, TableModule } from 'primeng/table';
import { ToolbarModule } from 'primeng/toolbar';
import { ButtonModule } from 'primeng/button';
import { TagModule } from 'primeng/tag';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { FormsModule } from '@angular/forms';
import { InputTextModule } from 'primeng/inputtext';
import { RippleModule } from 'primeng/ripple';
import { ToastModule } from 'primeng/toast';
import { Select, SelectChangeEvent, SelectModule } from 'primeng/select';
import { TooltipModule } from 'primeng/tooltip';
import { DialogModule } from 'primeng/dialog';
import { SplitButtonModule } from 'primeng/splitbutton';
import { TextareaModule } from 'primeng/textarea';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { DatePickerModule } from 'primeng/datepicker';
import { DialogService, DynamicDialogModule, DynamicDialogRef } from 'primeng/dynamicdialog';

import { OptionLabelPipe } from '@/shared/pipes/option-label.pipe';
import { MouShortNamePipe } from '@/shared/pipes/mou-short-name.pipe';

import {
    ConstructionStatusOptions,
    LandOwnershipOptions,
    OnboardActivity,
    OptionItem,
    OwnershipOptions,
    ProductBasicInfo,
    ProductOnboardStatus,
    ProductStepEnum,
    PurposeEnum,
    PurposeOptions,
    ReferrerTypeOptions,
    RegistrationStatusOptions,
    Steps
} from '@/product/models/product.model';

import { FeatureAndAmenities } from '../feature-and-amenities/feature-and-amenities';
import { StepperModule } from 'primeng/stepper';
import { SelectButtonModule } from 'primeng/selectbutton';
import { tap } from 'rxjs';
import { PriceAndCommission } from '../price-and-commission/price-and-commission';
import { PropertyMedia } from '../property-media/property-media';
import { openMediaRequestForm } from '@/media/components/media-dialogs';
import { PropertyMou } from '../property-mou/property-mou';
import { OnboardRequest } from '../onboard-request/onboard-request';
import { PropertyOverview } from '../property-overview/property-overview';
import { SkeletonLoader } from '@/shared/components/skeleton-loader/skeleton-loader';
import { PropertyFilter } from '@/shared/components/property-filter/property-filter';
import { applyPropertyFilter, propertyFilterState } from '@/shared/components/property-filter/property-filter.model';
import { UsersStore } from '@/store/user/users.store';
import { MenuStore } from '@/store/user/menu.store';
import { UserRoleStore } from '@/store/user/user-role.store';
import { UserRoles } from '@/auth/auth.model';
import { ContentKeyEnum, PermissionEnum, AccessKeyEnum } from '@/core/models/permission.model';
import { OnboardApprove } from '../onboard-approve/onboard-approve';
import { OverlayBadgeModule } from 'primeng/overlaybadge';
import { BadgeModule } from 'primeng/badge';
import { BdtAmountPipe } from '@/shared/pipes/bdt-amount.pipe';
import { UserNamePipe } from '@/shared/pipes/user-name.pipe';
import { ProductService } from '@/product/services/product.service';
import { MessageService } from 'primeng/api';
import { MasterDataStore } from '@/store/master/master-data.store';

const API_BASE = environment.apiBaseUrl;

@Component({
    selector: 'app-follow-up-property',
    imports: [
        MouShortNamePipe,
        OptionLabelPipe,
        BdtAmountPipe,
        UserNamePipe,

        CommonModule,
        RouterModule,

        TableModule,
        FormsModule,
        ButtonModule,
        RippleModule,
        ToolbarModule,
        InputTextModule,
        TagModule,
        InputIconModule,
        IconFieldModule,
        TooltipModule,
        MessageModule,
        DialogModule,
        SplitButtonModule,
        ToastModule,
        TextareaModule,
        ToggleSwitchModule,
        DatePickerModule,
        StepperModule,
        SelectModule,
        SelectButtonModule,
        DynamicDialogModule,
        BadgeModule,
        OverlayBadgeModule,

        Select,

        SkeletonLoader,
        PropertyFilter
    ],
    providers: [DialogService],
    templateUrl: './follow-up-property.html',
    styleUrl: './follow-up-property.scss'
})
export class FollowUpProperty implements OnInit, OnDestroy {
    apiUrl = (path: string) => `${API_BASE}/product/${path}`;

    masterDataStore = inject(MasterDataStore);
    userRoleStore = inject(UserRoleStore);
    usersStore = inject(UsersStore);
    menuStore = inject(MenuStore);

    route = inject(ActivatedRoute);

    @ViewChild('dt') table?: Table;

    ref: DynamicDialogRef | undefined;

    purposeEnum = PurposeEnum;
    permissionEnum = PermissionEnum;
    contentKeyEnum = ContentKeyEnum;

    isLoading = false;
    referrerDialogVisible = false;
    selectedReferrer: any = null;

    userOption: OptionItem[] = [];
    branchOptions: OptionItem[] = [];
    productPersonOptions: OptionItem[] = [];

    referrerTypeOptions = ReferrerTypeOptions;
    ownershipOptions = OwnershipOptions;
    landOwnershipOptions = LandOwnershipOptions;
    registrationStatusOptions = RegistrationStatusOptions;

    purposeOptions = PurposeOptions;
    constructionStatusOptions = ConstructionStatusOptions;

    productOnboardStatus = ProductOnboardStatus;

    purpose = signal(PurposeEnum.Sell);
    status = signal(ProductOnboardStatus.ApproveForListing);
    branch = signal(null);
    productPerson = signal(null);
    dc = signal(null);

    users: UserRoles[] = [];

    productStepEnum = ProductStepEnum;

    steps = Steps;

    first = 0;

    get stepOptions() {
        return this.steps.map((s) => ({ value: s.value.toString(), label: s.label }));
    }

    get filteredSteps() {
        return this.purpose() !== this.purposeEnum.Land ? this.steps : this.steps.filter((s) => s.value.toString() !== this.productStepEnum.Amenities.toString());
    }

    productBasicInfo = httpResource<ApiResponse<ProductBasicInfo[]>>(() => {
        const params = [
            this.purpose() && `purpose=${this.purpose()}`,
            this.status() != null && `status=${this.status()}`,
            this.dc() && `dcId=${this.dc()}`,
            this.branch() && `branch=${this.branch()}`,
            this.productPerson() && `productPerson=${this.productPerson()}`
        ]
            .filter(Boolean)
            .join('&');

        return this.apiUrl(`basic${params ? `?${params}` : ''}`);
    });

    /** Filters from the filter drawer (area/zone, size, price, rooms, developer…); kept per page in sessionStorage. */
    filterState = propertyFilterState(this.route.snapshot.routeConfig?.path || 'product');
    rows = computed(() => this.productBasicInfo.value()?.data ?? []);
    filteredRows = computed(() => applyPropertyFilter(this.rows(), this.filterState(), this.purpose()));

    selectedProperties: ProductBasicInfo[] = [];

    constructor(
        public dialogService: DialogService,
        private messageService: MessageService,
        private readonly productService: ProductService
    ) {
        // Restore paginator position + status filter from router navigation state.
        // history.state is set by add-edit-property-basic on successful update and
        // is available synchronously here — before any signal/effect or template
        // render cycle runs — making it the most reliable place to set `first`.
        const navState = history.state as { returnPage?: number; returnStatus?: number | null };
        if (navState?.returnPage != null) {
            this.first = Number(navState.returnPage) * 10;
        }
        if (navState?.returnStatus != null) {
            this.status.set(Number(navState.returnStatus));
        }

        effect(() => {
            this.branchOptions = this.masterDataStore.items().branches.map((b) => ({ label: b.name!, value: b.id.toString() }));

            this.usersStore.load();
            const users = this.usersStore.users().filter((u) => u.user?.isActive !== false);
            this.users = users;

            if (users) {
                this.userOption = users
                    .filter((u) => u.roles.find((r) => r.branchId == this.userRoleStore.roles()[0].branchId && this.menuStore.roleInPool(r.roleId, AccessKeyEnum.PoolDataCollector)))
                    .map((u) => ({
                        label: u.user.name,
                        value: u.user.id.toString()
                    }));

                this.productPersonOptions = users
                    .filter((u) => u.roles.find((r) => r.branchId == this.branch() && this.menuStore.roleInPool(r.roleId, AccessKeyEnum.PoolProductAdvisor)))
                    .map((u) => ({
                        label: u.user.name,
                        value: u.user.id.toString()
                    }));
            }
        });
    }

    ngOnInit() {
        // Subscribe to queryParams
        this.route.queryParams.subscribe((params) => {
            // Only update status when it is explicitly present in the URL
            // (e.g. widget deep-links). When returning from the edit form we
            // restore status via router state in the constructor instead, so
            // we deliberately skip this to avoid triggering an extra reload.
            if (params['status'] != null) {
                this.status.set(+params['status']);
            }

            if (params['purpose']) {
                this.purpose.set(params['purpose'].toString());
            }

            const search = params['search'];
            if (search && this.table) {
                setTimeout(() => {
                    this.table?.filterGlobal(search, TEXT_OR_PHONE);
                }, 500); // Small delay to ensure data is loaded
            }
        });
    }

    onPurposeChange(event: SelectChangeEvent): void {
        const selected = event?.value;
        if (!selected) {
            return;
        }

        this.purpose.set(selected);
    }

    onDelete() {
        // this.messageService.add({ severity: 'info', summary: 'Deleted', detail: 'Delete action coming soon!' });
    }

    remarkDialogVisible = false;
    selectedRemark = '';

    openRemarkDialog(remark: string) {
        if (!remark) return;

        this.selectedRemark = remark;
        this.remarkDialogVisible = true;
    }

    isVisableSoldOutDialog = false;
    selectedPropertyId: string | null = null;

    showSoldOutDialog(id: string) {
        this.isVisableSoldOutDialog = true;
        this.selectedPropertyId = id;
    }

    soldOut() {
        const payload: OnboardActivity = {
            productIds: [Number(this.selectedPropertyId)],
            status: ProductOnboardStatus.SoldOut
        };

        this.productService.addOnboardActivity(payload).subscribe({
            next: (res: ApiResponse<any>) => {
                if (res.success) {
                    this.messageService.add({
                        severity: 'success',
                        summary: 'Success',
                        detail: 'Property Sold Out successfully'
                    });

                    this.productBasicInfo.reload();

                    this.selectedPropertyId = null;
                    this.isVisableSoldOutDialog = false;
                } else {
                    this.messageService.add({
                        severity: 'error',
                        summary: 'Error',
                        detail: res.data || 'Action failed'
                    });
                }
            },
            error: (err) => {
                this.messageService.add({
                    severity: 'error',
                    summary: 'Error',
                    detail: err.error?.message || 'Something went wrong'
                });
            }
        });
    }

    viewReferrerInfo(property: any) {
        this.selectedReferrer = {
            referrerName: property.referrerName,
            referrerPhone: property.referrerPhone,
            referrerType: property.referrer // numeric ID, pipe will convert
        };
        this.referrerDialogVisible = true;
    }

    onCall(phone: string): void {
        if (phone) {
            window.location.href = `tel:${phone}`;
        }
    }

    exportCSV() {
        // Simple export example
        const dataStr = JSON.stringify(this.filteredRows(), null, 2);
        const blob = new Blob([dataStr], { type: 'application/json' });
        const url = window.URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url;
        a.download = 'properties.json';
        a.click();
        window.URL.revokeObjectURL(url);
    }

    getSeverity(isOccupied: boolean): string {
        return isOccupied ? 'danger' : 'success';
    }

    onGlobalFilter(table: Table, event: Event) {
        console.log('event :', event);
        table.filterGlobal((event.target as HTMLInputElement).value, TEXT_OR_PHONE);
    }

    requestShoot(property: ProductBasicInfo) {
        openMediaRequestForm(this.dialogService, undefined, { id: property.id, label: `House ${property.houseNo ?? ''}, ${property.road ?? ''}`.trim() });
    }

    showOverviewDialog(property: ProductBasicInfo) {
        const config = { closable: false, data: { property } };

        this.ref = this.dialogService.open(PropertyOverview, config);
    }

    showDialog(propertyId: number, status: ProductOnboardStatus) {
        // Always use updated status when "All"
        if (this.status() === ProductOnboardStatus.All || this.status() === ProductOnboardStatus.MouDone) {
            this.status.set(status);
        }

        // Use the latest value after possible update
        const currentStatus = this.status();
        const config = { closable: false, data: { propertyId } };

        switch (currentStatus) {
            case ProductOnboardStatus.ApproveForListing:
                this.ref = this.purpose() == this.purposeEnum.Land ? this.dialogService.open(PriceAndCommission, config) : this.dialogService.open(FeatureAndAmenities, config);
                break;

            case ProductOnboardStatus.AddFeatureAndAmenities:
                this.ref = this.dialogService.open(PriceAndCommission, config);
                break;

            case ProductOnboardStatus.AddPricingAndCommission:
                this.ref = this.dialogService.open(PropertyMedia, config);
                break;

            case ProductOnboardStatus.VisualDone:
                this.ref = this.dialogService.open(PropertyMou, config);
                break;

            case ProductOnboardStatus.MouDone:
                this.ref = this.dialogService.open(OnboardRequest, config);
                break;

            case ProductOnboardStatus.OnboardRequest:
                this.ref = this.dialogService.open(OnboardApprove, config);
                break;

            default:
                this.ref = this.dialogService.open(FeatureAndAmenities, config);
                break;
        }

        this.ref?.onClose
            .pipe(
                tap((status?: ProductOnboardStatus) => {
                    if (status) {
                        this.status.set(status);
                    }
                })
            )
            .subscribe(() => this.productBasicInfo.reload());
    }

    ngOnDestroy(): void {
        if (this.ref) {
            this.ref.close();
        }
    }
}
