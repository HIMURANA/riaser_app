export interface TimeClockResponse {
    id: number;

    preClockTime?: number | null;
    clockStartTime?: number | null;
    clockEndTime?: number | null;

    userId: number;

    clockInRequestIp?: string | null;
    clockoutRequestIp?: string | null;

    clockinLocation?: string | null;
    clockoutLocation?: string | null;

    clockinLatitude?: number | null;
    clockinLongitude?: number | null;

    clockoutLatitude?: number | null;
    clockoutLongitude?: number | null;

    totalClockDuration?: number | null;
    totalBreakDuration?: number | null;
    totalBreakTaken?: number | null;

    timeClockEvents?: TimeClockEventResponse[] | null;
}

export interface TimeClockEventResponse {
    id: number;

    breakStartTime?: number | null;
    breakEndTime?: number | null;

    totalBreakDuration?: number | null;

    note?: string | null;

    timeClockId: number;
}

export interface ClockInRequestDto {
    clockin_latitude: number;
    clockin_longitude: number;
}

export interface ClockOutRequestDto {
    id: number;
    clockout_latitude: number;
    clockout_longitude: number;
}

export interface TimeClockSettingsDto {
    office_start_time?: number | null;
    office_end_time?: number | null;
    off_day?: number[] | null;
    late_grace_time?: number | null;
    early_exit_grace_time?: number | null;
    device_ips?: string[] | null;
    lead_follow_up_hours?: number | null;
    query_follow_up_hours?: number | null;
    danger_rate_threshold?: number | null;
    danger_late_count?: number | null;
    danger_absent_days?: number | null;
    warning_rate_threshold?: number | null;
    warning_late_count?: number | null;
    warning_absent_days?: number | null;
    very_good_rate_threshold?: number | null;
    very_good_late_count?: number | null;
    warning_leave_days?: number | null;
    danger_leave_days?: number | null;
    late_count_per_deduction_day?: number | null;
    late_exit_grace_time?: number | null;
    roster_half_day_min_hours?: number | null;
    roster_full_day_min_hours?: number | null;
    roster_monthly_limit?: boolean | null;
    roster_carry_last_week?: boolean | null;
    roster_carry_days?: number | null;
    /** HR may correct punch-in/out on weekly off days and holidays (default off). */
    allow_edit_off_day_attendance?: boolean | null;
}

/** Attendance risk thresholds — configurable on Time Clock Settings, with the same defaults as AttendanceRiskClassifier (backend). */
export interface AttendanceRiskThresholds {
    dangerRateThreshold: number;
    dangerLateCount: number;
    dangerAbsentDays: number;
    dangerLeaveDays: number;
    warningRateThreshold: number;
    warningLateCount: number;
    warningAbsentDays: number;
    warningLeaveDays: number;
    veryGoodRateThreshold: number;
    veryGoodLateCount: number;
}

export const DEFAULT_ATTENDANCE_RISK_THRESHOLDS: AttendanceRiskThresholds = {
    dangerRateThreshold: 70,
    dangerLateCount: 7,
    dangerAbsentDays: 4,
    dangerLeaveDays: 5,
    warningRateThreshold: 80,
    warningLateCount: 5,
    warningAbsentDays: 2,
    warningLeaveDays: 2,
    veryGoodRateThreshold: 90,
    veryGoodLateCount: 3
};

export enum EManualPunchRequestType {
    PreClockIn = 1,
    ClockIn = 2,
    ClockOut = 3,
    BreakIn = 4,
    BreakOut = 5
}

export enum EPunchRequestStatus {
    Pending = 1,
    Approved = 2,
    Rejected = 3,
    Cancelled = 4
}

export interface ManualPunchRequest {
    id: number;
    userId: number;
    requestType: EManualPunchRequestType;
    status: EPunchRequestStatus;
    requestTime: number;
    latitude?: number | null;
    longitude?: number | null;
    note?: string | null;
    user?: any; // To hold the user object when populated
}

export interface PunchRequestDto {
    requestType: EManualPunchRequestType;
    latitude?: number | null;
    longitude?: number | null;
    note?: string | null;
}

export type EHolidayType = 'PublicHoliday' | 'CustomHoliday';

export interface HolidayResponse {
    id: number;
    name: string;
    date: number; // Unix ms for the holiday date in the target year
    originalDate: number; // Unix ms of the stored date
    isRecurringYearly: boolean;
    holidayType: EHolidayType;
    description?: string | null;
    createdAt?: number | null;
}

export interface HolidayRequest {
    name: string;
    date: number; // Unix ms
    end_date?: number; // Optional end date Unix ms
    is_recurring_yearly: boolean;
    holiday_type: EHolidayType;
    description?: string | null;
}

export interface TimeClockSettingsResponse {
    id: number;
    officeStartTime?: number | null; // minutes from midnight
    officeEndTime?: number | null; // minutes from midnight
    offDay?: number[] | null; // 0=Sun … 6=Sat
    lateGraceTime?: number | null; // minutes
    earlyExitGraceTime?: number | null; // minutes
    deviceIps?: string[] | null;
    dangerRateThreshold?: number | null;
    dangerLateCount?: number | null;
    dangerAbsentDays?: number | null;
    warningRateThreshold?: number | null;
    warningLateCount?: number | null;
    warningAbsentDays?: number | null;
    veryGoodRateThreshold?: number | null;
    veryGoodLateCount?: number | null;
    warningLeaveDays?: number | null;
    dangerLeaveDays?: number | null;
    lateCountPerDeductionDay?: number | null;
    lateExitGraceTime?: number | null;
    rosterHalfDayMinHours?: number | null;
    rosterFullDayMinHours?: number | null;
    rosterMonthlyLimit?: boolean | null;
    rosterCarryLastWeek?: boolean | null;
    rosterCarryDays?: number | null;
    allowEditOffDayAttendance?: boolean | null;
}

export type ERiskLevel = 'VeryGood' | 'Good' | 'Warning' | 'Danger';

/** Payroll-grade per-employee monthly attendance summary — see AttendanceReportController.monthly-summary. */
export interface EmployeeAttendanceSummary {
    userId: number;
    name: string;
    employeeId: string | null;
    branchName: string | null;
    departmentName: string | null;
    calendarDays: number;
    offDays: number;
    holidayDays: number;
    workingDays: number;
    presentDays: number;
    paidLeaveDays: number;
    unpaidLeaveDays: number;
    /** paidLeaveDays + unpaidLeaveDays — total approved-leave days, never counted as absence. */
    leaveDays: number;
    /** Days with no punch and no covering approved leave — true unexplained absence only. */
    absentDays: number;
    lateCount: number;
    lateDeductionDays: number;
    earlyExitCount: number;
    earlyInCount: number;
    lateExitCount: number;
    attendanceRatePercent: number;
    riskLevel: ERiskLevel;
}
