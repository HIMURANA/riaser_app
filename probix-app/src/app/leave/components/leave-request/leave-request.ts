import { CommonModule } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Component, computed, inject, OnDestroy, OnInit, signal } from '@angular/core';
import { AbstractControl, FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { environment } from '@/environments/environment';
import { LeaveType, LeaveCreateRequest, LeaveBalance } from '@/leave/models/leave.model';
import { LeaveService } from '@/leave/services/leave.service';
import { ApiResponse } from '@/store/master/master.interface';
import { UserRoleStore } from '@/store/user/user-role.store';
import { UsersStore } from '@/store/user/users.store';
import { TimeClockService } from '@/time-clock/time-clock.service';
import { utcMsToLocalDate } from '@/shared/utils/calendar-date.util';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { DatePickerModule } from 'primeng/datepicker';
import { DynamicDialogConfig, DynamicDialogRef } from 'primeng/dynamicdialog';
import { InputTextModule } from 'primeng/inputtext';
import { MessageModule } from 'primeng/message';
import { SelectModule } from 'primeng/select';
import { TextareaModule } from 'primeng/textarea';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { TooltipModule } from 'primeng/tooltip';
import { combineLatest, Subject, takeUntil } from 'rxjs';

const API_BASE = environment.apiBaseUrl;

interface OptionItem {
    label: string;
    value: string | number;
    disabled?: boolean;
}

@Component({
    selector: 'app-leave-request',
    standalone: true,
    imports: [CommonModule, ReactiveFormsModule, TextareaModule, ToggleSwitchModule, InputTextModule, SelectModule, MessageModule, ButtonModule, DatePickerModule, TooltipModule],
    providers: [MessageService],
    templateUrl: './leave-request.html',
    styleUrl: './leave-request.scss'
})
export class LeaveRequest implements OnInit, OnDestroy {
    // ── Stores / Services ──────────────────────────────────────
    private userRoleStore = inject(UserRoleStore);
    private usersStore = inject(UsersStore);
    private leaveService = inject(LeaveService);
    private timeClockService = inject(TimeClockService);
    private fb = inject(FormBuilder);
    ref = inject(DynamicDialogRef, { optional: true });
    config = inject(DynamicDialogConfig, { optional: true });

    private destroy$ = new Subject<void>();

    // ── State ──────────────────────────────────────────────────
    isLoading = false;
    leaveTypes: LeaveType[] = [];
    userOptions: OptionItem[] = [];
    selectedLeaveType: LeaveType | null = null;
    mediaUrl = environment.mediaUrl;
    uploadingAttachment = signal(false);
    attachmentError = signal<string | null>(null);

    // Half-day period options
    partialDayPeriodOptions: OptionItem[] = [
        { label: 'Morning', value: 'Morning' },
        { label: 'Afternoon', value: 'Afternoon' }
    ];

    // Off-days and holidays for date-picker disabling
    offDays: number[] = []; // 0=Sun … 6=Sat
    holidayDates: Date[] = []; // Actual Date objects for disabled dates
    minDate = new Date();

    // Dynamic validation info shown to the user
    advanceDaysWarning = signal<string | null>(null);
    balanceInfo = signal<string | null>(null);
    calculatedDays = signal<number>(0);

    // Form
    form!: FormGroup;

    // Computed: current logged-in userId
    private currentUserId = computed(() => this.userRoleStore.user()?.id ?? 0);

    ngOnInit(): void {
        this.userRoleStore.load();
        this.usersStore.load();
        this.buildForm();
        this.watchFormChanges();
        this.loadLeaveTypes();
        this.loadSettingsAndHolidays();
        this.populateUsers();
    }

    private buildForm() {
        this.form = this.fb.group({
            leaveTypeId: [null, Validators.required],
            isPartialDay: [false],
            partialDayPeriod: [null],
            startDate: [null, Validators.required],
            endDate: [null, Validators.required],
            roasterDate: [null], // required only for roster type
            assignTo: [null],
            reason: ['', [Validators.required, Validators.minLength(10)]],
            attachmentUrl: [null],
            attachmentName: [null]
        });
    }

    private watchFormChanges() {
        // When leave type changes — update validation and info
        this.form
            .get('leaveTypeId')!
            .valueChanges.pipe(takeUntil(this.destroy$))
            .subscribe((id) => {
                this.selectedLeaveType = this.leaveTypes.find((lt) => lt.id === id) ?? null;
                this.updateValidation();
                this.recalcDays();
                this.updateAdvanceDaysWarning();
            });

        // When dates change — recalc
        this.form
            .get('startDate')!
            .valueChanges.pipe(takeUntil(this.destroy$))
            .subscribe((start) => {
                // Half-day leave has no separate end date — keep it mirrored on the (disabled) control.
                if (this.form.get('isPartialDay')!.value) {
                    this.form.patchValue({ endDate: start }, { emitEvent: false });
                }
                this.recalcDays();
                this.updateAdvanceDaysWarning();
            });
        this.form
            .get('endDate')!
            .valueChanges.pipe(takeUntil(this.destroy$))
            .subscribe(() => {
                this.recalcDays();
            });

        // Partial day — end date isn't user-entered, it's fixed to startDate
        this.form
            .get('isPartialDay')!
            .valueChanges.pipe(takeUntil(this.destroy$))
            .subscribe((partial) => {
                const endCtrl = this.form.get('endDate')!;
                const periodCtrl = this.form.get('partialDayPeriod')!;
                if (partial) {
                    endCtrl.clearValidators();
                    const start = this.form.get('startDate')!.value;
                    this.form.patchValue({ endDate: start }, { emitEvent: false });
                    this.calculatedDays.set(0.5);
                    periodCtrl.setValidators([Validators.required]);
                } else {
                    endCtrl.setValidators(this.isRoster ? [] : [Validators.required]);
                    this.recalcDays();
                    periodCtrl.clearValidators();
                    periodCtrl.setValue(null, { emitEvent: false });
                }
                endCtrl.updateValueAndValidity({ emitEvent: false });
                periodCtrl.updateValueAndValidity({ emitEvent: false });
            });
    }

    private updateValidation() {
        const lt = this.selectedLeaveType;
        const roasterCtrl = this.form.get('roasterDate')!;

        if (lt?.isRoaster) {
            roasterCtrl.setValidators([Validators.required]);
            this.form.get('startDate')!.clearValidators();
            this.form.get('endDate')!.clearValidators();
        } else {
            roasterCtrl.clearValidators();
            this.form.get('startDate')!.setValidators([Validators.required]);
            const isPartial = this.form.get('isPartialDay')!.value;
            this.form.get('endDate')!.setValidators(isPartial ? [] : [Validators.required]);
        }

        roasterCtrl.updateValueAndValidity({ emitEvent: false });
        this.form.get('startDate')!.updateValueAndValidity({ emitEvent: false });
        this.form.get('endDate')!.updateValueAndValidity({ emitEvent: false });

        // Show balance info
        this.updateBalanceInfo();
    }

    private updateAdvanceDaysWarning() {
        const lt = this.selectedLeaveType;
        const startVal = this.form.get('startDate')!.value;
        if (!lt?.is_leave_in_advance_days_enabled || !lt?.leave_in_advance_days || !startVal) {
            this.advanceDaysWarning.set(null);
            return;
        }

        const startDate = new Date(startVal);
        const today = new Date();
        today.setHours(0, 0, 0, 0);
        startDate.setHours(0, 0, 0, 0);
        const daysUntil = Math.ceil((startDate.getTime() - today.getTime()) / (1000 * 60 * 60 * 24));

        // Ignore advance notice for past date leaves
        if (daysUntil < 0) {
            this.advanceDaysWarning.set(null);
            return;
        }

        const required = lt.leave_in_advance_days;

        if (daysUntil < required) {
            this.advanceDaysWarning.set(`⚠ This leave type requires ${required} day(s) notice. You need to apply at least ${required} days before your leave date.`);
        } else {
            this.advanceDaysWarning.set(null);
        }
    }

    private updateBalanceInfo() {
        const lt = this.selectedLeaveType;
        if (!lt) {
            this.balanceInfo.set(null);
            return;
        }
        if (lt.isRoaster) {
            this.balanceInfo.set('ℹ Roster leave: weekends & holidays count as leave days.');
        } else if (lt.max_days_allowed) {
            this.balanceInfo.set(`ℹ Max allowed: ${lt.max_days_allowed} days per cycle.`);
        } else {
            this.balanceInfo.set(null);
        }
    }

    /**
     * Calculate working days between start and end, excluding:
     * - Off-days (from settings)
     * - Holidays (from holiday API)
     * Roster leave: counts all days including holidays/off-days.
     */
    private recalcDays() {
        const startVal = this.form.get('startDate')!.value;
        const endVal = this.form.get('endDate')!.value;
        if (!startVal || !endVal) {
            this.calculatedDays.set(0);
            return;
        }

        const start = new Date(startVal);
        start.setHours(0, 0, 0, 0);
        const end = new Date(endVal);
        end.setHours(0, 0, 0, 0);

        if (end < start) {
            this.calculatedDays.set(0);
            return;
        }

        const isRoaster = this.selectedLeaveType?.isRoaster ?? false;

        // Build holiday lookup: "yyyy-M-d" strings
        const holidayLookup = new Set(this.holidayDates.map((d) => `${d.getFullYear()}-${d.getMonth()}-${d.getDate()}`));

        let days = 0;
        const cur = new Date(start);

        while (cur <= end) {
            const dow = cur.getDay();
            const key = `${cur.getFullYear()}-${cur.getMonth()}-${cur.getDate()}`;

            if (isRoaster) {
                days++; // Roster counts all days
            } else {
                // Skip off-days
                if (this.offDays.includes(dow)) {
                    cur.setDate(cur.getDate() + 1);
                    continue;
                }
                // Skip holidays
                if (holidayLookup.has(key)) {
                    cur.setDate(cur.getDate() + 1);
                    continue;
                }
                days++;
            }
            cur.setDate(cur.getDate() + 1);
        }

        this.calculatedDays.set(days);
    }

    /** Load time clock settings (off-days) + holidays for current year. */
    private loadSettingsAndHolidays() {
        const year = new Date().getFullYear();

        combineLatest([this.timeClockService.getTimeClockSettings(), this.timeClockService.getHolidayDates(year)])
            .pipe(takeUntil(this.destroy$))
            .subscribe({
                next: ([settingsRes, holidayRes]) => {
                    if (settingsRes?.success && settingsRes.data) {
                        this.offDays = settingsRes.data.offDay ?? [];
                    }

                    if (holidayRes?.success && holidayRes.data) {
                        this.holidayDates = holidayRes.data.map((ms: number) => utcMsToLocalDate(ms));
                    }

                    // Re-calc days if dates are already picked
                    this.recalcDays();
                }
            });
    }

    private loadLeaveTypes() {
        this.leaveService
            .getLeaveTypes()
            .pipe(takeUntil(this.destroy$))
            .subscribe({
                next: (res) => {
                    if (res.success) this.leaveTypes = res.data;
                }
            });
    }

    /** FIX: Populate users synchronously from store, with reactive subscription. */
    private populateUsers() {
        // Initial population from store's current value
        this.setUserOptions();

        // Subscribe to store changes reactively
        // UsersStore.users() is a signal — listen via effect via observable wrapper
        // We use a simple interval check workaround for signal-based stores
        const syncUsers = () => {
            const users = this.usersStore.users();
            if (users && users.length > 0) {
                this.setUserOptions();
            }
        };

        // Trigger after a short delay to allow store to hydrate
        setTimeout(() => syncUsers(), 300);
        setTimeout(() => syncUsers(), 1000);
    }

    private setUserOptions() {
        const users = this.usersStore.users().filter((u) => u.user?.isActive !== false);
        this.userOptions = (users ?? []).map((u) => ({
            label: u.user.name + (u.user.employeeId ? ` (${u.user.employeeId})` : ''),
            value: u.user.id
        }));
    }

    // ── Helpers ────────────────────────────────────────────────

    /**
     * FIX: Leave types with zero or no balance are filtered OUT of the dropdown
     * instead of being shown as disabled (better UX).
     */
    get leaveTypeOptions(): OptionItem[] {
        const balances = (this.config?.data as LeaveBalance[]) || [];

        return this.leaveTypes
            .filter((lt) => {
                const bal = balances.find((b) => b.leaveTypeId === lt.id);
                // For types with a max_days_allowed, hide if balance is 0 or less
                if (bal && bal.remaining_leave_days <= 0 && lt.max_days_allowed) {
                    return false; // Filter OUT — don't show in dropdown
                }
                return true;
            })
            .map((lt) => {
                const bal = balances.find((b) => b.leaveTypeId === lt.id);
                const hasLimitedBalance = bal && lt.max_days_allowed && bal.remaining_leave_days > 0;
                const balLabel = hasLimitedBalance ? ` (${bal!.remaining_leave_days}d left)` : '';
                return {
                    label: lt.name + balLabel,
                    value: lt.id
                };
            });
    }

    /** Computed off-days for the date-picker disabledDays attribute */
    get disabledDays(): number[] {
        return this.isRoster ? [] : this.offDays;
    }

    isInvalid(name: string): boolean {
        const c = this.form.get(name);
        return !!(c?.invalid && c?.touched);
    }

    hasAdvanceError(): boolean {
        return this.advanceDaysWarning() !== null;
    }

    get isRoster(): boolean {
        return !!this.selectedLeaveType?.isRoaster;
    }
    /**
     * Roster leave with the monthly limit on: how many roster days can be taken in the month of the chosen date.
     * Null when the limit is off or no date is chosen yet (the server still checks on submit).
     */
    get rosterMonthInfo(): { label: string; available: number; ended: boolean } | null {
        if (!this.isRoster) return null;
        const bal = ((this.config?.data as LeaveBalance[]) || []).find((b) => b.leaveType?.isRoaster);
        const date: Date | null = this.form?.get('roasterDate')?.value ?? null;
        if (!bal?.roster?.rules?.monthly_limit || !date) return null;
        const m = bal.roster.months.find((x) => x.year === date.getFullYear() && x.month === date.getMonth() + 1);
        return { label: date.toLocaleDateString('en-GB', { month: 'long', year: 'numeric' }), available: m?.available ?? 0, ended: !!m?.is_past };
    }

    get allowPartial(): boolean {
        return !!this.selectedLeaveType?.is_partial_day_request_allowed;
    }

    dateToMs(d: Date | null): number | null {
        return d ? d.getTime() : null;
    }

    // ── Attachment ────────────────────────────────────────────
    onAttachmentSelected(event: Event) {
        const input = event.target as HTMLInputElement;
        const file = input.files?.[0];
        if (!file) return;

        this.attachmentError.set(null);
        this.uploadingAttachment.set(true);

        this.leaveService
            .uploadAttachment(file)
            .pipe(takeUntil(this.destroy$))
            .subscribe({
                next: (res) => {
                    this.uploadingAttachment.set(false);
                    if (res.success && res.data) {
                        this.form.patchValue({ attachmentUrl: res.data.url, attachmentName: res.data.name });
                    } else {
                        this.attachmentError.set(res.message ?? 'Upload failed.');
                    }
                    input.value = '';
                },
                error: (err) => {
                    this.uploadingAttachment.set(false);
                    this.attachmentError.set(err?.error?.message ?? 'Upload failed. Please try again.');
                    input.value = '';
                }
            });
    }

    removeAttachment() {
        this.form.patchValue({ attachmentUrl: null, attachmentName: null });
        this.attachmentError.set(null);
    }

    get attachmentPreviewUrl(): string {
        const url = this.form.get('attachmentUrl')?.value;
        return url ? `${this.mediaUrl}/${url}` : '';
    }

    // ── Actions ────────────────────────────────────────────────
    onCancel() {
        this.ref?.close();
    }

    onSubmit() {
        this.form.markAllAsTouched();
        if (this.form.invalid || this.hasAdvanceError()) return;

        const rosterInfo = this.rosterMonthInfo;
        if (rosterInfo && (rosterInfo.ended || rosterInfo.available < (this.form.value.isPartialDay ? 0.5 : 1))) {
            alert(rosterInfo.ended ? `${rosterInfo.label} has ended, so its unused roster days have expired.` : `You have no roster days available for ${rosterInfo.label}.`);
            return;
        }

        const v = this.form.value;
        const userId = this.currentUserId();

        const payload: LeaveCreateRequest = {
            userId,
            leaveTypeId: +v.leaveTypeId,
            isPartialDay: !!v.isPartialDay,
            partialDayPeriod: v.isPartialDay ? v.partialDayPeriod : null,
            startDate: this.dateToMs(v.startDate),
            endDate: this.dateToMs(v.endDate),
            totalLeaveDurationDays: v.isPartialDay ? 0.5 : this.calculatedDays(),
            roasterDate: this.isRoster ? this.dateToMs(v.roasterDate) : null,
            assignTo: v.assignTo ? +v.assignTo : null,
            reason: v.reason,
            attachmentUrl: v.attachmentUrl ?? null,
            attachmentName: v.attachmentName ?? null
        };

        this.isLoading = true;
        this.leaveService
            .createLeave(payload)
            .pipe(takeUntil(this.destroy$))
            .subscribe({
                next: (res) => {
                    this.isLoading = false;
                    if (res.success) {
                        this.ref?.close({ submitted: true });
                    } else {
                        // Show server-side validation message (advance days, balance, etc.)
                        alert(res.message ?? 'Failed to submit leave request.');
                    }
                },
                error: () => {
                    this.isLoading = false;
                    alert('Something went wrong. Please try again.');
                }
            });
    }

    ngOnDestroy() {
        this.destroy$.next();
        this.destroy$.complete();
    }
}
