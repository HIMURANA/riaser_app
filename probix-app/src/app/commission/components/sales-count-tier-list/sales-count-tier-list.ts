import { CommonModule } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputNumberModule } from 'primeng/inputnumber';
import { SelectModule } from 'primeng/select';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { ConfirmationService, MessageService } from 'primeng/api';
import { SalesCountTierService } from '../../services/sales-count-tier.service';
import { PARTICIPANT_TYPE_OPTIONS, PURPOSE_OPTIONS_WITH_ALL, SalesCountTier } from '../../models/commission.model';
import { MenuStore } from '@/store/user/menu.store';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';

@Component({
    selector: 'app-sales-count-tier-list',
    standalone: true,
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, DialogModule, InputNumberModule, SelectModule, TableModule, TagModule, ToastModule, ConfirmDialogModule],
    providers: [MessageService, ConfirmationService],
    templateUrl: './sales-count-tier-list.html'
})
export class SalesCountTierList implements OnInit {
    private fb = inject(FormBuilder);
    private tierService = inject(SalesCountTierService);
    private messageService = inject(MessageService);
    private confirmationService = inject(ConfirmationService);

    menuStore = inject(MenuStore);
    contentKeyEnum = ContentKeyEnum;
    permissionEnum = PermissionEnum;

    participantTypeOptions = PARTICIPANT_TYPE_OPTIONS;
    purposeOptionsWithAll = PURPOSE_OPTIONS_WITH_ALL;

    items = signal<SalesCountTier[]>([]);
    loading = signal(false);

    itemDialog = false;
    isEditMode = false;
    currentEditId?: number;

    form: FormGroup = this.fb.group({
        participant_type: ['SalePerson', Validators.required],
        purpose: [null as number | null],
        min_ordinal: [1, [Validators.required, Validators.min(1)]],
        max_ordinal: [null as number | null],
        percentage: [null as number | null, [Validators.required, Validators.min(0), Validators.max(100)]],
        flat_bonus_amount: [null as number | null]
    });

    ngOnInit() {
        this.load();
    }

    load() {
        this.loading.set(true);
        this.tierService.getAll().subscribe({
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
        this.form.reset({ participant_type: 'SalePerson', purpose: null, min_ordinal: 1, max_ordinal: null, percentage: null, flat_bonus_amount: null });
        this.itemDialog = true;
    }

    editItem(item: SalesCountTier) {
        this.isEditMode = true;
        this.currentEditId = item.id;
        this.form.reset({
            participant_type: item.participant_type,
            purpose: item.purpose ?? null,
            min_ordinal: item.min_ordinal,
            max_ordinal: item.max_ordinal,
            percentage: item.percentage,
            flat_bonus_amount: item.flat_bonus_amount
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
            participant_type: value.participant_type,
            purpose: value.purpose,
            min_ordinal: value.min_ordinal,
            max_ordinal: value.max_ordinal,
            percentage: value.percentage,
            flat_bonus_amount: value.flat_bonus_amount
        };

        const request$ = this.isEditMode && this.currentEditId ? this.tierService.update({ ...payload, id: this.currentEditId }) : this.tierService.add(payload);

        request$.subscribe({
            next: (res) => {
                if (res.success) {
                    this.messageService.add({ severity: 'success', summary: 'Saved', detail: `Sales count tier ${this.isEditMode ? 'updated' : 'added'} successfully` });
                    this.hideDialog();
                    this.load();
                } else {
                    this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Save failed' });
                }
            },
            error: (err) => this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Save failed' })
        });
    }

    toggleActive(item: SalesCountTier) {
        this.tierService.toggleActive(item.id).subscribe({
            next: (res) => {
                if (res.success) this.load();
                else this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Update failed' });
            }
        });
    }

    deleteItem(item: SalesCountTier) {
        this.confirmationService.confirm({
            message: `Delete this sales count tier?`,
            header: 'Confirm Delete',
            icon: 'pi pi-exclamation-triangle',
            accept: () => {
                this.tierService.delete(item.id).subscribe({
                    next: (res) => {
                        if (res.success) {
                            this.messageService.add({ severity: 'success', summary: 'Deleted', detail: 'Sales count tier deleted' });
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

    participantLabel(type: string): string {
        return this.participantTypeOptions.find((o) => o.value === type)?.label || type;
    }

    purposeLabel(purpose: number | null | undefined): string {
        return this.purposeOptionsWithAll.find((o) => o.value === (purpose ?? null))?.label || 'All Purposes';
    }

    ordinalLabel(item: SalesCountTier): string {
        return item.max_ordinal ? `${item.min_ordinal}–${item.max_ordinal}` : `${item.min_ordinal}+ (open-ended)`;
    }
}
