import { environment } from '@/environments/environment';
import { CommonService } from '@/shared/services/common.service';
import { ApiResponse } from '@/store/master/master.interface';
import { TimeClockSettingsDto } from '@/time-clock/models/time-clock.model';
import { TimeClockService } from '@/time-clock/time-clock.service';
import { CommonModule } from '@angular/common';
import { httpResource } from '@angular/common/http';
import { Component, effect } from '@angular/core';
import { FormBuilder, FormGroup, FormsModule, ReactiveFormsModule } from '@angular/forms';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { DatePickerModule } from 'primeng/datepicker';
import { InputNumberModule } from 'primeng/inputnumber';
import { MultiSelectModule } from 'primeng/multiselect';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { TabsModule } from 'primeng/tabs';

const API_BASE = environment.apiBaseUrl;

@Component({
    selector: 'app-time-clock-settings',
    imports: [CommonModule, FormsModule, ReactiveFormsModule, DatePickerModule, MultiSelectModule, InputNumberModule, ButtonModule, TabsModule, ToggleSwitchModule],
    templateUrl: './time-clock-settings.html',
    styleUrl: './time-clock-settings.scss'
})
export class TimeClockSettings {
    apiUrl = (path: string) => `${API_BASE}/timeclock/${path}`;

    settings = httpResource<ApiResponse<any>>(() => {
        return this.apiUrl('settings');
    });

    form: FormGroup;

    isLoading = false;

    /** Which settings tab is active — grouped by use case (Office Hours / Attendance Risk Rules / Payroll / Lead Follow-up). */
    activeTab: 'officeHours' | 'attendanceRisk' | 'payroll' | 'leadFollowUp' = 'officeHours';

    days = [
        { name: 'Sunday', value: 0 },
        { name: 'Monday', value: 1 },
        { name: 'Tuesday', value: 2 },
        { name: 'Wednesday', value: 3 },
        { name: 'Thursday', value: 4 },
        { name: 'Friday', value: 5 },
        { name: 'Saturday', value: 6 }
    ];

    constructor(
        private messageService: MessageService,
        private fb: FormBuilder,
        private commonService: CommonService,
        private timeClockService: TimeClockService
    ) {
        this.form = this.fb.group({
            officeStartTime: null,
            officeEndTime: null,
            lateGraceTime: null,
            earlyExitGraceTime: null,
            leadFollowUpHours: 3,
            queryFollowUpHours: 2,
            offDay: [],
            dangerRateThreshold: 70,
            dangerLateCount: 7,
            dangerAbsentDays: 4,
            warningRateThreshold: 80,
            warningLateCount: 5,
            warningAbsentDays: 2,
            veryGoodRateThreshold: 90,
            veryGoodLateCount: 3,
            warningLeaveDays: 2,
            dangerLeaveDays: 5,
            lateCountPerDeductionDay: 3,
            lateExitGraceTime: null,
            rosterHalfDayMinHours: 4,
            rosterFullDayMinHours: 6,
            rosterMonthlyLimit: false,
            rosterCarryLastWeek: false,
            rosterCarryDays: 7,
            allowEditOffDayAttendance: false
        });

        effect(() => {
            const settings = this.settings.value()?.data;

            this.form.patchValue({
                officeStartTime: this.commonService.convertMinutesToDate(settings.officeStartTime),
                officeEndTime: this.commonService.convertMinutesToDate(settings.officeEndTime),
                lateGraceTime: settings.lateGraceTime,
                earlyExitGraceTime: settings.earlyExitGraceTime,
                leadFollowUpHours: settings.leadFollowUpHours ?? 3,
                queryFollowUpHours: settings.queryFollowUpHours ?? 2,
                offDay: settings.offDay,
                dangerRateThreshold: settings.dangerRateThreshold ?? 70,
                dangerLateCount: settings.dangerLateCount ?? 7,
                dangerAbsentDays: settings.dangerAbsentDays ?? 4,
                warningRateThreshold: settings.warningRateThreshold ?? 80,
                warningLateCount: settings.warningLateCount ?? 5,
                warningAbsentDays: settings.warningAbsentDays ?? 2,
                veryGoodRateThreshold: settings.veryGoodRateThreshold ?? 90,
                veryGoodLateCount: settings.veryGoodLateCount ?? 3,
                warningLeaveDays: settings.warningLeaveDays ?? 2,
                dangerLeaveDays: settings.dangerLeaveDays ?? 5,
                lateCountPerDeductionDay: settings.lateCountPerDeductionDay ?? 3,
                lateExitGraceTime: settings.lateExitGraceTime,
                rosterHalfDayMinHours: settings.rosterHalfDayMinHours ?? 4,
                rosterFullDayMinHours: settings.rosterFullDayMinHours ?? 6,
                rosterMonthlyLimit: settings.rosterMonthlyLimit ?? false,
                rosterCarryLastWeek: settings.rosterCarryLastWeek ?? false,
                rosterCarryDays: settings.rosterCarryDays ?? 7,
                allowEditOffDayAttendance: settings.allowEditOffDayAttendance ?? false
            });
        });
    }

    save() {
        this.isLoading = true;

        const value = this.form.value;

        const payload: TimeClockSettingsDto = {
            office_start_time: this.commonService.getMinutesFromTime(value.officeStartTime),
            office_end_time: this.commonService.getMinutesFromTime(value.officeEndTime),
            late_grace_time: value.lateGraceTime,
            early_exit_grace_time: value.earlyExitGraceTime,
            off_day: value.offDay,
            lead_follow_up_hours: value.leadFollowUpHours,
            query_follow_up_hours: value.queryFollowUpHours,
            device_ips: this.settings.value()?.data?.deviceIps,
            danger_rate_threshold: value.dangerRateThreshold,
            danger_late_count: value.dangerLateCount,
            danger_absent_days: value.dangerAbsentDays,
            warning_rate_threshold: value.warningRateThreshold,
            warning_late_count: value.warningLateCount,
            warning_absent_days: value.warningAbsentDays,
            very_good_rate_threshold: value.veryGoodRateThreshold,
            very_good_late_count: value.veryGoodLateCount,
            warning_leave_days: value.warningLeaveDays,
            danger_leave_days: value.dangerLeaveDays,
            late_count_per_deduction_day: value.lateCountPerDeductionDay,
            late_exit_grace_time: value.lateExitGraceTime,
            roster_half_day_min_hours: value.rosterHalfDayMinHours,
            roster_full_day_min_hours: value.rosterFullDayMinHours,
            roster_monthly_limit: !!value.rosterMonthlyLimit,
            roster_carry_last_week: !!value.rosterMonthlyLimit && !!value.rosterCarryLastWeek,
            roster_carry_days: value.rosterCarryDays,
            allow_edit_off_day_attendance: !!value.allowEditOffDayAttendance
        };

        this.timeClockService.updateTimeClockSettings(payload).subscribe({
            next: (res: { success: boolean; data?: any; message?: string }) => {
                if (res.success) {
                    this.messageService.add({
                        severity: 'success',
                        summary: 'Success',
                        detail: 'Update settings'
                    });

                    this.settings.reload();
                } else {
                    this.messageService.add({
                        severity: 'error',
                        summary: 'Error',
                        detail: res.data || 'Action failed'
                    });
                }

                this.isLoading = false;
            },
            error: (err) => {
                this.messageService.add({
                    severity: 'error',
                    summary: 'Error',
                    detail: err.error?.message || 'Something went wrong'
                });

                this.isLoading = false;
            }
        });

        /*
    call API here

    example output:
    {
        officeStartTime: Date
        lateGraceTime: 10
        offDay: [5,6]
    }
    */
    }
}
