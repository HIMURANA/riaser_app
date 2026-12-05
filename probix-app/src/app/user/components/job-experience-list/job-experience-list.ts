import { Component, inject, Input, OnChanges, SimpleChanges } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Observable } from 'rxjs';
import { ApiResponse } from '@/store/master/master.interface';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { TextareaModule } from 'primeng/textarea';
import { DatePickerModule } from 'primeng/datepicker';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { MessageService, ConfirmationService } from 'primeng/api';
import { JobExperienceService } from '../../services/job-experience.service';
import { JobExperience } from '../../models/job-experience.model';

@Component({
    selector: 'app-job-experience-list',
    standalone: true,
    imports: [CommonModule, ReactiveFormsModule, TableModule, ButtonModule, DialogModule, InputTextModule, TextareaModule, DatePickerModule, TagModule, ToastModule, ConfirmDialogModule],
    providers: [MessageService, ConfirmationService],
    templateUrl: './job-experience-list.html'
})
export class JobExperienceList implements OnChanges {
    @Input() userId!: number;
    @Input() canEdit = true;
    @Input() canVerify = false;

    private fb = inject(FormBuilder);
    private jobExperienceService = inject(JobExperienceService);
    private messageService = inject(MessageService);
    private confirmationService = inject(ConfirmationService);

    items: JobExperience[] = [];
    loading = false;

    itemDialog = false;
    isEditMode = false;
    currentEditId?: number;

    form: FormGroup = this.fb.group({
        company_name: ['', Validators.required],
        company_address: [''],
        company_phone: [''],
        designation: ['', Validators.required],
        joining_date: [null as Date | null],
        retirement_date: [null as Date | null]
    });

    ngOnChanges(changes: SimpleChanges) {
        if (changes['userId'] && this.userId) {
            this.load();
        }
    }

    load() {
        this.loading = true;
        this.jobExperienceService.getByUser(this.userId).subscribe({
            next: (res) => {
                this.loading = false;
                if (res.success) this.items = res.data || [];
            },
            error: () => {
                this.loading = false;
            }
        });
    }

    openNew() {
        this.isEditMode = false;
        this.currentEditId = undefined;
        this.form.reset();
        this.itemDialog = true;
    }

    editItem(item: JobExperience) {
        this.isEditMode = true;
        this.currentEditId = item.id;
        this.form.reset({
            ...item,
            joining_date: item.joining_date ? new Date(item.joining_date) : null,
            retirement_date: item.retirement_date ? new Date(item.retirement_date) : null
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

        const value = this.form.value;
        const payload = {
            ...value,
            joining_date: value.joining_date ? new Date(value.joining_date).getTime() : null,
            retirement_date: value.retirement_date ? new Date(value.retirement_date).getTime() : null
        };

        const request$: Observable<ApiResponse<any>> = this.isEditMode && this.currentEditId ? this.jobExperienceService.update({ ...payload, id: this.currentEditId }) : this.jobExperienceService.add({ ...payload, user_id: this.userId });

        request$.subscribe({
            next: (res) => {
                if (res.success) {
                    this.messageService.add({ severity: 'success', summary: 'Saved', detail: `Job experience ${this.isEditMode ? 'updated' : 'added'} successfully` });
                    this.hideDialog();
                    this.load();
                } else {
                    this.messageService.add({ severity: 'error', summary: 'Error', detail: (res as any).message || 'Save failed' });
                }
            },
            error: (err) => {
                this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Save failed' });
            }
        });
    }

    deleteItem(item: JobExperience) {
        this.confirmationService.confirm({
            message: `Delete this job experience (${item.company_name || ''})?`,
            header: 'Confirm Delete',
            icon: 'pi pi-exclamation-triangle',
            accept: () => {
                this.jobExperienceService.delete(item.id!).subscribe({
                    next: (res) => {
                        if (res.success) {
                            this.messageService.add({ severity: 'success', summary: 'Deleted', detail: 'Job experience deleted' });
                            this.load();
                        }
                    },
                    error: (err) => {
                        this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Delete failed' });
                    }
                });
            }
        });
    }

    verifyItem(item: JobExperience) {
        this.jobExperienceService.verify(item.id!).subscribe({
            next: (res) => {
                if (res.success) {
                    this.messageService.add({ severity: 'success', summary: 'Verified', detail: 'Job experience verified' });
                    this.load();
                }
            },
            error: (err) => {
                this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Verification failed' });
            }
        });
    }
}
