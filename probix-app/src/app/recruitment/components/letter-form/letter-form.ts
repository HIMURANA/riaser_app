import { CommonModule } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { DatePickerModule } from 'primeng/datepicker';
import { InputNumberModule } from 'primeng/inputnumber';
import { InputTextModule } from 'primeng/inputtext';
import { SkeletonModule } from 'primeng/skeleton';
import { TextareaModule } from 'primeng/textarea';
import { ToastModule } from 'primeng/toast';
import { forkJoin, of } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { localDateToUtcMs, utcMsToLocalDate } from '@/shared/utils/calendar-date.util';
import { LETTER_TYPE_LABEL, Letter, LetterRequest, LetterType, ReadyCandidate } from '../../models/letter.model';
import { LetterService } from '../../services/letter.service';

/** Create (from a ready candidate or an accepted offer) or edit a draft offer / appointment letter. */
@Component({
    selector: 'app-letter-form',
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, DatePickerModule, InputNumberModule, InputTextModule, SkeletonModule, TextareaModule, ToastModule],
    providers: [MessageService],
    templateUrl: './letter-form.html'
})
export class LetterForm implements OnInit {
    private fb = inject(FormBuilder);
    private route = inject(ActivatedRoute);
    private router = inject(Router);
    private service = inject(LetterService);
    private messageService = inject(MessageService);

    typeLabel = LETTER_TYPE_LABEL;
    today = new Date();

    letterId = signal<number | null>(null);
    isEdit = computed(() => this.letterId() !== null);
    candidateId = signal<number>(0);
    candidateName = signal('');
    type = signal<LetterType>('Offer');
    loading = signal(true);
    saving = signal(false);
    rendering = signal(false);

    form = this.fb.group({
        designation: ['', [Validators.required, Validators.maxLength(255)]],
        department: ['', Validators.maxLength(255)],
        salary: [null as number | null, [Validators.required, Validators.min(1)]],
        joining_date: [null as Date | null],
        valid_until: [null as Date | null],
        signatory_name: ['', Validators.maxLength(255)],
        signatory_title: ['', Validators.maxLength(255)],
        body: ['', Validators.required]
    });

    ngOnInit(): void {
        const idParam = this.route.snapshot.paramMap.get('id');
        if (idParam) {
            this.letterId.set(+idParam);
            this.loadExisting(+idParam);
        } else {
            const q = this.route.snapshot.queryParamMap;
            this.candidateId.set(Number(q.get('candidate')));
            this.type.set(q.get('type') === 'Appointment' ? 'Appointment' : 'Offer');
            if (!this.candidateId()) {
                this.router.navigate(['/recruitment/offers']);
                return;
            }
            this.loadDefaults();
        }
        this.applyTypeValidators();
    }

    /** Offers need a validity date; appointments need a joining date. */
    private applyTypeValidators() {
        const c = this.form.controls;
        c.valid_until.setValidators(this.type() === 'Offer' ? [Validators.required] : []);
        c.joining_date.setValidators(this.type() === 'Appointment' ? [Validators.required] : []);
        c.valid_until.updateValueAndValidity();
        c.joining_date.updateValueAndValidity();
    }

    private loadExisting(id: number) {
        this.service.getById(id).subscribe({
            next: (res) => {
                if (!res.success || !res.data) {
                    this.toast('error', res.message || 'Letter not found');
                    this.router.navigate(['/recruitment/offers']);
                    return;
                }
                const l = res.data;
                if (l.status !== 'Draft') {
                    this.toast('error', 'Only drafts can be edited.');
                    this.router.navigate(['/recruitment/offers', id]);
                    return;
                }
                this.candidateId.set(l.candidate_id);
                this.candidateName.set(l.candidate_name);
                this.type.set(l.type);
                this.form.patchValue({
                    designation: l.designation,
                    department: l.department ?? '',
                    salary: l.salary,
                    joining_date: l.joining_date ? utcMsToLocalDate(l.joining_date) : null,
                    valid_until: l.valid_until ? utcMsToLocalDate(l.valid_until) : null,
                    signatory_name: l.signatory_name ?? '',
                    signatory_title: l.signatory_title ?? '',
                    body: l.body
                });
                this.applyTypeValidators();
                this.loading.set(false);
            },
            error: (err) => {
                this.toast('error', err?.error?.message || 'Failed to load the letter');
                this.loading.set(false);
            }
        });
    }

