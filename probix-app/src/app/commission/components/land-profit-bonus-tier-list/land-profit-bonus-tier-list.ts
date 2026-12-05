import { CommonModule } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputNumberModule } from 'primeng/inputnumber';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { ConfirmationService, MessageService } from 'primeng/api';
import { LandProfitBonusTierService } from '../../services/land-profit-bonus-tier.service';
import { LandProfitBonusTier } from '../../models/commission.model';
import { MenuStore } from '@/store/user/menu.store';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';

@Component({
    selector: 'app-land-profit-bonus-tier-list',
    standalone: true,
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, DialogModule, InputNumberModule, TableModule, TagModule, ToastModule, ConfirmDialogModule],
    providers: [MessageService, ConfirmationService],
    templateUrl: './land-profit-bonus-tier-list.html'
})
export class LandProfitBonusTierList implements OnInit {
    private fb = inject(FormBuilder);
    private tierService = inject(LandProfitBonusTierService);
    private messageService = inject(MessageService);
    private confirmationService = inject(ConfirmationService);

    menuStore = inject(MenuStore);
    contentKeyEnum = ContentKeyEnum;
    permissionEnum = PermissionEnum;

    items = signal<LandProfitBonusTier[]>([]);
    loading = signal(false);

    itemDialog = false;
    isEditMode = false;
    currentEditId?: number;

    form: FormGroup = this.fb.group({
        min_profit: [null as number | null, [Validators.required, Validators.min(0)]],
        max_profit: [null as number | null],
        bonus_amount: [null as number | null, [Validators.required, Validators.min(0)]]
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
        this.form.reset({ min_profit: null, max_profit: null, bonus_amount: null });
        this.itemDialog = true;
    }

    editItem(item: LandProfitBonusTier) {
        this.isEditMode = true;
        this.currentEditId = item.id;
        this.form.reset({
            min_profit: item.min_profit,
            max_profit: item.max_profit,
            bonus_amount: item.bonus_amount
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
            min_profit: value.min_profit,
            max_profit: value.max_profit,
            bonus_amount: value.bonus_amount
        };

        const request$ = this.isEditMode && this.currentEditId ? this.tierService.update({ ...payload, id: this.currentEditId }) : this.tierService.add(payload);

        request$.subscribe({
            next: (res) => {
                if (res.success) {
                    this.messageService.add({ severity: 'success', summary: 'Saved', detail: `Land profit bonus tier ${this.isEditMode ? 'updated' : 'added'} successfully` });
                    this.hideDialog();
                    this.load();
                } else {
                    this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Save failed' });
                }
            },
            error: (err) => this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Save failed' })
        });
    }

    toggleActive(item: LandProfitBonusTier) {
        this.tierService.toggleActive(item.id).subscribe({
            next: (res) => {
                if (res.success) this.load();
                else this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Update failed' });
            }
        });
    }

    deleteItem(item: LandProfitBonusTier) {
        this.confirmationService.confirm({
            message: `Delete this land profit bonus tier?`,
            header: 'Confirm Delete',
            icon: 'pi pi-exclamation-triangle',
            accept: () => {
                this.tierService.delete(item.id).subscribe({
                    next: (res) => {
                        if (res.success) {
                            this.messageService.add({ severity: 'success', summary: 'Deleted', detail: 'Land profit bonus tier deleted' });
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

    profitRangeLabel(item: LandProfitBonusTier): string {
        return item.max_profit ? `${item.min_profit.toLocaleString()} – ${item.max_profit.toLocaleString()}` : `${item.min_profit.toLocaleString()}+ (open-ended)`;
    }
}
