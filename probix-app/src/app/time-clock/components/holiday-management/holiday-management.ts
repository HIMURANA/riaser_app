import { Component, OnInit, OnDestroy, signal, computed, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Subject, takeUntil } from 'rxjs';
import { MessageService, ConfirmationService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { DatePickerModule } from 'primeng/datepicker';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { TagModule } from 'primeng/tag';
import { TooltipModule } from 'primeng/tooltip';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { TextareaModule } from 'primeng/textarea';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { ToastModule } from 'primeng/toast';
import { SkeletonModule } from 'primeng/skeleton';
import { TimeClockService } from '@/time-clock/time-clock.service';
import { HolidayResponse, HolidayRequest, EHolidayType } from '@/time-clock/models/time-clock.model';
import { localDateToUtcMs, utcMsToLocalDate } from '@/shared/utils/calendar-date.util';

interface HolidayTypeOption {
    label: string;
    value: EHolidayType;
}
interface MonthGroup {
    month: number;
    monthName: string;
    holidays: HolidayResponse[];
}

@Component({
    selector: 'app-holiday-management',
    standalone: true,
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, DatePickerModule, DialogModule, InputTextModule, SelectModule, TagModule, TooltipModule, ToggleSwitchModule, TextareaModule, ConfirmDialogModule, ToastModule, SkeletonModule],
    providers: [MessageService, ConfirmationService],
    templateUrl: './holiday-management.html',
    styleUrl: './holiday-management.scss'
})
export class HolidayManagement implements OnInit, OnDestroy {
    private destroy$ = new Subject<void>();
    private fb = inject(FormBuilder);

    // ── State ───────────────────────────────────────────
    selectedYear = signal(new Date().getFullYear());
    holidays = signal<HolidayResponse[]>([]);
    isLoading = signal(false);
    dialogVisible = false;
    editingHoliday: HolidayResponse | null = null;
    isSubmitting = false;
    today = new Date().getFullYear();

    // ── Form ────────────────────────────────────────────
    form!: FormGroup;

    monthNames = ['January', 'February', 'March', 'April', 'May', 'June', 'July', 'August', 'September', 'October', 'November', 'December'];

    holidayTypeOptions: HolidayTypeOption[] = [
        { label: '🏛 Public Holiday', value: 'PublicHoliday' },
        { label: '🕌 Custom Holiday', value: 'CustomHoliday' }
    ];

    // ── Computed: group by month ─────────────────────────
    monthGroups = computed<MonthGroup[]>(() => {
        const all = this.holidays();
        const groups: Map<number, HolidayResponse[]> = new Map();

        for (let m = 1; m <= 12; m++) groups.set(m, []);

        all.forEach((h) => {
            const month = new Date(h.date).getUTCMonth() + 1;
            groups.get(month)?.push(h);
        });

        return Array.from(groups.entries())
            .filter(([, hs]) => hs.length > 0)
            .map(([month, hs]) => ({
                month,
                monthName: this.monthNames[month - 1],
                holidays: hs.sort((a, b) => a.date - b.date)
            }));
    });

    totalCount = computed(() => this.holidays().length);
    publicCount = computed(() => this.holidays().filter((h) => h.holidayType === 'PublicHoliday').length);
    customCount = computed(() => this.holidays().filter((h) => h.holidayType === 'CustomHoliday').length);

    constructor(
        private timeClockService: TimeClockService,
        private messageService: MessageService,
        private confirmationService: ConfirmationService
    ) {}

    ngOnInit() {
        this.buildForm();
        this.loadHolidays();
    }

    private buildForm() {
        this.form = this.fb.group({
            name: ['', [Validators.required, Validators.minLength(2)]],
            date: [null, Validators.required],
            holidayType: ['PublicHoliday', Validators.required],
            isRecurringYearly: [false],
            description: ['']
        });
    }

    // ── Data Loading ─────────────────────────────────────
    loadHolidays() {
        this.isLoading.set(true);
        this.timeClockService
            .getHolidays(this.selectedYear())
            .pipe(takeUntil(this.destroy$))
            .subscribe({
                next: (res) => {
                    this.holidays.set(res.success ? res.data : []);
                    this.isLoading.set(false);
                },
                error: () => {
                    this.isLoading.set(false);
                    this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load holidays.' });
                }
            });
    }

    // ── Year Navigation ──────────────────────────────────
    prevYear() {
        this.selectedYear.update((y) => y - 1);
        this.loadHolidays();
    }
    nextYear() {
        this.selectedYear.update((y) => y + 1);
        this.loadHolidays();
    }
    goToCurrentYear() {
        this.selectedYear.set(new Date().getFullYear());
        this.loadHolidays();
    }

    // ── Dialog ───────────────────────────────────────────
    openAddDialog() {
        this.editingHoliday = null;
        this.form.reset({
            holidayType: 'PublicHoliday',
            isRecurringYearly: false
        });
        this.dialogVisible = true;
    }

