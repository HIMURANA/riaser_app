import { CommonModule } from '@angular/common';
import { Component, computed, inject, OnInit } from '@angular/core';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { FormsModule } from '@angular/forms';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputNumberModule } from 'primeng/inputnumber';
import { TextareaModule } from 'primeng/textarea';
import { SelectModule } from 'primeng/select';
import { SelectButtonModule } from 'primeng/selectbutton';
import { ToastModule } from 'primeng/toast';
import { TagModule } from 'primeng/tag';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { TooltipModule } from 'primeng/tooltip';
import { MessageService, ConfirmationService } from 'primeng/api';
import { CommonService } from '@/shared/services/common.service';
import { PayrollAdjustmentService } from '../../services/payroll-adjustment.service';
import { PayHeadTypeService } from '../../services/pay-head-type.service';
import { MONTH_OPTIONS, PayHeadType, PayrollAdjustment } from '../../models/payroll.model';
import { UsersStore } from '@/store/user/users.store';
import { MenuStore } from '@/store/user/menu.store';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';

function currentYearMonth(): { year: number; month: number } {
    const d = new Date();
    return { year: d.getFullYear(), month: d.getMonth() + 1 };
}

function previousYearMonth(): { year: number; month: number } {
    const d = new Date();
    let m = d.getMonth();
    let y = d.getFullYear();
    if (m === 0) {
        m = 12;
        y = y - 1;
    }
    return { year: y, month: m };
}

const prev = previousYearMonth();

@Component({
    selector: 'app-payroll-adjustment-list',
    standalone: true,
    imports: [CommonModule, FormsModule, ReactiveFormsModule, TableModule, ButtonModule, DialogModule, InputNumberModule, TextareaModule, SelectModule, SelectButtonModule, ToastModule, TagModule, ConfirmDialogModule, TooltipModule],
    providers: [MessageService, ConfirmationService],
    templateUrl: './payroll-adjustment-list.html',
    styleUrl: './payroll-adjustment-list.scss'
})
export class PayrollAdjustmentList implements OnInit {
    private fb = inject(FormBuilder);
    private adjustmentService = inject(PayrollAdjustmentService);
    private payHeadTypeService = inject(PayHeadTypeService);
    private messageService = inject(MessageService);
    private confirmationService = inject(ConfirmationService);
    private commonService = inject(CommonService);
    usersStore = inject(UsersStore);

    menuStore = inject(MenuStore);
    contentKeyEnum = ContentKeyEnum;
    permissionEnum = PermissionEnum;

    monthOptions = MONTH_OPTIONS;
    manualPayHeadTypes: PayHeadType[] = [];

    adjustmentCategoryOptions = [
        { label: 'Allowance', value: 'Allowance' },
        { label: 'Deduction', value: 'Deduction' }
    ];

    items: PayrollAdjustment[] = [];
    loading = false;

    filterUserId: number | null = null;
    filterMonth: number | null = prev.month;
    filterYear: number | null = prev.year;
    filterCategory: string = 'All';

    filterCategoryOptions = [
        { label: 'All', value: 'All' },
        { label: 'Allowances', value: 'Allowance' },
        { label: 'Deductions', value: 'Deduction' }
    ];

    itemDialog = false;
    isEditMode = false;
    currentEditId?: number;

    form: FormGroup = this.fb.group({
        user_id: [null, Validators.required],
        category: ['Deduction', Validators.required],
        pay_head_type_id: [null, Validators.required],
        month: [prev.month, Validators.required],
        year: [prev.year, Validators.required],
        amount: [null, [Validators.required, Validators.min(0.01)]],
        reason: ['', Validators.required]
    });

    get filteredItems(): PayrollAdjustment[] {
        if (!this.filterCategory || this.filterCategory === 'All') return this.items;
        return this.items.filter(i => i.payHeadType?.category === this.filterCategory);
    }

    get filteredPayHeadTypes(): PayHeadType[] {
        const cat = this.form.get('category')?.value;
        return this.manualPayHeadTypes.filter((t) => t.category === cat);
    }

    get filterMonthOptions() {
        const { year: curYear, month: curMonth } = currentYearMonth();
        const y = this.filterYear || curYear;
        return this.monthOptions.map((o) => ({
            ...o,
            disabled: y > curYear || (y === curYear && o.value >= curMonth)
        }));
    }

