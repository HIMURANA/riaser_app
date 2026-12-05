import { CommonModule } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { InputNumberModule } from 'primeng/inputnumber';
import { TextareaModule } from 'primeng/textarea';
import { SelectModule } from 'primeng/select';
import { ToastModule } from 'primeng/toast';
import { TagModule } from 'primeng/tag';
import { TooltipModule } from 'primeng/tooltip';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { MessageService, ConfirmationService } from 'primeng/api';
import { PayHeadTypeService } from '../../services/pay-head-type.service';
import { CALCULATION_TYPE_OPTIONS, PayHeadCategory, PayHeadType } from '../../models/payroll.model';
import { MenuStore } from '@/store/user/menu.store';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';

@Component({
    selector: 'app-pay-head-type-list',
    standalone: true,
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, DialogModule, InputTextModule, InputNumberModule, TextareaModule, SelectModule, ToastModule, TagModule, TooltipModule, ConfirmDialogModule],
    providers: [MessageService, ConfirmationService],
    templateUrl: './pay-head-type-list.html',
    styleUrl: './pay-head-type-list.scss'
})
export class PayHeadTypeList implements OnInit {
    private fb = inject(FormBuilder);
    private payHeadTypeService = inject(PayHeadTypeService);
    private messageService = inject(MessageService);
    private confirmationService = inject(ConfirmationService);

    menuStore = inject(MenuStore);
    contentKeyEnum = ContentKeyEnum;
    permissionEnum = PermissionEnum;

    calculationTypeOptions = CALCULATION_TYPE_OPTIONS;
    categoryOptions: { label: string; value: PayHeadCategory }[] = [
        { label: 'Allowance', value: 'Allowance' },
        { label: 'Deduction', value: 'Deduction' }
    ];

    items = signal<PayHeadType[]>([]);
    loading = signal(false);

    allowances = computed(() => this.items().filter((i) => i.category === 'Allowance'));
    deductions = computed(() => this.items().filter((i) => i.category === 'Deduction'));
    allowanceTotal = computed(() => this.allowances().reduce((sum, i) => sum + (i.default_percentage || 0), 0));

    itemDialog = false;
    isEditMode = false;
    currentEditId?: number;

    form: FormGroup = this.fb.group({
        name: ['', Validators.required],
        category: ['Allowance', Validators.required],
        calculation_type: ['Percentage', Validators.required],
        default_percentage: [null],
        sort_order: [0],
        description: ['']
    });

    ngOnInit() {
        this.load();
    }

    load() {
        this.loading.set(true);
        this.payHeadTypeService.getAll().subscribe({
            next: (res) => {
                this.loading.set(false);
                if (res.success) this.items.set(res.data || []);
            },
            error: () => {
                this.loading.set(false);
            }
        });
    }

    /** Opens the add dialog pre-scoped to whichever panel ("+ Add" button) was clicked. */
    openNew(category: PayHeadCategory) {
        this.isEditMode = false;
        this.currentEditId = undefined;
        this.form.reset({ category, calculation_type: category === 'Allowance' ? 'Percentage' : 'Manual', sort_order: 0 });
        this.form.get('category')!.enable();
        this.itemDialog = true;
    }

    editItem(item: PayHeadType) {
        this.isEditMode = true;
        this.currentEditId = item.id;
        this.form.reset({
            name: item.name,
            category: item.category,
            calculation_type: item.calculation_type,
            default_percentage: item.default_percentage,
            sort_order: item.sort_order,
            description: item.description
        });
        // Category can't change after creation — it would orphan structure items / adjustments already using it.
        this.form.get('category')!.disable();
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
        const request$ = this.isEditMode && this.currentEditId ? this.payHeadTypeService.update({ ...value, id: this.currentEditId }) : this.payHeadTypeService.add(value);

        request$.subscribe({
            next: (res) => {
                if (res.success) {
                    this.messageService.add({ severity: 'success', summary: 'Saved', detail: `Pay head type ${this.isEditMode ? 'updated' : 'added'} successfully` });
                    this.hideDialog();
                    this.load();
                } else {
                    this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Save failed' });
                }
            },
            error: (err) => {
                this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Save failed' });
            }
        });
    }

    deleteItem(item: PayHeadType) {
        this.confirmationService.confirm({
            message: `Delete pay head type "${item.name}"?`,
            header: 'Confirm Delete',
            icon: 'pi pi-exclamation-triangle',
            accept: () => {
                this.payHeadTypeService.delete(item.id).subscribe({
                    next: (res) => {
                        if (res.success) {
                            this.messageService.add({ severity: 'success', summary: 'Deleted', detail: 'Pay head type deleted' });
                            this.load();
                        } else {
                            this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Delete failed' });
                        }
                    },
                    error: (err) => {
                        this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Delete failed' });
                    }
                });
            }
        });
    }

    calculationLabel(type: string): string {
        return this.calculationTypeOptions.find((o) => o.value === type)?.label || type;
    }

    calculationIcon(type: string): string {
        switch (type) {
            case 'Percentage':
                return 'pi-percentage';
            case 'Fixed':
                return 'pi-dollar';
            case 'SystemComputed':
                return 'pi-cog';
            default:
                return 'pi-pencil';
        }
    }
}
