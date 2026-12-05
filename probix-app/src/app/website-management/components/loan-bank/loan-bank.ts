import { Component, inject, OnInit, ViewChild } from '@angular/core';
import { PageGuideComponent } from '@/shared/components/page-guide/page-guide';
import { ImageUpload } from '@/shared/components/image-upload/image-upload';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { MessageService, ConfirmationService } from 'primeng/api';
import { Table, TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { ToolbarModule } from 'primeng/toolbar';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { InputNumberModule } from 'primeng/inputnumber';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { ToastModule } from 'primeng/toast';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { TagModule } from 'primeng/tag';
import { LoanBankService } from '../../services/loan.service';
import { WebsiteUploadService } from '../../services/website-upload.service';
import { LoanBank as ILoanBank, LoanBankRequest } from '../../models/website.model';
import { MenuStore } from '@/store/user/menu.store';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { environment } from '@/environments/environment';

@Component({
    selector: 'app-loan-bank',
    imports: [PageGuideComponent, ImageUpload, CommonModule, ReactiveFormsModule, TableModule, ButtonModule, ToolbarModule, DialogModule, InputTextModule, InputNumberModule, ToggleSwitchModule, ToastModule, ConfirmDialogModule, IconFieldModule, InputIconModule, TagModule],
    providers: [MessageService, ConfirmationService],
    templateUrl: './loan-bank.html'
})
export class LoanBank implements OnInit {
    menuStore = inject(MenuStore);
    contentKeyEnum = ContentKeyEnum;
    permissionEnum = PermissionEnum;
    mediaUrl = environment.mediaUrl;

    @ViewChild('dt') dt!: Table;

    items: ILoanBank[] = [];
    loading = false;
    uploading = false;

    itemDialog = false;
    itemForm!: FormGroup;
    isEditMode = false;
    currentEditId?: number;

    constructor(
        private service: LoanBankService,
        private uploadService: WebsiteUploadService,
        private fb: FormBuilder,
        private messageService: MessageService,
        private confirmationService: ConfirmationService
    ) {
        this.createForm();
    }

    ngOnInit(): void {
        this.loadItems();
    }

    createForm() {
        this.itemForm = this.fb.group({
            bank_name: ['', [Validators.required, Validators.maxLength(255)]],
            logo: [''],
            interest_rate: [''],
            max_loan_amount: [''],
            max_tenure: [''],
            processing_fee: [''],
            rate_min: [null],
            rate_max: [null],
            max_ltv_percent: [null],
            tenure_years: [null],
            source: [''],
            website_url: [''],
            serial_no: [1],
            status: [true]
        });
    }

    loadItems() {
        this.loading = true;
        this.service.getAll().subscribe({
            next: (res) => {
                this.items = res.success && res.data ? res.data : [];
                this.loading = false;
            },
            error: () => {
                this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load Loan Banks' });
                this.loading = false;
            }
        });
    }

    onGlobalFilter(table: Table, event: Event) {
        table.filterGlobal((event.target as HTMLInputElement).value, 'contains');
    }

    onFileSelect(event: Event) {
        const input = event.target as HTMLInputElement;
        const file = input.files?.[0];
        if (!file) return;
        this.uploading = true;
        this.uploadService.upload(file).subscribe({
            next: (res) => {
                this.uploading = false;
                if (res.success && res.data) this.itemForm.patchValue({ logo: res.data.url });
            },
            error: () => (this.uploading = false)
        });
    }

    imageUrl(path?: string | null): string {
        return path ? `${this.mediaUrl}/${path}` : '';
    }

    openNew() {
        this.isEditMode = false;
        this.currentEditId = undefined;
        this.itemForm.reset({ serial_no: 1, status: true });
        this.itemDialog = true;
    }

    editItem(item: ILoanBank) {
        this.isEditMode = true;
        this.currentEditId = item.id;
        this.itemForm.patchValue({
            bank_name: item.bank_name,
            logo: item.logo ?? '',
            interest_rate: item.interest_rate ?? '',
            max_loan_amount: item.max_loan_amount ?? '',
            max_tenure: item.max_tenure ?? '',
            processing_fee: item.processing_fee ?? '',
            rate_min: item.rate_min ?? null,
            rate_max: item.rate_max ?? null,
            max_ltv_percent: item.max_ltv_percent ?? null,
            tenure_years: item.tenure_years ?? null,
            source: item.source ?? '',
            website_url: item.website_url ?? '',
            serial_no: item.serial_no ?? 1,
            status: item.status
        });
        this.itemDialog = true;
    }

    deleteItem(item: ILoanBank) {
        this.confirmationService.confirm({
            message: `Are you sure you want to delete <strong>${item.bank_name}</strong>?`,
            header: 'Delete Bank',
            icon: 'pi pi-exclamation-triangle',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => {
                this.service.delete(item.id).subscribe({
                    next: (res) => {
                        if (res?.success !== false) {
                            this.messageService.add({ severity: 'success', summary: 'Deleted', detail: 'Bank removed.', life: 3000 });
                            this.loadItems();
                        } else {
                            this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Delete failed', life: 3000 });
                        }
                    },
                    error: () => this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to delete bank', life: 3000 })
                });
            }
        });
    }

    hideDialog() {
        this.itemDialog = false;
    }

    saveItem() {
        if (this.itemForm.invalid) {
            this.itemForm.markAllAsTouched();
            return;
        }

        const payload: LoanBankRequest = { ...this.itemForm.value };
        // stamp the day the rates were last confirmed (shown on the public loan page)
        if (payload.rate_min != null) payload.rates_updated_at = Date.now();

        if (this.isEditMode && this.currentEditId) {
            payload.id = this.currentEditId;
            this.service.update(payload).subscribe({
                next: (res) => {
                    if (res.success) {
                        this.messageService.add({ severity: 'success', summary: 'Updated', detail: 'Bank updated successfully.', life: 3000 });
                        this.loadItems();
                        this.hideDialog();
                    } else {
                        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Update failed. Please try again.', life: 3000 });
                    }
                },
                error: () => this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Update failed', life: 3000 })
            });
        } else {
            this.service.add(payload).subscribe({
                next: (res) => {
                    if (res.success) {
                        this.messageService.add({ severity: 'success', summary: 'Created', detail: 'Bank created successfully.', life: 3000 });
                        this.loadItems();
                        this.hideDialog();
                    } else {
                        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Creation failed. Please try again.', life: 3000 });
                    }
                },
                error: () => this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Creation failed', life: 3000 })
            });
        }
    }
}
