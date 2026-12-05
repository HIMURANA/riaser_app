import { CommonModule } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, ValidatorFn, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { DatePickerModule } from 'primeng/datepicker';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { InputNumberModule } from 'primeng/inputnumber';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { SkeletonModule } from 'primeng/skeleton';
import { TextareaModule } from 'primeng/textarea';
import { ToastModule } from 'primeng/toast';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { MasterDataStore } from '@/store/master/master-data.store';
import { localDateToUtcMs, utcMsToLocalDate } from '@/shared/utils/calendar-date.util';
import { EMPLOYMENT_TYPE_OPTIONS, JobCircular, JobCircularRequest, skillList } from '../../models/job-circular.model';
import { JobCircularService } from '../../services/job-circular.service';

/** Cross-field check: `min` must not exceed `max` (either may be empty). */
function minMax(minKey: string, maxKey: string, errorKey: string): ValidatorFn {
    return (group: AbstractControl): ValidationErrors | null => {
        const min = group.get(minKey)?.value;
        const max = group.get(maxKey)?.value;
        return min != null && max != null && min > max ? { [errorKey]: true } : null;
    };
}

@Component({
    selector: 'app-job-circular-form',
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, DatePickerModule, IconFieldModule, InputIconModule, InputNumberModule, InputTextModule, SelectModule, SkeletonModule, TextareaModule, ToastModule, ToggleSwitchModule],
    providers: [MessageService],
    templateUrl: './job-circular-form.html'
})
export class JobCircularForm implements OnInit {
    private fb = inject(FormBuilder);
    private route = inject(ActivatedRoute);
    private router = inject(Router);
    private service = inject(JobCircularService);
    private messageService = inject(MessageService);
    private masterStore = inject(MasterDataStore);

    employmentTypes = EMPLOYMENT_TYPE_OPTIONS;
    departments = computed(() => this.masterStore.items().departments);
    branches = computed(() => this.masterStore.items().branches);
    today = new Date();

    id = signal<number | null>(null);
    isEdit = computed(() => this.id() !== null);
    loading = signal(false);
    saving = signal(false);
    current = signal<JobCircular | null>(null);

    form = this.fb.group(
        {
            title: ['', [Validators.required, Validators.maxLength(255)]],
            department_id: [null as number | null],
            branch_id: [null as number | null],
            location: ['', Validators.maxLength(255)],
            employment_type: ['FullTime' as JobCircularRequest['employment_type'], Validators.required],
            vacancy: [1, [Validators.required, Validators.min(1), Validators.max(10000)]],
            experience_min: [null as number | null, [Validators.min(0), Validators.max(60)]],
            experience_max: [null as number | null, [Validators.min(0), Validators.max(60)]],
            education: ['', Validators.maxLength(500)],
            skills: ['', Validators.maxLength(1000)],
            salary_min: [null as number | null, Validators.min(0)],
            salary_max: [null as number | null, Validators.min(0)],
            is_salary_negotiable: [false],
            deadline: [null as Date | null],
            description: [''],
            responsibilities: [''],
            requirements: [''],
            benefits: ['']
        },
        { validators: [minMax('experience_min', 'experience_max', 'experienceRange'), minMax('salary_min', 'salary_max', 'salaryRange')] }
    );

    skillTags = computed(() => skillList(this.skillsValue()));

    /** What is still missing before the circular can be published (live as the form changes). */
    checklist(): { label: string; done: boolean; required: boolean }[] {
        const f = this.form.controls;
        return [
            { label: 'Job title', done: !!f.title.value?.trim(), required: true },
            { label: 'About the role (description)', done: !!f.description.value?.trim(), required: true },
            { label: 'At least 1 vacancy', done: (f.vacancy.value ?? 0) >= 1, required: true },
            { label: 'Application deadline', done: !!f.deadline.value, required: false },
            { label: 'Salary or "negotiable"', done: f.salary_min.value != null || f.salary_max.value != null || !!f.is_salary_negotiable.value, required: false },
            { label: 'Skills or requirements', done: !!(f.skills.value?.trim() || f.requirements.value?.trim()), required: false }
        ];
    }
    private skillsValue = signal('');

    ngOnInit(): void {
        this.form.controls.skills.valueChanges.subscribe((v) => this.skillsValue.set(v ?? ''));

        const idParam = this.route.snapshot.paramMap.get('id');
        if (idParam) {
            this.id.set(+idParam);
            this.loadExisting(+idParam);
        }
    }

