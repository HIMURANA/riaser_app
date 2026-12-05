import { CommonModule } from '@angular/common';
import { Clipboard } from '@angular/cdk/clipboard';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormArray, FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { environment } from '@/environments/environment';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { CheckboxModule } from 'primeng/checkbox';
import { DatePickerModule } from 'primeng/datepicker';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { InputNumberModule } from 'primeng/inputnumber';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { SelectButtonModule } from 'primeng/selectbutton';
import { SkeletonModule } from 'primeng/skeleton';
import { TextareaModule } from 'primeng/textarea';
import { ToastModule } from 'primeng/toast';
import { forkJoin, of } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { CandidateService } from '@/recruitment/services/candidate.service';
import { LetterService } from '@/recruitment/services/letter.service';
import { Candidate } from '@/recruitment/models/candidate.model';
import { Letter } from '@/recruitment/models/letter.model';
import { localDateToUtcMs, utcMsToLocalDate } from '@/shared/utils/calendar-date.util';
import { MasterDataStore } from '@/store/master/master-data.store';
import { EmployeeCreateRequest, EmployeeCreated, RoleOption } from '../../models/employee-onboarding.model';
import { EmployeeOnboardingService } from '../../services/employee-onboarding.service';

/** HR adds a new employee: the sign-up fields plus joining date, roles and (optionally) the starting salary. */
@Component({
    selector: 'app-employee-create',
    imports: [
        CommonModule,
        FormsModule,
        ReactiveFormsModule,
        ButtonModule,
        CheckboxModule,
        DatePickerModule,
        IconFieldModule,
        InputIconModule,
        InputNumberModule,
        InputTextModule,
        SelectModule,
        SelectButtonModule,
        SkeletonModule,
        TextareaModule,
        ToastModule
    ],
    providers: [MessageService],
    templateUrl: './employee-create.html'
})
export class EmployeeCreate implements OnInit {
    private fb = inject(FormBuilder);
    private route = inject(ActivatedRoute);
    private router = inject(Router);
    private service = inject(EmployeeOnboardingService);
    private candidates = inject(CandidateService);
    private letters = inject(LetterService);
    private masterStore = inject(MasterDataStore);
    private messageService = inject(MessageService);
    private clipboard = inject(Clipboard);

    today = new Date();
    branches = computed(() => this.masterStore.items().branches);
    roles = signal<RoleOption[]>([]);
    roleOptions = computed(() => this.roles().map((r) => ({ id: r.id, label: r.department?.name ? `${r.name} · ${r.department.name}` : r.name })));

    passwordModes = [
        { label: 'Generate for me', value: 'auto' },
        { label: 'I will set it', value: 'manual' }
    ];
    passwordMode = signal<'auto' | 'manual'>('auto');
    showPassword = signal(false);

    candidate = signal<Candidate | null>(null);
    hiredAs = signal<string | null>(null);
    loading = signal(true);
    saving = signal(false);
    created = signal<EmployeeCreated | null>(null);

    form = this.fb.group({
        name: ['', [Validators.required, Validators.maxLength(500)]],
        phone: ['', [Validators.required, Validators.maxLength(100)]],
        email: ['', [Validators.required, Validators.email, Validators.maxLength(100)]],
        password: [''],
        employee_id: ['', Validators.maxLength(100)],
        joining_date: [null as Date | null, Validators.required],
        dob: [null as Date | null],
        alternative_phone: ['', Validators.maxLength(100)],
        address: [''],
        gross_salary: [null as number | null, Validators.min(0)],
        send_welcome_email: [false],
        roles: this.fb.array([this.newRole()])
    });

    get rolesArray(): FormArray {
        return this.form.controls.roles as FormArray;
    }

    private newRole(): ReturnType<FormBuilder['group']> {
        return this.fb.group({ role_id: [null as number | null, Validators.required], branch_id: [null as number | null, Validators.required] });
    }

    ngOnInit(): void {
        const candidateId = Number(this.route.snapshot.queryParamMap.get('candidate'));
        forkJoin({
            roles: this.service.getRoles().pipe(catchError(() => of(null))),
            candidate: candidateId ? this.candidates.getById(candidateId).pipe(catchError(() => of(null))) : of(null),
            letters: candidateId ? this.letters.getAll(candidateId).pipe(catchError(() => of(null))) : of(null)
        }).subscribe(({ roles, candidate, letters }) => {
            this.roles.set(roles?.data ?? []);
            if (candidate?.data) this.prefillFromCandidate(candidate.data, letters?.data ?? []);
            else if (candidateId) this.toast('error', 'Could not load the candidate. You can still add the employee by hand.');
            this.loading.set(false);
        });
    }

