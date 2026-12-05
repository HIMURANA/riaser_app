import { CommonModule } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { InputNumberModule } from 'primeng/inputnumber';
import { InputTextModule } from 'primeng/inputtext';
import { ProgressSpinnerModule } from 'primeng/progressspinner';
import { SelectModule } from 'primeng/select';
import { SkeletonModule } from 'primeng/skeleton';
import { TextareaModule } from 'primeng/textarea';
import { ToastModule } from 'primeng/toast';
import { AiParseStatus, CandidateRequest, CvExtractResult } from '../../models/candidate.model';
import { JobCircular } from '../../models/job-circular.model';
import { CandidateService } from '../../services/candidate.service';
import { JobCircularService } from '../../services/job-circular.service';

@Component({
    selector: 'app-candidate-form',
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, IconFieldModule, InputIconModule, InputNumberModule, InputTextModule, ProgressSpinnerModule, SelectModule, SkeletonModule, TextareaModule, ToastModule],
    providers: [MessageService],
    templateUrl: './candidate-form.html'
})
export class CandidateForm implements OnInit {
    private fb = inject(FormBuilder);
    private route = inject(ActivatedRoute);
    private router = inject(Router);
    private candidates = inject(CandidateService);
    private circulars = inject(JobCircularService);
    private messageService = inject(MessageService);

    readonly acceptedTypes = '.pdf,.docx,.jpg,.jpeg,.png';

    id = signal<number | null>(null);
    isEdit = computed(() => this.id() !== null);
    loading = signal(false);
    saving = signal(false);
    reading = signal(false);
    dragging = signal(false);
    duplicateId = signal<number | null>(null);

    circularOptions = signal<{ id: number; label: string }[]>([]);

    /** CV stored by the extract step (new candidates only); sent with the create request. */
    cv = signal<{ cv_file: string; cv_original_name: string; ai_status: AiParseStatus } | null>(null);
    aiNote = signal<string | null>(null);

    form = this.fb.group({
        job_circular_id: [null as number | null],
        name: ['', [Validators.required, Validators.maxLength(255)]],
        email: ['', [Validators.email, Validators.maxLength(255)]],
        phone: ['', Validators.maxLength(50)],
        current_company: ['', Validators.maxLength(255)],
        current_position: ['', Validators.maxLength(255)],
        experience_years: [null as number | null, [Validators.min(0), Validators.max(60)]],
        current_salary: [null as number | null, Validators.min(0)],
        expected_salary: [null as number | null, Validators.min(0)],
        education: ['', Validators.maxLength(1000)],
        skills: ['', Validators.maxLength(1000)],
        address: ['', Validators.maxLength(500)],
        summary: [''],
        cover_letter: [''],
        notes: ['']
    });

    ngOnInit(): void {
        this.loadCirculars();

        const idParam = this.route.snapshot.paramMap.get('id');
        if (idParam) {
            this.id.set(+idParam);
            this.loadExisting(+idParam);
        } else {
            const preset = Number(this.route.snapshot.queryParamMap.get('circular'));
            if (preset) this.form.patchValue({ job_circular_id: preset });
        }
    }

    private loadCirculars() {
        // Needs circular read permission; without it the picker is simply empty and the field stays optional.
        this.circulars.getAll().subscribe({
            next: (res) => {
                const list: JobCircular[] = res.success ? (res.data ?? []) : [];
                this.circularOptions.set(list.map((c) => ({ id: c.id, label: `${c.code} · ${c.title}${c.status !== 'Published' ? ` (${c.status})` : ''}` })));
            },
            error: () => this.circularOptions.set([])
        });
    }

    private loadExisting(id: number) {
        this.loading.set(true);
        this.candidates.getById(id).subscribe({
            next: (res) => {
                if (!res.success || !res.data) {
                    this.toast('error', res.message || 'Candidate not found');
                    this.router.navigate(['/recruitment/candidates']);
                    return;
                }
                const c = res.data;
                this.form.patchValue({
                    job_circular_id: c.job_circular_id,
                    name: c.name,
                    email: c.email ?? '',
                    phone: c.phone ?? '',
                    current_company: c.current_company ?? '',
                    current_position: c.current_position ?? '',
                    experience_years: c.experience_years,
                    current_salary: c.current_salary,
                    expected_salary: c.expected_salary,
                    education: c.education ?? '',
                    skills: c.skills ?? '',
                    address: c.address ?? '',
                    summary: c.summary ?? '',
                    cover_letter: c.cover_letter ?? '',
                    notes: c.notes ?? ''
                });
                this.loading.set(false);
            },
            error: (err) => {
                this.toast('error', err?.error?.message || 'Failed to load candidate');
                this.loading.set(false);
            }
        });
    }

    // ── CV upload (new candidate) ─────────────────────────────────────────────

    onFileInput(event: Event) {
        const input = event.target as HTMLInputElement;
        const file = input.files?.[0];
        input.value = '';
        if (file) this.readCv(file);
    }

    onDrop(event: DragEvent) {
        event.preventDefault();
        this.dragging.set(false);
        const file = event.dataTransfer?.files?.[0];
        if (file) this.readCv(file);
    }

    onDragOver(event: DragEvent) {
        event.preventDefault();
        this.dragging.set(true);
    }

