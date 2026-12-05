import { CommonModule } from '@angular/common';
import { Component, computed, inject, OnInit } from '@angular/core';
import { FormArray, FormBuilder, FormGroup, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { InputNumberModule } from 'primeng/inputnumber';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { ToastModule } from 'primeng/toast';
import { TabsModule } from 'primeng/tabs';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { MessageService } from 'primeng/api';
import { SalaryStructureService } from '../../services/salary-structure.service';
import { PayHeadTypeService } from '../../services/pay-head-type.service';
import { EmployeeSalaryService } from '../../services/employee-salary.service';
import { PayHeadType, SalaryStructure, EmployeeSalary } from '../../models/payroll.model';
import { UsersStore } from '@/store/user/users.store';
import { MenuStore } from '@/store/user/menu.store';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';

@Component({
    selector: 'app-salary-structure-setup',
    standalone: true,
    imports: [CommonModule, FormsModule, ReactiveFormsModule, ButtonModule, InputNumberModule, InputTextModule, SelectModule, ToastModule, TabsModule, ToggleSwitchModule],
    providers: [MessageService],
    templateUrl: './salary-structure-setup.html'
})
export class SalaryStructureSetup implements OnInit {
    private fb = inject(FormBuilder);
    private salaryStructureService = inject(SalaryStructureService);
    private payHeadTypeService = inject(PayHeadTypeService);
    private employeeSalaryService = inject(EmployeeSalaryService);
    private messageService = inject(MessageService);
    usersStore = inject(UsersStore);

    menuStore = inject(MenuStore);
    contentKeyEnum = ContentKeyEnum;
    permissionEnum = PermissionEnum;

    allowanceTypes: PayHeadType[] = [];
    defaultStructure: SalaryStructure | null = null;
    isSavingDefault = false;
    isLoadingDefault = false;

    userOptions = computed(() =>
        this.usersStore
            .users()
            .filter((u) => u.user?.isActive !== false)
            .map((u) => ({ label: u.user.name + (u.user.employeeId ? ` (${u.user.employeeId})` : ''), value: u.user.id }))
    );

    // ── Company Default tab ──────────────────────────────────
    defaultForm: FormGroup = this.fb.group({
        items: this.fb.array([])
    });

    get defaultItems(): FormArray {
        return this.defaultForm.get('items') as FormArray;
    }

    getDefaultTotal(): number {
        return this.defaultItems.controls.reduce((sum, c) => sum + (Number(c.get('percentage')?.value) || 0), 0);
    }

    // ── Employee Assignment tab ──────────────────────────────
    selectedEmployeeId: number | null = null;
    isLoadingEmployee = false;
    isSavingEmployee = false;
    currentSalary: EmployeeSalary | null = null;
    customizeStructure = false;

    employeeForm: FormGroup = this.fb.group({
        gross_salary: [null, [Validators.required, Validators.min(1)]],
        note: ['']
    });

    employeeItems: FormArray = this.fb.array([]);

    ngOnInit() {
        this.usersStore.load();
        this.payHeadTypeService.getAll('Allowance').subscribe({
            next: (res) => {
                if (res.success) this.allowanceTypes = (res.data || []).filter((t) => t.isActive);
                this.loadDefaultStructure();
            }
        });
    }

    // ── Company Default ──────────────────────────────────────
    private makeItemGroup(payHeadTypeId: number | null = null, percentage: number | null = null): FormGroup {
        return this.fb.group({
            pay_head_type_id: [payHeadTypeId, Validators.required],
            percentage: [percentage, [Validators.required, Validators.min(0), Validators.max(100)]]
        });
    }

    loadDefaultStructure() {
        this.isLoadingDefault = true;
        this.salaryStructureService.getDefault().subscribe({
            next: (res) => {
                this.isLoadingDefault = false;
                this.defaultStructure = res.data;
                this.defaultItems.clear();
                if (res.success && res.data?.items?.length) {
                    for (const item of res.data.items) {
                        this.defaultItems.push(this.makeItemGroup(item.pay_head_type_id, item.percentage ?? null));
                    }
                } else {
                    this.addDefaultRow();
                }
            },
            error: () => {
                this.isLoadingDefault = false;
            }
        });
    }

    addDefaultRow() {
        this.defaultItems.push(this.makeItemGroup());
    }

    removeDefaultRow(index: number) {
        this.defaultItems.removeAt(index);
    }

    saveDefaultStructure() {
        if (this.defaultForm.invalid || this.getDefaultTotal() !== 100) {
            this.defaultForm.markAllAsTouched();
            return;
        }

        this.isSavingDefault = true;
        const items = this.defaultItems.value.map((v: any, i: number) => ({ ...v, sort_order: i }));
        const payload = { id: this.defaultStructure?.id, name: 'Company Default', user_id: null, items };
        const request$ = this.defaultStructure?.id ? this.salaryStructureService.update(payload) : this.salaryStructureService.add(payload);

        request$.subscribe({
            next: (res) => {
                this.isSavingDefault = false;
                if (res.success) {
                    this.messageService.add({ severity: 'success', summary: 'Saved', detail: 'Company default structure saved' });
                    this.loadDefaultStructure();
                } else {
                    this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Save failed' });
                }
            },
            error: (err) => {
                this.isSavingEmployee = false;
                this.isSavingDefault = false;
                this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Save failed' });
            }
        });
    }

    // ── Employee Assignment ───────────────────────────────────
    onEmployeeSelected() {
        if (!this.selectedEmployeeId) return;
        this.isLoadingEmployee = true;
        this.currentSalary = null;
        this.customizeStructure = false;
        this.employeeItems.clear();
        this.employeeForm.reset();

        this.employeeSalaryService.getForUser(this.selectedEmployeeId).subscribe({
            next: (res) => {
                this.isLoadingEmployee = false;
                const active = (res.data || []).find((s) => s.isActive) || null;
                this.currentSalary = active;
                this.employeeForm.patchValue({ gross_salary: active?.gross_salary ?? null, note: active?.note ?? '' });

                if (active?.salary_structure_id) {
                    this.customizeStructure = true;
                    this.salaryStructureService.getForUser(this.selectedEmployeeId!).subscribe({
                        next: (structRes) => {
                            this.employeeItems.clear();
                            for (const item of structRes.data?.items || []) {
                                this.employeeItems.push(this.makeItemGroup(item.pay_head_type_id, item.percentage ?? null));
                            }
                        }
                    });
                }
            },
            error: () => {
                this.isLoadingEmployee = false;
            }
        });
    }

    onCustomizeToggle(checked: boolean) {
        this.customizeStructure = checked;
        if (checked && this.employeeItems.length === 0) {
            // Pre-fill from the company default so HR is tweaking, not starting blank.
            for (const item of this.defaultItems.value) {
                this.employeeItems.push(this.makeItemGroup(item.pay_head_type_id, item.percentage));
            }
        }
    }

    addEmployeeRow() {
        this.employeeItems.push(this.makeItemGroup());
    }

    removeEmployeeRow(index: number) {
        this.employeeItems.removeAt(index);
    }

    getEmployeeTotal(): number {
        return this.employeeItems.controls.reduce((sum, c) => sum + (Number(c.get('percentage')?.value) || 0), 0);
    }

    saveEmployeeSalary() {
        if (!this.selectedEmployeeId || this.employeeForm.invalid) {
            this.employeeForm.markAllAsTouched();
            return;
        }

        if (this.customizeStructure && (this.employeeItems.invalid || this.getEmployeeTotal() !== 100)) {
            this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Custom structure percentages must sum to 100.' });
            return;
        }

        this.isSavingEmployee = true;

        const assign = (structureId: number | null) => {
            this.employeeSalaryService
                .assign({
                    user_id: this.selectedEmployeeId!,
                    gross_salary: this.employeeForm.value.gross_salary,
                    salary_structure_id: structureId,
                    note: this.employeeForm.value.note
                })
                .subscribe({
                    next: (res) => {
                        this.isSavingEmployee = false;
                        if (res.success) {
                            this.messageService.add({ severity: 'success', summary: 'Saved', detail: 'Employee salary assigned' });
                            this.onEmployeeSelected();
                        } else {
                            this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Save failed' });
                        }
                    },
                    error: (err) => {
                        this.isSavingEmployee = false;
                        this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Save failed' });
                    }
                });
        };

        if (!this.customizeStructure) {
            assign(null);
            return;
        }

        const items = this.employeeItems.value.map((v: any, i: number) => ({ ...v, sort_order: i }));
        const structurePayload = {
            id: undefined,
            name: `Custom - ${this.getUserName(this.selectedEmployeeId)}`,
            user_id: this.selectedEmployeeId,
            items
        };

        this.salaryStructureService.add(structurePayload).subscribe({
            next: (res) => {
                if (res.success && res.data) {
                    assign(res.data.id);
                } else {
                    this.isSavingEmployee = false;
                    this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Could not save custom structure' });
                }
            },
            error: (err) => {
                this.isSavingEmployee = false;
                this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Could not save custom structure' });
            }
        });
    }

    getUserName(userId: number | null): string {
        if (!userId) return '';
        return this.usersStore.users().find((u) => u.user.id === userId)?.user?.name || '';
    }

    payHeadName(id: number): string {
        return this.allowanceTypes.find((t) => t.id === id)?.name || '';
    }
}
