export interface LeaveType {
    id: number;
    name: string;
    is_partial_day_request_allowed?: boolean;
    max_days_allowed?: number | null;
    is_leave_in_advance_days_enabled?: boolean;
    leave_in_advance_days?: number | null;
    auto_assign_new_employee_enabled?: boolean;
    isUnPaid?: boolean;
    isRoaster?: boolean;
    description?: string | null;
    is_past_date_leave_allowed?: boolean;
}

export interface LeaveTypeRequest {
    id?: number;
    name: string;
    is_partial_day_request_allowed?: boolean;
    max_days_allowed?: number | null;
    is_leave_in_advance_days_enabled?: boolean;
    leave_in_advance_days?: number | null;
    auto_assign_new_employee_enabled?: boolean;
    isUnPaid?: boolean;
    isRoaster?: boolean;
    description?: string | null;
    is_past_date_leave_allowed?: boolean;
}

// ── Leave Balance ────────────────────────────────────
export interface LeaveBalanceLeaveType {
    id: number;
    name: string;
    is_partial_day_request_allowed: boolean;
    max_days_allowed: number | null;
    is_leave_in_advance_days_enabled: boolean;
    leave_in_advance_days: number | null;
    isUnPaid: boolean;
    isRoaster: boolean;
    description?: string | null;
    is_past_date_leave_allowed?: boolean;
}

export interface LeaveBalance {
    id: number;
    userId: number;
    leaveTypeId: number;
    allocated_leave_days: number;
    remaining_leave_days: number;
    leaveType?: LeaveBalanceLeaveType;
    /** Only on the roster leave type: the monthly picture (usable now, per-month figures, rules). */
    roster?: RosterSummary | null;
}

// Roster leave (earned by working on off days / holidays)
export interface RosterRulesInfo {
    monthly_limit: boolean;
    carry_last_week: boolean;
    carry_days: number;
    half_day_hours: number;
    full_day_hours: number;
}

export interface RosterMonthInfo {
    year: number;
    month: number; // 1-12
    earned: number;
    carried_in: number;
    used: number;
    available: number;
    expired: number;
    carried_out: number;
    is_current: boolean;
    is_past: boolean;
}

export interface RosterSummary {
    rules: RosterRulesInfo;
    usable_this_month: number;
    months: RosterMonthInfo[];
}

export interface RosterDutyInfo {
    date: string; // yyyy-MM-dd (the working day)
    year: number;
    month: number;
    clock_in: number; // Unix ms
    clock_out: number; // Unix ms
    hours: number;
    credit: number;
    kind: 'off_day' | 'holiday';
    holiday_name: string | null;
    in_carry_window: boolean;
}

export interface LeaveTakenInfo {
    id: number;
    start_date: number | null;
    end_date: number | null;
    days: number;
    status: ELeaveStatusType;
    is_partial_day: boolean;
    partial_period: string | null;
    reason: string | null;
    requested_at: number | null;
    decided_at: number | null;
    note: string | null;
}

export interface LeaveBalanceDetails {
    year: number;
    period_start: string;
    period_end: string;
    leave_type: { id: number; name: string; description: string | null; is_roster: boolean; is_unpaid: boolean; max_days_allowed: number | null };
    allocated: number;
    used: number;
    remaining: number;
    pending: number;
    is_override: boolean;
    leaves: LeaveTakenInfo[];
    roster: (RosterSummary & { total_earned: number; duties: RosterDutyInfo[] }) | null;
}

// ── Leave / Leave Request ────────────────────────────
export type ELeaveStatusType = 'Pending' | 'Approved' | 'Rejected' | 'Requested' | 'RequestApproved' | 'RequestRejected';

export type EPartialDayPeriod = 'Morning' | 'Afternoon';

export interface LeaveRecord {
    id: number;
    userId: number;
    user_id?: number;
    leaveTypeId: number;
    status: ELeaveStatusType;
    isApproved: boolean;
    isRejected: boolean;
    isPartialDay?: boolean;
    partialDayPeriod?: EPartialDayPeriod | null;
    start_date: number | null; // Unix ms
    end_date: number | null; // Unix ms
    total_leave_duration_days: number | null;
    assign_to: number | null;
    roaster_date: number | null;
    reason: string;
    attachment_url?: string | null;
    attachment_name?: string | null;
    approved_note: string | null;
    rejected_note: string | null;
    // ── Delegate / "Assign Responsibilities To" review flow ──
    isReviewRequested?: boolean; // true when assign_to was set on creation
    isReviewAccepted?: boolean; // the assigned colleague accepted the responsibility
    isReviewRejected?: boolean; // the assigned colleague declined
    reviewRespondedBy?: number | null;
    reviewRespondedAt?: number | null; // Unix ms
    review_note?: string | null;
    // ── Timestamps from BaseEntity & Leave entity ──
    createdAt?: number | null; // Unix ms — when request was submitted
    updatedAt?: number | null; // Unix ms — last update
    approvedAt?: number | null; // Unix ms — when approved
    rejectedAt?: number | null; // Unix ms — when rejected
    approvedBy?: number | null; // userId who approved
    rejectedBy?: number | null; // userId who rejected
    leaveType?: LeaveBalanceLeaveType;
    user?: any;
}

export interface LeaveCreateRequest {
    userId: number;
    leaveTypeId: number;
    isPartialDay: boolean;
    partialDayPeriod?: EPartialDayPeriod | null;
    startDate: number | null; // Unix ms
    endDate: number | null; // Unix ms
    totalLeaveDurationDays: number | null;
    roasterDate?: number | null; // Unix ms, for roster leaves
    assignTo?: number | null;
    reason: string;
    attachmentUrl?: string | null;
    attachmentName?: string | null;
}