    private loadExisting(id: number) {
        this.loading.set(true);
        this.service.getById(id).subscribe({
            next: (res) => {
                if (!res.success || !res.data) {
                    this.toast('error', res.message || 'Job circular not found');
                    this.router.navigate(['/recruitment/job-circulars']);
                    return;
                }
                const c = res.data;
                this.current.set(c);
                this.form.patchValue({
                    title: c.title,
                    department_id: c.department_id,
                    branch_id: c.branch_id,
                    location: c.location ?? '',
                    employment_type: c.employment_type,
                    vacancy: c.vacancy,
                    experience_min: c.experience_min,
                    experience_max: c.experience_max,
                    education: c.education ?? '',
                    skills: c.skills ?? '',
                    salary_min: c.salary_min,
                    salary_max: c.salary_max,
                    is_salary_negotiable: c.is_salary_negotiable,
                    deadline: c.deadline != null ? utcMsToLocalDate(c.deadline) : null,
                    description: c.description ?? '',
                    responsibilities: c.responsibilities ?? '',
                    requirements: c.requirements ?? '',
                    benefits: c.benefits ?? ''
                });
                this.loading.set(false);
            },
            error: (err) => {
                this.toast('error', err?.error?.message || 'Failed to load job circular');
                this.loading.set(false);
            }
        });
    }

    private buildRequest(): JobCircularRequest {
        const v = this.form.getRawValue();
        const text = (s: string | null) => (s && s.trim().length > 0 ? s.trim() : null);
        return {
            id: this.id() ?? undefined,
            title: (v.title ?? '').trim(),
            department_id: v.department_id,
            branch_id: v.branch_id,
            location: text(v.location),
            employment_type: v.employment_type!,
            vacancy: v.vacancy ?? 1,
            experience_min: v.experience_min,
            experience_max: v.experience_max,
            salary_min: v.salary_min,
            salary_max: v.salary_max,
            is_salary_negotiable: !!v.is_salary_negotiable,
            education: text(v.education),
            skills: skillList(v.skills).join(', ') || null,
            description: text(v.description),
            responsibilities: text(v.responsibilities),
            requirements: text(v.requirements),
            benefits: text(v.benefits),
            deadline: v.deadline ? localDateToUtcMs(v.deadline) : null
        };
    }

    save(publish = false) {
        if (this.form.invalid) {
            this.form.markAllAsTouched();
            this.toast('error', 'Please fix the highlighted fields.');
            return;
        }
        this.saving.set(true);
        const request = this.buildRequest();

        if (this.isEdit()) {
            this.service.update(request).subscribe({
                next: (res) => {
                    if (!res.success) return this.fail(res.message || 'Update failed');
                    this.afterSave(this.id()!, publish, 'Circular updated');
                },
                error: (err) => this.fail(err?.error?.message || 'Update failed')
            });
        } else {
            this.service.add(request).subscribe({
                next: (res) => {
                    if (!res.success || !res.data) return this.fail(res.message || 'Create failed');
                    this.afterSave(res.data.id, publish, `Circular ${res.data.code} created`);
                },
                error: (err) => this.fail(err?.error?.message || 'Create failed')
            });
        }
    }

    private afterSave(id: number, publish: boolean, message: string) {
        if (!publish) {
            this.saving.set(false);
            this.toast('success', message);
            this.router.navigate(['/recruitment/job-circulars', id]);
            return;
        }
        this.service.setStatus(id, 'Published').subscribe({
            next: (res) => {
                this.saving.set(false);
                if (res.success) {
                    this.toast('success', `${message} and published`);
                    this.router.navigate(['/recruitment/job-circulars', id]);
                } else {
                    // Saved, but not publishable yet (e.g. missing description / past deadline). Keep the user on the edit form.
                    this.toast('error', `Saved, but not published: ${res.message}`);
                    if (!this.isEdit()) this.router.navigate(['/recruitment/job-circulars', id, 'edit']);
                }
            },
            error: (err) => {
                this.saving.set(false);
                this.toast('error', `Saved, but publishing failed: ${err?.error?.message || 'unknown error'}`);
                if (!this.isEdit()) this.router.navigate(['/recruitment/job-circulars', id, 'edit']);
            }
        });
    }

    cancel() {
        const id = this.id();
        this.router.navigate(id ? ['/recruitment/job-circulars', id] : ['/recruitment/job-circulars']);
    }

    showError(name: string, error?: string): boolean {
        const control = this.form.get(name);
        if (!control || !(control.touched || control.dirty)) return false;
        return error ? control.hasError(error) : control.invalid;
    }

    private fail(message: string) {
        this.saving.set(false);
        this.toast('error', message);
    }

    private toast(severity: 'success' | 'error', detail: string) {
        this.messageService.add({ severity, summary: severity === 'success' ? 'Done' : 'Error', detail, life: 4000 });
    }
}