    openEditDialog(holiday: HolidayResponse) {
        this.editingHoliday = holiday;
        this.dialogVisible = true;

        // Normalize holidayType robustly
        let hType = holiday.holidayType as any;
        if (hType === 0 || hType === 'publicHoliday' || hType === 'PublicHoliday') {
            hType = 'PublicHoliday';
        } else if (hType === 1 || hType === 'customHoliday' || hType === 'CustomHoliday') {
            hType = 'CustomHoliday';
        } else {
            hType = 'PublicHoliday'; // safe fallback
        }

        // Use setTimeout so the view updates selectionMode to 'single' BEFORE patching a single Date
        setTimeout(() => {
            this.form.patchValue({
                name: holiday.name,
                date: utcMsToLocalDate(holiday.originalDate || holiday.date),
                holidayType: hType,
                isRecurringYearly: holiday.isRecurringYearly,
                description: holiday.description ?? ''
            });
        });
    }

    closeDialog() {
        this.dialogVisible = false;
        this.editingHoliday = null;
        this.form.reset();
    }

    // ── Submit ───────────────────────────────────────────
    onSubmit() {
        this.form.markAllAsTouched();
        if (this.form.invalid) return;

        const v = this.form.value;

        let startDateMs = 0;
        let endDateMs: number | undefined = undefined;

        if (Array.isArray(v.date)) {
            startDateMs = v.date[0] ? localDateToUtcMs(v.date[0]) : 0;
            if (v.date[1]) endDateMs = localDateToUtcMs(v.date[1]);
        } else {
            startDateMs = v.date ? localDateToUtcMs(v.date as Date) : 0;
        }

        const payload: HolidayRequest = {
            name: v.name.trim(),
            date: startDateMs,
            end_date: endDateMs,
            holiday_type: v.holidayType,
            is_recurring_yearly: !!v.isRecurringYearly,
            description: v.description?.trim() || null
        };

        this.isSubmitting = true;
        const op$ = this.editingHoliday ? this.timeClockService.updateHoliday(this.editingHoliday.id, payload) : this.timeClockService.createHoliday(payload);

        op$.pipe(takeUntil(this.destroy$)).subscribe({
            next: (res) => {
                this.isSubmitting = false;
                if (res.success) {
                    this.messageService.add({
                        severity: 'success',
                        summary: 'Success',
                        detail: this.editingHoliday ? 'Holiday updated.' : 'Holiday added.'
                    });
                    this.closeDialog();
                    this.loadHolidays();
                } else {
                    this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message ?? 'Action failed.' });
                }
            },
            error: () => {
                this.isSubmitting = false;
                this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Something went wrong.' });
            }
        });
    }

    // ── Delete ───────────────────────────────────────────
    confirmDelete(holiday: HolidayResponse, event: Event) {
        this.confirmationService.confirm({
            target: event.target as EventTarget,
            message: `Delete "<strong>${holiday.name}</strong>"?`,
            header: 'Delete Holiday',
            icon: 'pi pi-trash',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => this.deleteHoliday(holiday)
        });
    }

    private deleteHoliday(holiday: HolidayResponse) {
        this.timeClockService
            .deleteHoliday(holiday.id)
            .pipe(takeUntil(this.destroy$))
            .subscribe({
                next: (res) => {
                    if (res.success) {
                        this.messageService.add({ severity: 'success', summary: 'Deleted', detail: `"${holiday.name}" removed.` });
                        this.loadHolidays();
                    } else {
                        this.messageService.add({ severity: 'error', summary: 'Error', detail: res.message ?? 'Delete failed.' });
                    }
                },
                error: () => this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Delete failed.' })
            });
    }

    // ── Helpers ──────────────────────────────────────────
    isInvalid(name: string): boolean {
        const c = this.form.get(name);
        return !!(c?.invalid && c?.touched);
    }

    formatDate(ms: number): string {
        return new Date(ms).toLocaleDateString('en-GB', { day: '2-digit', month: 'short', year: 'numeric', timeZone: 'UTC' });
    }

    getDayName(ms: number): string {
        return new Date(ms).toLocaleDateString('en-GB', { weekday: 'long', timeZone: 'UTC' });
    }

    getTypeTag(type: EHolidayType): 'success' | 'info' {
        return type === 'PublicHoliday' ? 'success' : 'info';
    }

    getTypeLabel(type: EHolidayType): string {
        return type === 'PublicHoliday' ? 'Public' : 'Custom';
    }

    getDateNum(ms: number): string {
        return new Date(ms).toLocaleDateString('en-GB', { day: '2-digit', timeZone: 'UTC' });
    }

    getShortMonth(ms: number): string {
        return new Date(ms).toLocaleDateString('en-GB', { month: 'short', timeZone: 'UTC' }).toUpperCase();
    }

    ngOnDestroy() {
        this.destroy$.next();
        this.destroy$.complete();
    }
}
