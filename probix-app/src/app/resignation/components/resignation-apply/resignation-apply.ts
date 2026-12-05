import { Component, inject, Input, OnChanges, SimpleChanges } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { DatePickerModule } from 'primeng/datepicker';
import { TextareaModule } from 'primeng/textarea';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';
import { MessageService, ConfirmationService } from 'primeng/api';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { ResignationService } from '../../services/resignation.service';
import { Resignation } from '../../models/resignation.model';

@Component({
    selector: 'app-resignation-apply',
    standalone: true,
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, DatePickerModule, TextareaModule, TagModule, ToastModule, ConfirmDialogModule],
    providers: [MessageService, ConfirmationService],
    templateUrl: './resignation-apply.html',
    styleUrl: './resignation-apply.scss'
})
export class ResignationApply implements OnChanges {
    @Input() userId!: number;
    @Input() canEdit = true;

    private fb = inject(FormBuilder);
    private resignationService = inject(ResignationService);
    private messageService = inject(MessageService);
    private confirmationService = inject(ConfirmationService);

    /** Tomorrow — a resignation's last working day can never be today or in the past. */
    readonly minLastWorkingDate: Date = (() => {
        const d = new Date();
        d.setDate(d.getDate() + 1);
        d.setHours(0, 0, 0, 0);
        return d;
    })();

    items: Resignation[] = [];
    loading = false;
    submitting = false;
    showForm = false;

    form: FormGroup = this.fb.group({
        last_working_date: [null as Date | null, Validators.required],
        reason: ['', [Validators.required, Validators.minLength(10), Validators.maxLength(1000)]]
    });

    get pending(): Resignation | undefined {
        return this.items.find((r) => r.status === 'Pending');
    }

    /** Most recent non-pending request, shown for context after a decision has been made. */
    get lastDecided(): Resignation | undefined {
        return this.items.find((r) => r.status !== 'Pending');
    }

    get reasonLength(): number {
        return (this.form.get('reason')?.value || '').length;
    }

    ngOnChanges(changes: SimpleChanges) {
        if (changes['userId'] && this.userId) {
            this.load();
        }
    }

    load() {
        this.loading = true;
        this.resignationService.getForUser(this.userId).subscribe({
            next: (res) => {
                this.loading = false;
                if (res.success) this.items = res.data || [];
            },
            error: () => {
                this.loading = false;
            }
        });
    }

    openForm() {
        this.form.reset();
        this.showForm = true;
    }

    cancelForm() {
        this.showForm = false;
        this.form.reset();
    }

    submit() {
        if (this.form.invalid) {
            this.form.markAllAsTouched();
            return;
        }

        const value = this.form.value;
        this.confirmationService.confirm({
            header: 'Confirm Resignation Request',
            message: `You're about to submit a resignation request with a last working day of ${new Date(value.last_working_date).toLocaleDateString()}. This will be sent to HR for approval. Continue?`,
            icon: 'pi pi-exclamation-triangle',
            accept: () => {
                this.submitting = true;
                this.resignationService
                    .apply({
                        user_id: this.userId,
                        last_working_date: new Date(value.last_working_date).getTime(),
                        reason: value.reason
                    })
                    .subscribe({
                        next: (res) => {
                            this.submitting = false;
                            if (res.success) {
                                this.messageService.add({ severity: 'success', summary: 'Submitted', detail: 'Your resignation request has been sent to HR for approval.' });
                                this.showForm = false;
                                this.form.reset();
                                this.load();
                            } else {
                                this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Could not submit your request' });
                            }
                        },
                        error: (err) => {
                            this.submitting = false;
                            this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Could not submit your request' });
                        }
                    });
            }
        });
    }

    withdraw(item: Resignation) {
        this.confirmationService.confirm({
            header: 'Withdraw Resignation Request',
            message: 'Are you sure you want to withdraw this resignation request? You can apply again later if you change your mind.',
            icon: 'pi pi-exclamation-triangle',
            accept: () => {
                this.resignationService.cancel(item.id).subscribe({
                    next: (res) => {
                        if (res.success) {
                            this.messageService.add({ severity: 'success', summary: 'Withdrawn', detail: 'Your resignation request has been withdrawn.' });
                            this.load();
                        } else {
                            this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message || 'Could not withdraw the request' });
                        }
                    },
                    error: (err) => {
                        this.messageService.add({ severity: 'error', summary: 'Error', detail: err.error?.message || 'Could not withdraw the request' });
                    }
                });
            }
        });
    }
}
