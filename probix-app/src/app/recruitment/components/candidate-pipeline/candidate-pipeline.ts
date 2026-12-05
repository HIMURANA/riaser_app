import { CommonModule } from '@angular/common';
import { Component, computed, inject, input, OnInit, output, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ConfirmationService, MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { DatePickerModule } from 'primeng/datepicker';
import { DialogModule } from 'primeng/dialog';
import { InputNumberModule } from 'primeng/inputnumber';
import { InputTextModule } from 'primeng/inputtext';
import { SkeletonModule } from 'primeng/skeleton';
import { TagModule } from 'primeng/tag';
import { TextareaModule } from 'primeng/textarea';
import { ToastModule } from 'primeng/toast';
import { ContentKeyEnum, PermissionEnum } from '@/core/models/permission.model';
import { MenuStore } from '@/store/user/menu.store';
import { CandidateStep, stepStatusSeverity, stepTypeIcon } from '../../models/hiring.model';
import { HiringService } from '../../services/hiring.service';

/** A candidate's progress through the hiring steps: start, schedule, record results. */
@Component({
    selector: 'app-candidate-pipeline',
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, ConfirmDialogModule, DatePickerModule, DialogModule, InputNumberModule, InputTextModule, SkeletonModule, TagModule, TextareaModule, ToastModule],
    providers: [MessageService, ConfirmationService],
    templateUrl: './candidate-pipeline.html'
})
export class CandidatePipeline implements OnInit {
    candidateId = input.required<number>();
    /** Candidate has a circular (steps come from it). */
    hasCircular = input.required<boolean>();
    isRejected = input<boolean>(false);

    /** Candidate status may have changed (rejected / moved to in-process) — parent should reload. */
    changed = output<void>();
    /** User wants to message the candidate about this step. */
    contact = output<CandidateStep>();

    private fb = inject(FormBuilder);
    private service = inject(HiringService);
    private messageService = inject(MessageService);
    private confirmationService = inject(ConfirmationService);
    private menuStore = inject(MenuStore);

    stepStatusSeverity = stepStatusSeverity;
    stepTypeIcon = stepTypeIcon;

    canWrite = computed(() => this.menuStore.hasPermission(ContentKeyEnum.HiringPipeline, PermissionEnum.Write));

    steps = signal<CandidateStep[]>([]);
    loading = signal(true);
    busy = signal(false);
    allPassed = computed(() => this.steps().length > 0 && this.steps().every((s) => s.status === 'Passed' || s.status === 'Skipped'));

    // schedule dialog
    scheduleOpen = false;
    scheduleStep: CandidateStep | null = null;
    scheduleForm = this.fb.group({
        when: [null as Date | null, Validators.required],
        venue: ['', Validators.maxLength(500)],
        interviewer: ['', Validators.maxLength(255)]
    });

    // result dialog
    resultOpen = false;
    resultStep: CandidateStep | null = null;
    resultForm = this.fb.group({
        score: [null as number | null, Validators.min(0)],
        remark: ['']
    });

    ngOnInit(): void {
        this.load();
    }

    load() {
        this.service.getCandidateSteps(this.candidateId()).subscribe({
            next: (res) => {
                this.steps.set(res.success ? (res.data ?? []) : []);
                this.loading.set(false);
            },
            error: () => this.loading.set(false)
        });
    }

    /** The step that currently needs action (first not passed/skipped). */
    isCurrent(step: CandidateStep): boolean {
        const current = this.steps().find((s) => s.status !== 'Passed' && s.status !== 'Skipped');
        return current?.id === step.id;
    }

    start() {
        this.busy.set(true);
        this.service.start(this.candidateId()).subscribe({
            next: (res) => {
                this.busy.set(false);
                if (res.success) {
                    this.toast('success', res.added ? `${res.added} step${res.added === 1 ? '' : 's'} added` : 'Already up to date');
                    this.load();
                    this.changed.emit();
                } else {
                    this.toast('error', res.message || 'Could not start the hiring process');
                }
            },
            error: (err) => {
                this.busy.set(false);
                this.toast('error', err?.error?.message || 'Could not start the hiring process');
            }
        });
    }

