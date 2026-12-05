import { CommonModule } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputNumberModule } from 'primeng/inputnumber';
import { SelectModule } from 'primeng/select';
import { DatePickerModule } from 'primeng/datepicker';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { ConfirmationService, MessageService } from 'primeng/api';
import { MonthlyTargetService } from '../../services/monthly-target.service';
import { MonthlyTarget, PURPOSE_OPTIONS } from '../../models/commission.model';
import { MasterDataStore } from '@/store/master/master-data.store';
import { MenuStore } from '@/store/user/menu.store';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';

/** Purposes whose monthly target is company-wide, not per-branch (Rent = 2, Land = 3). */
const COMPANY_WIDE_PURPOSES = [2, 3];

@Component({
    selector: 'app-monthly-target-list',
    standalone: true,
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, DialogModule, InputNumberModule, SelectModule, DatePickerModule, TableModule, TagModule, ToastModule, ConfirmDialogModule],
    providers: [MessageService, ConfirmationService],
    templateUrl: './monthly-target-list.html'
})
export class MonthlyTargetList implements OnInit {
    private fb = inject(FormBuilder);
    private targetService = inject(MonthlyTargetService);
    private messageService = inject(MessageService);
    private confirmationService = inject(ConfirmationService);

    masterDataStore = inject(MasterDataStore);
    menuStore = inject(MenuStore);
    contentKeyEnum = ContentKeyEnum;
    permissionEnum = PermissionEnum;

    purposeOptions = PURPOSE_OPTIONS;
    branchOptions = computed(() => this.masterDataStore.items.branches().map((b: any) => ({ label: b.name, value: b.id })));

    items = signal<MonthlyTarget[]>([]);
    loading = signal(false);

    itemDialog = false;
    isEditMode = false;
    currentEditId?: number;

    form: FormGroup = this.fb.group({
        purpose: [1, Validators.required],
        branch_id: [null as number | null],
        target_amount: [null as number | null, [Validators.required, Validators.min(0)]],
        effective_from: [new Date(), Validators.required]
    });

    get isCompanyWide(): boolean {
        return COMPANY_WIDE_PURPOSES.includes(this.form.value.purpose);
    }

    ngOnInit() {
        this.form.get('purpose')?.valueChanges.subscribe((purpose) => {
            if (COMPANY_WIDE_PURPOSES.includes(purpose)) this.form.get('branch_id')?.setValue(null);
        });
        this.load();
    }

    load() {
        this.loading.set(true);
        this.targetService.getAll().subscribe({
            next: (res) => {
                this.loading.set(false);
                if (res.success) this.items.set(res.data || []);
            },
            error: () => this.loading.set(false)
        });
    }

    openNew() {
        this.isEditMode = false;
        this.currentEditId = undefined;
        this.form.reset({ purpose: 1, branch_id: null, target_amount: null, effective_from: new Date() });
        this.itemDialog = true;
    }

    editItem(item: MonthlyTarget) {
        this.isEditMode = true;
        this.currentEditId = item.id;
        this.form.reset({
            purpose: item.purpose,
            branch_id: item.branch_id,
            target_amount: item.target_amount,
            effective_from: new Date(item.effective_from)
        });
        this.itemDialog = true;
    }

    hideDialog() {
        this.itemDialog = false;
        this.form.reset();
    }

    saveItem() {
        if (this.form.invalid) {
            this.form.markAllAsTouched();
            return;
        }

        const value = this.form.getRawValue();
        const payload = {
            purpose: value.purpose,
            branch_id: COMPANY_WIDE_PURPOSES.includes(value.purpose) ? null : value.branch_id,
            target_amount: value.target_amount,
            effective_from: new Date(value.effective_from).getTime()
        };

        const request$ = this.isEditMode && this.currentEditId ? this.targetService.update({ ...payload, id: this.currentEditId }) : this.targetService.add(payload);

        request$.subscribe({
            next: (res) => {
                if (res.success) {
                    this.messageService.add({ severity: 'success', summary: 'Saved', detail: `Monthly target ${this.isEditMode ? 'updated' : 'added'} successfully` });
                    this.hideDialog();
                    this.load();
                } else {
                    this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Save failed' });
                }
            },
            error: (err) => this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Save failed' })
        });
    }

    toggleActive(item: MonthlyTarget) {
        this.targetService.toggleActive(item.id).subscribe({
            next: (res) => {
                if (res.success) this.load();
                else this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Update failed' });
            }
        });
    }

    deleteItem(item: MonthlyTarget) {
        this.confirmationService.confirm({
            message: `Delete this monthly target?`,
            header: 'Confirm Delete',
            icon: 'pi pi-exclamation-triangle',
            accept: () => {
                this.targetService.delete(item.id).subscribe({
                    next: (res) => {
                        if (res.success) {
                            this.messageService.add({ severity: 'success', summary: 'Deleted', detail: 'Monthly target deleted' });
                            this.load();
                        } else {
                            this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Delete failed' });
                        }
                    },
                    error: (err) => this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Delete failed' })
                });
            }
        });
    }

    purposeLabel(purpose: number): string {
        return this.purposeOptions.find((o) => o.value === purpose)?.label || String(purpose);
    }

    scopeLabel(item: MonthlyTarget): string {
        return item.branch_id ? item.branch?.name || `Branch #${item.branch_id}` : 'Company-wide';
    }
}
