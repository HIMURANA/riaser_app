import { CommonModule } from '@angular/common';
import { Component, computed, inject, input, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ConfirmationService, MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { DialogModule } from 'primeng/dialog';
import { InputNumberModule } from 'primeng/inputnumber';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { SkeletonModule } from 'primeng/skeleton';
import { TextareaModule } from 'primeng/textarea';
import { ToastModule } from 'primeng/toast';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { MenuStore } from '@/store/user/menu.store';
import { HiringStep, HiringStepRequest, STEP_TYPE_OPTIONS, SUGGESTED_STEPS, stepTypeIcon } from '../../models/hiring.model';
import { HiringService } from '../../services/hiring.service';

/** The ordered hiring process of one job circular: add, edit, reorder, delete steps with their pass conditions. */
@Component({
    selector: 'app-hiring-steps-editor',
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, ConfirmDialogModule, DialogModule, InputNumberModule, InputTextModule, SelectModule, SkeletonModule, TextareaModule, ToastModule],
    providers: [MessageService, ConfirmationService],
    templateUrl: './hiring-steps-editor.html'
})
export class HiringStepsEditor implements OnInit {
    jobCircularId = input.required<number>();

    private fb = inject(FormBuilder);
    private service = inject(HiringService);
    private messageService = inject(MessageService);
    private confirmationService = inject(ConfirmationService);
    private menuStore = inject(MenuStore);

    typeOptions = STEP_TYPE_OPTIONS;
    stepTypeIcon = stepTypeIcon;

    canWrite = computed(() => this.menuStore.hasPermission(ContentKeyEnum.JobCircular, PermissionEnum.Write));
    canDelete = computed(() => this.menuStore.hasPermission(ContentKeyEnum.JobCircular, PermissionEnum.Delete));

    steps = signal<HiringStep[]>([]);
    loading = signal(true);
    saving = signal(false);
    dialogOpen = false;
    editingId: number | null = null;

    form = this.fb.group({
        name: ['', [Validators.required, Validators.maxLength(255)]],
        step_type: ['Interview' as HiringStep['step_type'], Validators.required],
        pass_mark: [null as number | null, Validators.min(0)],
        condition_note: ['', Validators.maxLength(1000)]
    });

    ngOnInit(): void {
        this.load();
    }

    load() {
        this.loading.set(true);
        this.service.getSteps(this.jobCircularId()).subscribe({
            next: (res) => {
                this.steps.set(res.success ? (res.data ?? []) : []);
                if (!res.success && res.message) this.toast('error', res.message);
                this.loading.set(false);
            },
            error: () => {
                this.loading.set(false);
            }
        });
    }

    openNew() {
        this.editingId = null;
        this.form.reset({ name: '', step_type: 'Interview', pass_mark: null, condition_note: '' });
        this.dialogOpen = true;
    }

    openEdit(step: HiringStep) {
        this.editingId = step.id;
        this.form.reset({ name: step.name, step_type: step.step_type, pass_mark: step.pass_mark, condition_note: step.condition_note ?? '' });
        this.dialogOpen = true;
    }

    save() {
        if (this.form.invalid) {
            this.form.markAllAsTouched();
            return;
        }
        const v = this.form.getRawValue();
        const request: HiringStepRequest = {
            id: this.editingId ?? undefined,
            job_circular_id: this.jobCircularId(),
            name: (v.name ?? '').trim(),
            step_type: v.step_type!,
            pass_mark: v.pass_mark,
            condition_note: v.condition_note?.trim() || null
        };

        this.saving.set(true);
        const call = this.editingId ? this.service.updateStep(request) : this.service.addStep(request);
        call.subscribe({
            next: (res) => {
                this.saving.set(false);
                if (res.success) {
                    this.dialogOpen = false;
                    this.load();
                } else {
                    this.toast('error', res.message || 'Could not save the step');
                }
            },
            error: (err) => {
                this.saving.set(false);
                this.toast('error', err?.error?.message || 'Could not save the step');
            }
        });
    }

    addSuggested() {
        this.saving.set(true);
        const add = (i: number) => {
            if (i >= SUGGESTED_STEPS.length) {
                this.saving.set(false);
                this.load();
                return;
            }
            this.service.addStep({ ...SUGGESTED_STEPS[i], job_circular_id: this.jobCircularId() }).subscribe({
                next: (res) => (res.success ? add(i + 1) : this.failSuggested(res.message)),
                error: (err) => this.failSuggested(err?.error?.message)
            });
        };
        add(0);
    }

    private failSuggested(message?: string) {
        this.saving.set(false);
        this.toast('error', message || 'Could not add the suggested steps');
        this.load();
    }

    move(index: number, delta: -1 | 1) {
        const list = [...this.steps()];
        const target = index + delta;
        if (target < 0 || target >= list.length) return;
        [list[index], list[target]] = [list[target], list[index]];
        const previous = this.steps();
        this.steps.set(list);
        this.service
            .reorderSteps(
                this.jobCircularId(),
                list.map((s) => s.id)
            )
            .subscribe({
                next: (res) => {
                    if (!res.success) {
                        this.steps.set(previous);
                        this.toast('error', res.message || 'Could not reorder');
                    }
                },
                error: () => {
                    this.steps.set(previous);
                    this.toast('error', 'Could not reorder');
                }
            });
    }

    remove(step: HiringStep) {
        this.confirmationService.confirm({
            message: `Delete the step <strong>${step.name}</strong>?`,
            header: 'Delete step',
            icon: 'pi pi-exclamation-triangle',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => {
                this.service.deleteStep(step.id).subscribe({
                    next: (res) => {
                        if (res.success) this.load();
                        else this.toast('error', res.message || 'Delete failed');
                    },
                    error: (err) => this.toast('error', err?.error?.message || 'Delete failed')
                });
            }
        });
    }

    showError(name: string): boolean {
        const c = this.form.get(name);
        return !!c && c.invalid && (c.touched || c.dirty);
    }

    private toast(severity: 'success' | 'error', detail: string) {
        this.messageService.add({ severity, summary: severity === 'success' ? 'Done' : 'Error', detail, life: 4000 });
    }
}