    private readCv(file: File) {
        if (file.size > 5 * 1024 * 1024) {
            this.toast('error', 'The CV is larger than 5 MB.');
            return;
        }
        this.reading.set(true);
        this.aiNote.set(null);
        this.candidates.extractCv(file).subscribe({
            next: (res) => {
                this.reading.set(false);
                if (!res.success || !res.data) {
                    this.toast('error', res.message || 'Could not read the CV');
                    return;
                }
                const data = res.data;
                this.cv.set({ cv_file: data.cv_file, cv_original_name: data.cv_original_name, ai_status: data.ai_status });
                this.prefill(data);
            },
            error: (err) => {
                this.reading.set(false);
                this.toast('error', err?.error?.message || 'Could not upload the CV');
            }
        });
    }

    /** Fills only the fields the user hasn't typed into, so reading a CV never overwrites their input. */
    private prefill(data: CvExtractResult) {
        const x = data.extracted;
        if (!x) {
            this.aiNote.set(data.ai_message || 'The CV was attached, but its details could not be read. Please fill them in.');
            return;
        }
        const f = this.form.controls;
        const setText = (control: (typeof f)[keyof typeof f], value: string | null) => {
            if (value && !String(control.value ?? '').trim()) control.setValue(value as never);
        };
        const setNum = (control: (typeof f)['experience_years'], value: number | null) => {
            if (value != null && control.value == null) control.setValue(value);
        };
        setText(f.name, x.name);
        setText(f.email, x.email);
        setText(f.phone, x.phone);
        setText(f.current_company, x.current_company);
        setText(f.current_position, x.current_position);
        setText(f.education, x.education);
        setText(f.skills, x.skills);
        setText(f.address, x.address);
        setText(f.summary, x.summary);
        setNum(f.experience_years, x.experience_years);
        setNum(f.current_salary, x.current_salary);
        setNum(f.expected_salary, x.expected_salary);
        this.aiNote.set('Details were filled from the CV. Please check them before saving.');
    }

    removeCv() {
        this.cv.set(null);
        this.aiNote.set(null);
    }

    // ── Save ──────────────────────────────────────────────────────────────────

    private buildRequest(): CandidateRequest {
        const v = this.form.getRawValue();
        const text = (s: string | null) => (s && s.trim().length > 0 ? s.trim() : null);
        const cv = this.cv();
        return {
            id: this.id() ?? undefined,
            job_circular_id: v.job_circular_id,
            name: (v.name ?? '').trim(),
            email: text(v.email),
            phone: text(v.phone),
            current_company: text(v.current_company),
            current_position: text(v.current_position),
            experience_years: v.experience_years,
            current_salary: v.current_salary,
            expected_salary: v.expected_salary,
            education: text(v.education),
            skills: text(v.skills),
            address: text(v.address),
            summary: text(v.summary),
            cover_letter: text(v.cover_letter),
            notes: text(v.notes),
            ...(cv && !this.isEdit() ? { cv_file: cv.cv_file, cv_original_name: cv.cv_original_name, ai_status: cv.ai_status } : {})
        };
    }

    save() {
        this.duplicateId.set(null);
        const v = this.form.getRawValue();
        if (this.form.invalid) {
            this.form.markAllAsTouched();
            this.toast('error', 'Please fix the highlighted fields.');
            return;
        }
        if (!v.email?.trim() && !v.phone?.trim()) {
            this.toast('error', 'Enter an email or a phone number so the candidate can be contacted.');
            return;
        }

        this.saving.set(true);
        const request = this.buildRequest();

        if (this.isEdit()) {
            this.candidates.update(request).subscribe({
                next: (res) => (res.success ? this.done(this.id()!, 'Candidate updated') : this.fail(res.message, res.duplicate_id)),
                error: (err) => this.fail(err?.error?.message)
            });
        } else {
            this.candidates.add(request).subscribe({
                next: (res) => (res.success && res.data ? this.done(res.data.id, 'Candidate added') : this.fail(res.message, res.duplicate_id)),
                error: (err) => this.fail(err?.error?.message)
            });
        }
    }

    private done(id: number, message: string) {
        this.saving.set(false);
        this.toast('success', message);
        this.router.navigate(['/recruitment/candidates', id]);
    }

    private fail(message?: string, duplicateId?: number) {
        this.saving.set(false);
        this.duplicateId.set(duplicateId ?? null);
        this.toast('error', message || 'Could not save the candidate');
    }

    openDuplicate() {
        const id = this.duplicateId();
        if (id) this.router.navigate(['/recruitment/candidates', id]);
    }

    cancel() {
        const id = this.id();
        this.router.navigate(id ? ['/recruitment/candidates', id] : ['/recruitment/candidates']);
    }

    /** The only required items, ticked live as the form is filled in. */
    requirements(): { label: string; done: boolean }[] {
        const f = this.form.controls;
        return [
            { label: 'Full name', done: !!f.name.value?.trim() },
            { label: 'An email address or a phone number', done: !!(f.email.value?.trim() || f.phone.value?.trim()) }
        ];
    }

    showError(name: string): boolean {
        const control = this.form.get(name);
        return !!control && control.invalid && (control.touched || control.dirty);
    }

    private toast(severity: 'success' | 'error', detail: string) {
        this.messageService.add({ severity, summary: severity === 'success' ? 'Done' : 'Error', detail, life: 4500 });
    }
}