    /** Prefill from the candidate's ready entry (offer) or their accepted offer (appointment). */
    private loadDefaults() {
        forkJoin({
            ready: this.service.getReady().pipe(catchError(() => of(null))),
            letters: this.service.getAll(this.candidateId()).pipe(catchError(() => of(null)))
        }).subscribe(({ ready, letters }) => {
            const candidate: ReadyCandidate | undefined = ready?.data?.find((c) => c.id === this.candidateId());
            const history: Letter[] = letters?.data ?? [];
            const acceptedOffer = history.find((l) => l.type === 'Offer' && l.status === 'Accepted');
            this.candidateName.set(candidate?.name ?? history[0]?.candidate_name ?? 'Candidate');

            const inAWeek = new Date();
            inAWeek.setDate(inAWeek.getDate() + 7);
            const inAMonth = new Date();
            inAMonth.setDate(inAMonth.getDate() + 30);

            if (this.type() === 'Appointment' && acceptedOffer) {
                this.form.patchValue({
                    designation: acceptedOffer.designation,
                    department: acceptedOffer.department ?? '',
                    salary: acceptedOffer.salary,
                    joining_date: acceptedOffer.joining_date ? utcMsToLocalDate(acceptedOffer.joining_date) : inAMonth
                });
            } else {
                this.form.patchValue({
                    designation: candidate?.job_circular_title ?? candidate?.current_position ?? '',
                    department: candidate?.department ?? '',
                    salary: candidate?.expected_salary ?? null,
                    joining_date: inAMonth,
                    valid_until: inAWeek
                });
            }
            this.loading.set(false);
            if (this.form.controls.designation.value && this.form.controls.salary.value) this.renderBody();
        });
    }

    private request(includeBody: boolean): LetterRequest {
        const v = this.form.getRawValue();
        const text = (s: string | null) => (s && s.trim().length > 0 ? s.trim() : null);
        return {
            id: this.letterId() ?? undefined,
            candidate_id: this.candidateId(),
            type: this.type(),
            designation: (v.designation ?? '').trim(),
            department: text(v.department),
            salary: v.salary ?? 0,
            joining_date: v.joining_date ? localDateToUtcMs(v.joining_date) : null,
            valid_until: v.valid_until ? localDateToUtcMs(v.valid_until) : null,
            body: includeBody ? text(v.body) : null,
            signatory_name: text(v.signatory_name),
            signatory_title: text(v.signatory_title)
        };
    }

    /** Replaces the text with the default wording for the current details. */
    renderBody() {
        if (!this.form.controls.designation.value || !this.form.controls.salary.value) {
            this.toast('error', 'Enter the designation and salary first.');
            return;
        }
        this.rendering.set(true);
        this.service.render(this.request(false)).subscribe({
            next: (res) => {
                this.rendering.set(false);
                if (res.success && res.data) this.form.controls.body.setValue(res.data.body);
                else this.toast('error', res.message || 'Could not prepare the wording');
            },
            error: () => {
                this.rendering.set(false);
                this.toast('error', 'Could not prepare the wording');
            }
        });
    }

    save() {
        if (this.form.invalid) {
            this.form.markAllAsTouched();
            this.toast('error', 'Please fix the highlighted fields.');
            return;
        }
        this.saving.set(true);
        const request = this.request(true);
        if (this.isEdit()) {
            this.service.update(request).subscribe({
                next: (res) => (res.success ? this.done(this.letterId()!) : this.fail(res.message)),
                error: (err) => this.fail(err?.error?.message)
            });
        } else {
            this.service.add(request).subscribe({
                next: (res) => (res.success && res.data ? this.done(res.data.id) : this.fail(res.message)),
                error: (err) => this.fail(err?.error?.message)
            });
        }
    }

    private done(id: number) {
        this.saving.set(false);
        this.router.navigate(['/recruitment/offers', id]);
    }

    private fail(message?: string) {
        this.saving.set(false);
        this.toast('error', message || 'Could not save the letter');
    }

    cancel() {
        const id = this.letterId();
        this.router.navigate(id ? ['/recruitment/offers', id] : ['/recruitment/offers']);
    }

    showError(name: string): boolean {
        const c = this.form.get(name);
        return !!c && c.invalid && (c.touched || c.dirty);
    }

    private toast(severity: 'success' | 'error', detail: string) {
        this.messageService.add({ severity, summary: severity === 'success' ? 'Done' : 'Error', detail, life: 4500 });
    }
}