    get formMonthOptions() {
        const { year: curYear, month: curMonth } = currentYearMonth();
        const y = this.form.get('year')?.value || curYear;
        return this.monthOptions.map((o) => ({
            ...o,
            disabled: y > curYear || (y === curYear && o.value >= curMonth)
        }));
    }

    userOptions = computed(() =>
        this.usersStore
            .users()
            .filter((u) => u.user?.isActive !== false)
            .map((u) => ({ label: u.user.name + (u.user.employeeId ? ` (${u.user.employeeId})` : ''), value: u.user.id }))
    );

    ngOnInit() {
        this.usersStore.load();
        this.payHeadTypeService.getAll().subscribe({
            next: (res) => {
                if (res.success) this.manualPayHeadTypes = (res.data || []).filter((t) => t.calculation_type === 'Manual');
            }
        });
        this.load();
    }

    load() {
        this.loading = true;
        this.adjustmentService
            .getAll({
                userId: this.filterUserId ?? undefined,
                month: this.filterMonth ?? undefined,
                year: this.filterYear ?? undefined
            })
            .subscribe({
                next: (res) => {
                    this.loading = false;
                    if (res.success) this.items = res.data || [];
                },
                error: () => {
                    this.loading = false;
                }
            });
    }

    employeeInfo(userId: number): { avatar: string; employeeId: string | null; designation: string; department: string; branch: string } {
        const match = this.usersStore.users().find((u) => u.user?.id === userId);
        const firstRole = match?.roles && match.roles.length > 0 ? match.roles[0] : null;

        return {
            avatar: this.commonService.getAvatarUrl(match?.user?.imgUrl, match?.user?.name, { size: 64, background: '6366f1', color: 'fff' }),
            employeeId: match?.user?.employeeId ?? null,
            designation: firstRole?.role?.name || 'Employee',
            department: firstRole?.role?.department?.name || '—',
            branch: firstRole?.branch?.name || '—'
        };
    }

    openNew() {
        this.isEditMode = false;
        this.currentEditId = undefined;
        this.form.reset({ category: 'Deduction', month: this.filterMonth ?? new Date().getMonth() + 1, year: this.filterYear ?? new Date().getFullYear() });
        this.itemDialog = true;
    }

    editItem(item: PayrollAdjustment) {
        this.isEditMode = true;
        this.currentEditId = item.id;
        this.form.reset({
            user_id: item.user_id,
            category: item.payHeadType?.category || 'Deduction',
            pay_head_type_id: item.pay_head_type_id,
            month: item.month,
            year: item.year,
            amount: item.amount,
            reason: item.reason
        });
        this.itemDialog = true;
    }

    hideDialog() {
        this.itemDialog = false;
        this.form.reset();
    }

    onCategoryChange() {
        this.form.get('pay_head_type_id')?.reset();
    }

    saveItem() {
        if (this.form.invalid) {
            this.form.markAllAsTouched();
            return;
        }

        const value = this.form.value;
        const request$ = this.isEditMode && this.currentEditId ? this.adjustmentService.update({ ...value, id: this.currentEditId }) : this.adjustmentService.add(value);

        request$.subscribe({
            next: (res) => {
                if (res.success) {
                    this.messageService.add({ severity: 'success', summary: 'Saved', detail: `Adjustment ${this.isEditMode ? 'updated' : 'added'} successfully` });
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

    deleteItem(item: PayrollAdjustment) {
        this.confirmationService.confirm({
            message: `Delete this ${item.payHeadType?.name || 'adjustment'} entry?`,
            header: 'Confirm Delete',
            icon: 'pi pi-exclamation-triangle',
            accept: () => {
                this.adjustmentService.delete(item.id).subscribe({
                    next: (res) => {
                        if (res.success) {
                            this.messageService.add({ severity: 'success', summary: 'Deleted', detail: 'Adjustment deleted' });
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

    monthLabel(month: number): string {
        return this.monthOptions.find((o) => o.value === month)?.label || String(month);
    }

    getUserName(userId: number): string {
        return this.usersStore.users().find((u) => u.user.id === userId)?.user?.name || 'Unknown';
    }
}