    // ── Schedule ──
    openSchedule(step: CandidateStep) {
        this.scheduleStep = step;
        this.scheduleForm.reset({ when: step.scheduled_at ? new Date(step.scheduled_at) : null, venue: step.venue ?? '', interviewer: step.interviewer ?? '' });
        this.scheduleOpen = true;
    }

    saveSchedule() {
        if (this.scheduleForm.invalid || !this.scheduleStep) {
            this.scheduleForm.markAllAsTouched();
            return;
        }
        const v = this.scheduleForm.getRawValue();
        this.busy.set(true);
        this.service.schedule(this.scheduleStep.id, v.when!.getTime(), v.venue?.trim() || null, v.interviewer?.trim() || null).subscribe({
            next: (res) => {
                this.busy.set(false);
                if (res.success) {
                    this.scheduleOpen = false;
                    this.toast('success', 'Scheduled');
                    this.load();
                    this.changed.emit();
                } else {
                    this.toast('error', res.message || 'Could not schedule');
                }
            },
            error: (err) => {
                this.busy.set(false);
                this.toast('error', err?.error?.message || 'Could not schedule');
            }
        });
    }

    // ── Result ──
    openResult(step: CandidateStep) {
        this.resultStep = step;
        this.resultForm.reset({ score: step.score, remark: step.remark ?? '' });
        this.resultOpen = true;
    }

    /** Live check against the step's pass mark. */
    scoreVerdict(): 'meets' | 'below' | null {
        const mark = this.resultStep?.pass_mark;
        const score = this.resultForm.controls.score.value;
        if (mark == null || score == null) return null;
        return score >= mark ? 'meets' : 'below';
    }

    canPass(): boolean {
        const mark = this.resultStep?.pass_mark;
        if (mark == null) return true;
        return this.scoreVerdict() === 'meets';
    }

    submitResult(outcome: 'Passed' | 'Failed') {
        const step = this.resultStep;
        if (!step) return;
        const record = () => {
            const v = this.resultForm.getRawValue();
            this.busy.set(true);
            this.service.recordResult(step.id, outcome, v.score, v.remark?.trim() || null).subscribe({
                next: (res) => {
                    this.busy.set(false);
                    if (!res.success) return this.toast('error', res.message || 'Could not save the result');
                    this.resultOpen = false;
                    this.toast('success', res.candidate_rejected ? 'Marked as failed — candidate rejected' : res.all_steps_passed ? 'Passed — all steps complete!' : 'Marked as passed');
                    this.load();
                    this.changed.emit();
                },
                error: (err) => {
                    this.busy.set(false);
                    this.toast('error', err?.error?.message || 'Could not save the result');
                }
            });
        };

        if (outcome === 'Failed') {
            this.confirmationService.confirm({
                message: 'Failing a step rejects the candidate. You can undo this by resetting the step.',
                header: 'Mark as failed?',
                icon: 'pi pi-exclamation-triangle',
                acceptButtonStyleClass: 'p-button-danger',
                accept: record
            });
        } else {
            record();
        }
    }

    skip(step: CandidateStep) {
        this.confirmationService.confirm({
            message: `Skip <strong>${step.step_name}</strong> for this candidate? It will count as complete.`,
            header: 'Skip step',
            icon: 'pi pi-forward',
            accept: () => this.run(this.service.skip(step.id), 'Step skipped')
        });
    }

    reset(step: CandidateStep) {
        this.confirmationService.confirm({
            message: `Clear the result of <strong>${step.step_name}</strong> so it can be recorded again?`,
            header: 'Reset step',
            icon: 'pi pi-replay',
            accept: () => this.run(this.service.reset(step.id), 'Step reset')
        });
    }

    private run(call: ReturnType<HiringService['skip']>, success: string) {
        this.busy.set(true);
        call.subscribe({
            next: (res) => {
                this.busy.set(false);
                if (res.success) {
                    this.toast('success', success);
                    this.load();
                    this.changed.emit();
                } else {
                    this.toast('error', res.message || 'Action failed');
                }
            },
            error: (err) => {
                this.busy.set(false);
                this.toast('error', err?.error?.message || 'Action failed');
            }
        });
    }

    private toast(severity: 'success' | 'error', detail: string) {
        this.messageService.add({ severity, summary: severity === 'success' ? 'Done' : 'Error', detail, life: 4000 });
    }
}