    private prefillFromCandidate(c: Candidate, letters: Letter[]) {
        if (c.user_id) {
            this.toast('error', 'This candidate has already been converted to an employee.');
            this.router.navigate(['/profile', c.user_id]);
            return;
        }
        this.candidate.set(c);

        // The most binding letter wins: accepted appointment, then accepted offer, then a sent appointment.
        const letter = letters.find((l) => l.type === 'Appointment' && l.status === 'Accepted') ?? letters.find((l) => l.type === 'Offer' && l.status === 'Accepted') ?? letters.find((l) => l.type === 'Appointment' && l.status === 'Sent');
        const joiningFromAppointment = letters.find((l) => l.type === 'Appointment' && l.joining_date)?.joining_date ?? letter?.joining_date ?? null;

        this.form.patchValue({
            name: c.name,
            email: c.email ?? '',
            phone: c.phone ?? '',
            address: c.address ?? '',
            joining_date: joiningFromAppointment ? utcMsToLocalDate(joiningFromAppointment) : null,
            gross_salary: letter?.salary ?? null
        });
        if (letter) this.hiredAs.set([letter.designation, letter.department].filter(Boolean).join(' · '));
    }

    addRole() {
        this.rolesArray.push(this.newRole());
    }

    removeRole(index: number) {
        if (this.rolesArray.length > 1) this.rolesArray.removeAt(index);
    }

    setPasswordMode(mode: 'auto' | 'manual') {
        this.passwordMode.set(mode);
        const control = this.form.controls.password;
        control.setValidators(mode === 'manual' ? [Validators.required, Validators.minLength(6)] : []);
        if (mode === 'auto') control.setValue('');
        control.updateValueAndValidity();
    }

    save() {
        if (this.form.invalid) {
            this.form.markAllAsTouched();
            this.toast('error', 'Please fix the highlighted fields.');
            return;
        }
        const v = this.form.getRawValue();
        const text = (s: string | null | undefined) => (s && s.trim().length > 0 ? s.trim() : null);

        const request: EmployeeCreateRequest = {
            name: (v.name ?? '').trim(),
            phone: (v.phone ?? '').trim(),
            email: (v.email ?? '').trim(),
            password: this.passwordMode() === 'manual' ? text(v.password) : null,
            employee_id: text(v.employee_id),
            joining_date: v.joining_date ? localDateToUtcMs(v.joining_date) : null,
            dob: v.dob ? localDateToUtcMs(v.dob) : null,
            alternative_phone: text(v.alternative_phone),
            address: text(v.address),
            roles: (v.roles as { role_id: number; branch_id: number }[]).map((r) => ({ role_id: r.role_id, branch_id: r.branch_id })),
            gross_salary: v.gross_salary && v.gross_salary > 0 ? v.gross_salary : null,
            candidate_id: this.candidate()?.id ?? null,
            send_welcome_email: !!v.send_welcome_email
        };

        this.saving.set(true);
        this.service.create(request).subscribe({
            next: (res) => {
                this.saving.set(false);
                if (res.success && res.data) {
                    this.created.set(res.data);
                } else if (environment.demo && res.success) {
                    // Read-only demo: nothing was saved, but show the success screen so the whole flow can be explored.
                    this.created.set({ id: 0, name: request.name, email: request.email, phone: request.phone, password: request.password ?? 'Demo@1234', email_sent: false, email_error: null, leave_balances: [] });
                } else {
                    this.toast('error', res.message || 'Could not create the employee');
                }
            },
            error: (err) => {
                this.saving.set(false);
                this.toast('error', err?.error?.message || 'Could not create the employee');
            }
        });
    }

    copy(text: string, what: string) {
        const ok = this.clipboard.copy(text);
        this.toast(ok ? 'success' : 'error', ok ? `${what} copied` : 'Copy failed');
    }

    openProfile() {
        const c = this.created();
        if (c) this.router.navigate(['/profile', c.id]);
    }

    addAnother() {
        this.created.set(null);
        this.candidate.set(null);
        this.hiredAs.set(null);
        this.form.reset({ send_welcome_email: false });
        this.rolesArray.clear();
        this.rolesArray.push(this.newRole());
        this.setPasswordMode('auto');
        this.router.navigate(['/profile/create']);
    }

    backToList() {
        this.router.navigate(['/profile/list']);
    }

    /** The required items, ticked live as the form is filled in. */
    requirements(): { label: string; done: boolean }[] {
        const f = this.form.controls;
        const rolesOk = this.rolesArray.length > 0 && this.rolesArray.controls.every((g) => !!g.get('role_id')?.value && !!g.get('branch_id')?.value);
        return [
            { label: 'Full name', done: !!f.name.value?.trim() },
            { label: 'A valid email address', done: !!f.email.value?.trim() && f.email.valid },
            { label: 'A phone number', done: !!f.phone.value?.trim() },
            { label: 'Joining date', done: !!f.joining_date.value },
            { label: 'At least one role and branch', done: rolesOk },
            { label: 'A password (if you chose to set it)', done: this.passwordMode() === 'auto' || (f.password.value ?? '').length >= 6 }
        ];
    }

    showError(name: string): boolean {
        const c = this.form.get(name);
        return !!c && c.invalid && (c.touched || c.dirty);
    }

    private toast(severity: 'success' | 'error', detail: string) {
        this.messageService.add({ severity, summary: severity === 'success' ? 'Done' : 'Error', detail, life: 5000 });
    }
}
