import { LeaveRecord } from '@/leave/models/leave.model';
import { AttendanceRiskThresholds, DEFAULT_ATTENDANCE_RISK_THRESHOLDS, ERiskLevel } from '@/time-clock/models/time-clock.model';

export type AttendanceDayStatus = 'present' | 'late' | 'absent' | 'off' | 'future' | 'leave';

/**
 * Same rule as AttendanceRiskClassifier (probix/Service/AttendanceRiskClassifier.cs), reading the
 * same configurable thresholds (Time Clock Settings) so the Daily/Weekly/Custom-Range tabs (computed
 * client-side) and the Monthly Summary tab (computed server-side) never disagree. Danger/Warning are
 * "any of" thresholds; VeryGood requires all four at once. `leaveDays` is total approved leave
 * (paid + unpaid) — approved leave is never counted as absence, only as its own leave metric.
 */
export function classifyAttendanceRisk(attendanceRatePercent: number, lateCount: number, absentDays: number, leaveDays: number, thresholds: AttendanceRiskThresholds = DEFAULT_ATTENDANCE_RISK_THRESHOLDS): ERiskLevel {
    if (attendanceRatePercent < thresholds.dangerRateThreshold || lateCount >= thresholds.dangerLateCount || absentDays >= thresholds.dangerAbsentDays || leaveDays >= thresholds.dangerLeaveDays) return 'Danger';
    if (attendanceRatePercent < thresholds.warningRateThreshold || lateCount >= thresholds.warningLateCount || absentDays >= thresholds.warningAbsentDays || leaveDays >= thresholds.warningLeaveDays) return 'Warning';
    if (attendanceRatePercent >= thresholds.veryGoodRateThreshold && lateCount < thresholds.veryGoodLateCount && absentDays === 0 && leaveDays === 0) return 'VeryGood';
    return 'Good';
}

export interface DayCellData {
    status: AttendanceDayStatus;
    punchIn: Date | null;
    punchOut: Date | null;
    durationMin: number;
    isOnBreak: boolean;
    isEarlyIn: boolean;
    isEarlyExit: boolean;
    isLateExit: boolean;
    leaveName?: string;
    inLat?: number | null;
    inLng?: number | null;
    outLat?: number | null;
    outLng?: number | null;
}

export interface AttendanceThresholds {
    /** Office start time, minutes from midnight. */
    officeStartMin: number;
    /** officeStartMin + late-grace minutes — a punch-in after this is "late". */
    lateGraceLimit: number;
    /** officeEnd - early-exit-grace minutes — a punch-out before this is "early exit". Null when office end time isn't configured. */
    earlyExitCutoffMin: number | null;
    /** officeEnd + late-exit-grace minutes — a punch-out after this is "late exit" (stayed late). Null when office end time isn't configured. */
    lateExitCutoffMin: number | null;
}

/**
 * Per-day attendance status for one employee, following the same rules as
 * MonthlyAttendanceSummaryService (probix/Service/MonthlyAttendanceSummaryService.cs):
 * off-day/holiday take priority, a covering approved leave marks the day 'leave' (and a
 * half-day leave suppresses the corresponding late/early-exit flag), otherwise a punch
 * record decides present vs. late.
 *
 * Shared by the Attendance Sheet (hr-attendance.ts) and the Attendance Report so the two
 * screens can never disagree on what counts as late/absent/on-leave.
 */
export function computeDayStatus(date: Date, isOffDay: boolean, isHoliday: boolean, record: any | undefined, leavesForUser: LeaveRecord[], thresholds: AttendanceThresholds, now: Date): DayCellData {
    let status: AttendanceDayStatus = 'absent';
    let punchIn: Date | null = null;
    let punchOut: Date | null = null;
    let durationMin = 0;
    let isOnBreak = false;
    let isEarlyIn = false;
    let isEarlyExit = false;
    let isLateExit = false;

    if (date > now) {
        status = 'future';
    } else if (isOffDay || isHoliday) {
        status = 'off';
    }

    // Find if any approved leave covers this day — used both for the 'leave' status on days
    // without a punch, and to suppress late/early-exit flags on half-day leaves.
    let leaveName = '';
    let coveringLeave: LeaveRecord | undefined;
    if (leavesForUser.length) {
        const dStart = new Date(date);
        dStart.setHours(0, 0, 0, 0);
        const dEnd = new Date(date);
        dEnd.setHours(23, 59, 59, 999);
        const ds = dStart.getTime();
        const de = dEnd.getTime();

        coveringLeave = leavesForUser.find((l) => {
            if (!l.start_date || !l.end_date) return false;
            return l.start_date <= de && l.end_date >= ds;
        });

        if (status === 'absent' && coveringLeave) {
            status = 'leave';
            leaveName = coveringLeave.leaveType?.name || 'Leave';
        }
    }

    const morningLeaveCoversDay = !!coveringLeave?.isPartialDay && coveringLeave?.partialDayPeriod === 'Morning';
    const afternoonLeaveCoversDay = !!coveringLeave?.isPartialDay && coveringLeave?.partialDayPeriod === 'Afternoon';

    if (record) {
        punchIn = new Date(record.clockStartTime);
        punchOut = record.clockEndTime ? new Date(record.clockEndTime) : null;
        durationMin = record.totalClockDuration ? Math.floor(record.totalClockDuration / 60000) : 0;
        isOnBreak = !!record.timeClockEvents?.some((event: any) => event.breakStartTime && !event.breakEndTime);

        // Off days/holidays have no expected start time, so a punch there is never "late" —
        // keep the 'off' status but still show the punch times. An approved leave for the day
        // also takes priority over a stray/incidental punch — keep 'leave'.
        if (status !== 'leave' && !isOffDay && !isHoliday) {
            const punchInMin = punchIn.getHours() * 60 + punchIn.getMinutes();
            status = punchInMin > thresholds.lateGraceLimit && !morningLeaveCoversDay ? 'late' : 'present';
            isEarlyIn = punchInMin < thresholds.officeStartMin;
        }

        if (punchOut && !isOffDay && !isHoliday) {
            const punchOutMin = punchOut.getHours() * 60 + punchOut.getMinutes();
            if (status !== 'leave' && thresholds.earlyExitCutoffMin != null && !afternoonLeaveCoversDay) {
                isEarlyExit = punchOutMin < thresholds.earlyExitCutoffMin;
            }
            if (thresholds.lateExitCutoffMin != null) {
                isLateExit = punchOutMin > thresholds.lateExitCutoffMin;
            }
        }
    }

    return {
        status,
        punchIn,
        punchOut,
        durationMin,
        isOnBreak,
        isEarlyIn,
        isEarlyExit,
        isLateExit,
        leaveName,
        inLat: record?.clockinLatitude ?? null,
        inLng: record?.clockinLongitude ?? null,
        outLat: record?.clockoutLatitude ?? null,
        outLng: record?.clockoutLongitude ?? null
    };
}
