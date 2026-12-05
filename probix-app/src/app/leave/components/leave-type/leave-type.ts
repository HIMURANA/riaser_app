import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { LeaveType as ILeaveType, LeaveTypeRequest } from '../../models/leave.model';
import { LeaveTypeService } from '../../services/leave-type.service';
import { MessageService, ConfirmationService } from 'primeng/api';

// PrimeNG components
import { CardModule } from 'primeng/card';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { InputNumberModule } from 'primeng/inputnumber';
import { TextareaModule } from 'primeng/textarea';
import { ToastModule } from 'primeng/toast';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { TooltipModule } from 'primeng/tooltip';

@Component({
    selector: 'app-leave-type',
    imports: [CommonModule, ReactiveFormsModule, CardModule, ButtonModule, DialogModule, InputTextModule, ToggleSwitchModule, InputNumberModule, TextareaModule, ToastModule, ConfirmDialogModule, TooltipModule],
    providers: [MessageService, ConfirmationService],
    templateUrl: './leave-type.html',
    styleUrl: './leave-type.scss'
})
export class LeaveType implements OnInit {
    leaveTypes: ILeaveType[] = [];
    leaveTypeDialog: boolean = false;
    leaveTypeForm!: FormGroup;
    isEditMode: boolean = false;
    currentEditId?: number;
    loading: boolean = false;

    constructor(
        private leaveTypeService: LeaveTypeService,
        private fb: FormBuilder,
        private messageService: MessageService,
        private confirmationService: ConfirmationService
    ) {
        this.createForm();
    }

    ngOnInit(): void {
        this.loadLeaveTypes();
    }

    createForm() {
        this.leaveTypeForm = this.fb.group({
            name: ['', [Validators.required, Validators.maxLength(255)]],
            is_partial_day_request_allowed: [true],
            max_days_allowed: [null],
            is_leave_in_advance_days_enabled: [false],
            leave_in_advance_days: [null],
            auto_assign_new_employee_enabled: [false],
            isUnPaid: [false],
            isRoaster: [false],
            description: [''],
            is_past_date_leave_allowed: [false]
        });
    }

    loadLeaveTypes() {
        this.loading = true;
        this.leaveTypeService.getAll().subscribe({
            next: (res) => {
                this.leaveTypes = res.success && res.data ? res.data : [];
                this.loading = false;
            },
            error: () => {
                this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load leave types' });
                this.loading = false;
            }
        });
    }

    openNew() {
        this.isEditMode = false;
        this.currentEditId = undefined;
        this.leaveTypeForm.reset({
            is_partial_day_request_allowed: true,
            max_days_allowed: null,
            is_leave_in_advance_days_enabled: false,
            leave_in_advance_days: null,
            auto_assign_new_employee_enabled: false,
            isUnPaid: false,
            isRoaster: false,
            description: '',
            is_past_date_leave_allowed: false
        });
        this.leaveTypeDialog = true;
    }

    editLeaveType(lt: ILeaveType) {
        this.isEditMode = true;
        this.currentEditId = lt.id;
        this.leaveTypeForm.patchValue({
            name: lt.name,
            is_partial_day_request_allowed: lt.is_partial_day_request_allowed ?? true,
            max_days_allowed: lt.max_days_allowed ?? null,
            is_leave_in_advance_days_enabled: lt.is_leave_in_advance_days_enabled ?? false,
            leave_in_advance_days: lt.leave_in_advance_days ?? null,
            auto_assign_new_employee_enabled: lt.auto_assign_new_employee_enabled ?? false,
            isUnPaid: lt.isUnPaid ?? false,
            isRoaster: lt.isRoaster ?? false,
            description: lt.description ?? '',
            is_past_date_leave_allowed: lt.is_past_date_leave_allowed ?? false
        });
        this.leaveTypeDialog = true;
    }

    deleteLeaveType(lt: ILeaveType) {
        this.confirmationService.confirm({
            message: `Are you sure you want to delete <strong>${lt.name}</strong>?`,
            header: 'Delete Leave Type',
            icon: 'pi pi-exclamation-triangle',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => {
                this.leaveTypeService.delete(lt.id).subscribe({
                    next: (res: any) => {
                        if (res?.success !== false) {
                            this.messageService.add({ severity: 'success', summary: 'Deleted', detail: `"${lt.name}" has been removed.`, life: 3000 });
                            this.loadLeaveTypes();
                        } else {
                            this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Delete failed', life: 3000 });
                        }
                    },
                    error: () => this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to delete leave type', life: 3000 })
                });
            }
        });
    }

    hideDialog() {
        this.leaveTypeDialog = false;
    }

    saveLeaveType() {
        if (this.leaveTypeForm.invalid) {
            this.leaveTypeForm.markAllAsTouched();
            return;
        }

        const formValue = this.leaveTypeForm.value;
        const payload: LeaveTypeRequest = { ...formValue };

        if (this.isEditMode && this.currentEditId) {
            payload.id = this.currentEditId;
            this.leaveTypeService.update(this.currentEditId, payload).subscribe({
                next: (res) => {
                    if (res.success) {
                        this.messageService.add({ severity: 'success', summary: 'Updated', detail: 'Leave type updated successfully.', life: 3000 });
                        this.loadLeaveTypes();
                        this.hideDialog();
                    } else {
                        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Update failed. Please try again.', life: 3000 });
                    }
                },
                error: () => this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Update failed', life: 3000 })
            });
        } else {
            this.leaveTypeService.add(payload).subscribe({
                next: (res) => {
                    if (res.success) {
                        this.messageService.add({ severity: 'success', summary: 'Created', detail: 'Leave type created successfully.', life: 3000 });
                        this.loadLeaveTypes();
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
