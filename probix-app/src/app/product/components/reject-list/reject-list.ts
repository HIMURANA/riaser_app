import { TEXT_OR_PHONE } from '@/shared/utils/phone';
import { Component, computed, effect, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { httpResource } from '@angular/common/http';
import { RouterModule } from '@angular/router';

import { MenuItem, MessageService } from 'primeng/api';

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
import { Select, SelectChangeEvent } from 'primeng/select';
import { TooltipModule } from 'primeng/tooltip';
import { DialogModule } from 'primeng/dialog';
import { SplitButtonModule } from 'primeng/splitbutton';
import { TextareaModule } from 'primeng/textarea';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { DatePickerModule } from 'primeng/datepicker';
import { SelectButton } from 'primeng/selectbutton';

import { OptionLabelPipe } from '@/shared/pipes/option-label.pipe';
import { MouShortNamePipe } from '@/shared/pipes/mou-short-name.pipe';

import { ProductService } from '@/product/services/product.service';
import {
    ConstructionStatusOptions,
    LandOwnershipOptions,
    OnboardActivity,
    OptionItem,
    OwnershipOptions,
    ProductBasicInfo,
    ProductOnboardStatus,
    PurposeEnum,
    PurposeOptions,
    ReferrerTypeOptions,
    RegistrationStatusOptions
} from '@/product/models/product.model';
import { UserRoles } from '@/auth/auth.model';
import { UserRoleStore } from '@/store/user/user-role.store';
import { MenuStore } from '@/store/user/menu.store';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { DialogService, DynamicDialogModule, DynamicDialogRef } from 'primeng/dynamicdialog';
import { PropertyOverview } from '../property-overview/property-overview';
import { SkeletonLoader } from '@/shared/components/skeleton-loader/skeleton-loader';
import { PropertyFilter } from '@/shared/components/property-filter/property-filter';
import { applyPropertyFilter, propertyFilterState } from '@/shared/components/property-filter/property-filter.model';
import { BadgeModule } from 'primeng/badge';

const API_BASE = environment.apiBaseUrl;

@Component({
    selector: 'app-reject-list',
    imports: [
        MouShortNamePipe,
        OptionLabelPipe,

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
        DynamicDialogModule,
        BadgeModule,

        SelectButton,
        Select,

        SkeletonLoader,
        PropertyFilter
    ],
    providers: [DialogService],
    templateUrl: './reject-list.html',
    styleUrl: './reject-list.scss'
})
export class RejectList implements OnInit {
    userRoleStore = inject(UserRoleStore);
    menuStore = inject(MenuStore);

    apiUrl = (path: string) => `${API_BASE}/product/${path}`;

    ref: DynamicDialogRef | undefined;

    purposeEnum = PurposeEnum;
    permissionEnum = PermissionEnum;
    contentKeyEnum = ContentKeyEnum;

    purposeOptions = PurposeOptions;
    user: OptionItem[] = [];
    constructionStatusOptions = ConstructionStatusOptions;

    referrerDialogVisible = false;
    selectedReferrer: any = null;
    referrerTypeOptions = ReferrerTypeOptions;
    ownershipOptions = OwnershipOptions;
    landOwnershipOptions = LandOwnershipOptions;
    registrationStatusOptions = RegistrationStatusOptions;

    purpose = signal(PurposeEnum.Sell);
    status = signal(ProductOnboardStatus.RejectListing);
    dc = signal(null);

    cols: any[] = [];

    dialogVisible = false;
    isApproveMode = true; // default mode
    dialogTitle = '';
    dialogDescription = '';
    actionButtonLabel = '';

    visitedChecked = false;
    visitedAt: number | null = null;
    remarks = '';

    users = httpResource<ApiResponse<UserRoles[]>>(() => {
        return `${API_BASE}/user/list`;
    });

    productBasicInfo = httpResource<ApiResponse<ProductBasicInfo[]>>(() => {
        const params = [this.purpose() && `purpose=${this.purpose()}`, this.status() && `status=${this.status()}`, this.dc() && `dcId=${this.dc()}`].filter(Boolean).join('&');
        console.log('params :', params);

        return this.apiUrl(`basic${params ? `?${params}` : ''}`);
    });

    /** Filters from the filter drawer (area/zone, size, price, rooms, developer…); kept per page in sessionStorage. */
    filterState = propertyFilterState('rejected-listing');
    rows = computed(() => this.productBasicInfo.value()?.data ?? []);
    filteredRows = computed(() => applyPropertyFilter(this.rows(), this.filterState(), this.purpose()));

    selectedProperties: ProductBasicInfo[] = [];

    items: MenuItem[];

    constructor(
        private readonly productService: ProductService,
        private messageService: MessageService,
        public dialogService: DialogService
    ) {
        this.userRoleStore.load();
        this.menuStore.load();

        effect(() => {
            const response = this.users.value();

            if (response?.data) {
                this.user = response.data
                    .filter((u) => u.roles.find((r) => r.role.accessLevel == 1 && r.branchId == this.userRoleStore.roles()[0].branchId && r.role.departmentId == this.userRoleStore.roles()[0].role.departmentId))
                    .map((u) => ({
                        label: u.user.name,
                        value: u.user.id.toString()
                    }));
            }
        });

        this.items = [
            {
                label: 'Delete',
                command: () => {
                    this.onDelete();
                }
            }
        ];
    }

    ngOnInit(): void {}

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

    openDialog(isApprove: boolean) {
        const selectedIds = this.selectedProperties.map((p: any) => p.id);

        if (!selectedIds.length) {
            this.messageService.add({
                severity: 'warn',
                summary: 'No Selection',
                detail: 'Please select at least one product.'
            });
            return;
        }

        this.isApproveMode = isApprove;
        this.dialogTitle = isApprove ? 'Approval Confirmation' : 'Rejection Confirmation';
        this.dialogDescription = isApprove ? 'Please confirm that you want to approve the selected products.' : 'Please provide reason for rejection of the selected products.';
        this.actionButtonLabel = isApprove ? 'Approve' : 'Reject';

        this.visitedChecked = false;
        this.visitedAt = null;
        this.remarks = '';

        this.dialogVisible = true;
    }

    confirmAction() {
        const selectedIds = this.selectedProperties.map((p: any) => p.id);

        const onboardActivity: OnboardActivity = {
            productIds: selectedIds,
            status: this.isApproveMode ? ProductOnboardStatus.ApproveForListing : ProductOnboardStatus.RejectListing,
            visitedAt: this.isApproveMode && this.visitedChecked ? new Date(this.visitedAt!).getTime() : undefined,
            isPublished: this.isApproveMode ? true : false,
            remarks: this.remarks
        };

        this.productService.addOnboardActivity(onboardActivity).subscribe({
            next: (response: ApiResponse<any>) => {
                if (response.success) {
                    this.messageService.add({
                        severity: this.isApproveMode ? 'success' : 'warn',
                        summary: this.isApproveMode ? 'Approved' : 'Rejected',
                        detail: this.isApproveMode ? 'Product approved successfully!' : 'Product rejected successfully!'
                    });

                    this.dialogVisible = false;
                    this.productBasicInfo.reload();
                    this.selectedProperties = [];
                } else {
                    this.messageService.add({
                        severity: 'error',
                        summary: 'Error',
                        detail: response.data.message || 'Action failed.'
                    });
                }
            },
            error: (err) => {
                this.messageService.add({
                    severity: 'error',
                    summary: 'Error',
                    detail: err.error?.message || 'Something went wrong.'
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

    showOverviewDialog(property: ProductBasicInfo) {
        const config = { closable: false, data: { property } };

        this.ref = this.dialogService.open(PropertyOverview, config);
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
        table.filterGlobal((event.target as HTMLInputElement).value, TEXT_OR_PHONE);
    }
}
