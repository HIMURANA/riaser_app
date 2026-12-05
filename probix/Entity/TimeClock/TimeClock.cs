using ProBix.Entity.Auth;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProBix.Entity.TimeClock
{
    [Table("time_clock")]
    public class TimeClock : BaseEntity
    {
        [Column("pre_clock_time")]
        public long? PreClockTime { get; set; }

        [Column("clock_start_time")]
        public long? ClockStartTime { get; set; }

        [Column("clock_end_time")]
        public long? ClockEndTime { get; set; }

        [Column("user_id")]
        public int UserId { get; set; }

        [Column("clockin_request_ip")]
        [MaxLength(255)]
        public string? ClockInRequestIp { get; set; }

        [Column("clockout_request_ip")]
        [MaxLength(255)]
        public string? ClockoutRequestIp { get; set; }

        [Column("clockin_location")]
        public string? ClockinLocation { get; set; }

        [Column("clockout_location")]
        public string? ClockoutLocation { get; set; }

        [Column("clockin_latitude", TypeName = "decimal(9,6)")]
        public decimal? ClockinLatitude { get; set; }

        [Column("clockin_longitude", TypeName = "decimal(9,6)")]
        public decimal? ClockinLongitude { get; set; }

        [Column("clockout_latitude", TypeName = "decimal(9,6)")]
        public decimal? ClockoutLatitude { get; set; }

        [Column("clockout_longitude", TypeName = "decimal(9,6)")]
        public decimal? ClockoutLongitude { get; set; }

        [Column("total_clock_duration")]
        public int? TotalClockDuration { get; set; }

        [Column("total_break_duration")]
        public int? TotalBreakDuration { get; set; }

        [Column("total_break_taken")]
        public int? TotalBreakTaken { get; set; }

        [Column("is_manually_edited")]
        public bool IsManuallyEdited { get; set; }
        public virtual ICollection<TimeClockEvent>? TimeClockEvents { get; set; }

        // Navigation Property
        [ForeignKey("UserId")]
        public virtual User? User { get; set; }
    }

    /// <summary>
    /// One row per HR correction to a TimeClock's punch-in/out — captures the before/after values
    /// so a full edit history can be shown, not just the last change (which BaseEntity already
    /// tracks for free via UpdatedBy/UpdatedAt on TimeClock itself).
    /// </summary>
    [Table("time_clock_edit_log")]
    public class TimeClockEditLog : BaseEntity
    {
        [Column("time_clock_id")]
        public int TimeClockId { get; set; }

        [Column("user_id")]
        public int UserId { get; set; }

        [Column("old_clock_start_time")]
        public long? OldClockStartTime { get; set; }

        [Column("new_clock_start_time")]
        public long? NewClockStartTime { get; set; }

        [Column("old_clock_end_time")]
        public long? OldClockEndTime { get; set; }

        [Column("new_clock_end_time")]
        public long? NewClockEndTime { get; set; }

        [Column("reason")]
        public string? Reason { get; set; }

        [ForeignKey("TimeClockId")]
        [System.Text.Json.Serialization.JsonIgnore]
        public virtual TimeClock? TimeClock { get; set; }
    }

    [Table("time_clock_event")]
    public class TimeClockEvent : BaseEntity
    {
        [Column("break_start_time")]
        public long? BreakStartTime { get; set; }

        [Column("break_end_time")]
        public long? BreakEndTime { get; set; }

        [Column("total_break_duration")]
        public int? TotalBreakDuration { get; set; }

        [Column("note")]
        public string? Note { get; set; }

        [Column("time_clock_id")]
        public int TimeClockId { get; set; }

        // Navigation Property
        [ForeignKey("TimeClockId")]
        [System.Text.Json.Serialization.JsonIgnore]
        public virtual TimeClock? TimeClock { get; set; }
    }

    [Table("time_clock_settings")]
    public class TimeClockSettings : BaseEntity
    {
        [Column("office_start_time")]
        public long? OfficeStartTime { get; set; }

        [Column("office_end_time")]
        public long? OfficeEndTime { get; set; }

        [Column("off_day")]
        public int[]? OffDay { get; set; }

        [Column("late_grace_time")]
        public int? LateGraceTime { get; set; }

        [Column("early_exit_grace_time")]
        public int? EarlyExitGraceTime { get; set; }

        [Column("device_ips")]
        public string[]? DeviceIps { get; set; }

        /// <summary>Hours (office time) a seller has to follow up a newly assigned lead.</summary>
        [Column("lead_follow_up_hours")]
        public double? LeadFollowUpHours { get; set; }

        /// <summary>Hours (office time) the call center has to contact a new lead-form query before it is overdue.</summary>
        [Column("query_follow_up_hours")]
        public double? QueryFollowUpHours { get; set; }

        // ── Attendance risk thresholds (Attendance Report) ──────────────────────────
        // Checked in order Danger -> Warning -> VeryGood -> Good (see AttendanceRiskClassifier).
        // Danger/Warning are "any of" thresholds; VeryGood requires all three at once.
        [Column("danger_rate_threshold")]
        public int? DangerRateThreshold { get; set; }

        [Column("danger_late_count")]
        public int? DangerLateCount { get; set; }

        [Column("danger_absent_days")]
        public int? DangerAbsentDays { get; set; }

        [Column("warning_rate_threshold")]
        public int? WarningRateThreshold { get; set; }

        [Column("warning_late_count")]
        public int? WarningLateCount { get; set; }

        [Column("warning_absent_days")]
        public int? WarningAbsentDays { get; set; }

        [Column("very_good_rate_threshold")]
        public int? VeryGoodRateThreshold { get; set; }

        [Column("very_good_late_count")]
        public int? VeryGoodLateCount { get; set; }

        // Leave-day thresholds — VeryGood also requires 0 leave days (hardcoded, like absent days).
        [Column("warning_leave_days")]
        public int? WarningLeaveDays { get; set; }

        [Column("danger_leave_days")]
        public int? DangerLeaveDays { get; set; }

        /// <summary>Payroll: this many late arrivals in a month = 1 day's salary deducted (see MonthlyAttendanceSummaryService).</summary>
        [Column("late_count_per_deduction_day")]
        public int? LateCountPerDeductionDay { get; set; }

        /// <summary>Minutes after office end time a punch-out still counts as "on time" — beyond this, it's a Late Exit (see AttendanceDetail).</summary>
        [Column("late_exit_grace_time")]
        public int? LateExitGraceTime { get; set; }

        /// <summary>Roster leave: a completed shift on an off-day/holiday of at least this many hours earns half a day (default 4).</summary>
        [Column("roster_half_day_min_hours", TypeName = "decimal(4,2)")]
        public decimal? RosterHalfDayMinHours { get; set; }

        /// <summary>Roster leave: a completed shift on an off-day/holiday of at least this many hours earns a full day (default 6).</summary>
        [Column("roster_full_day_min_hours", TypeName = "decimal(4,2)")]
        public decimal? RosterFullDayMinHours { get; set; }

        /// <summary>Roster leave must be used in the month it was earned (unused days expire at month end).</summary>
        [Column("roster_monthly_limit")]
        public bool? RosterMonthlyLimit { get; set; }

        /// <summary>With the monthly limit on: roster days earned in the last <see cref="RosterCarryDays"/> days of a month can also be used in the next month.</summary>
        [Column("roster_carry_last_week")]
        public bool? RosterCarryLastWeek { get; set; }

        /// <summary>How many days at the end of a month count as the carry-over window (default 7 = last week).</summary>
        [Column("roster_carry_days")]
        public int? RosterCarryDays { get; set; }

        /// <summary>
        /// HR may correct punch-in / punch-out on weekly off days and holidays (Attendance detail). OFF (null/false, the default): those days stay locked,
        /// exactly as before. Enforced by <c>TimeClockController.EditAttendance</c>, and the app hides the edit button when it is off.
        /// </summary>
        [Column("allow_edit_off_day_attendance")]
        public bool? AllowEditOffDayAttendance { get; set; }
    }

    /// <summary>
    /// Raw punch events received via ADMS push (devices in Cloud/ADMS mode call us over
    /// HTTP rather than accepting an inbound TCP pull). Kept so the nightly close-out
    /// (<see cref="ProBix.Service.AttendanceCloseOutHelper"/>) can find a past day's last
    /// punch for these devices the same way it already does for pulled devices.
    /// </summary>
    [Table("device_punch_log")]
    public class DevicePunchLog : BaseEntity
    {
        [Column("device_serial")]
        [MaxLength(64)]
        public string DeviceSerial { get; set; } = string.Empty;

        [Column("enroll_number")]
        [MaxLength(64)]
        public string EnrollNumber { get; set; } = string.Empty;

        [Column("punch_time")]
        public long PunchTime { get; set; }
    }

    /// <summary>
    /// Temporary diagnostic audit log of every request IClockController receives (handshake,
    /// polls, pushes) regardless of outcome — used while confirming a real device can reach
    /// the ADMS endpoints at all, since there's no other visibility into inbound device traffic.
    /// </summary>
    [Table("iclock_request_log")]
    public class IClockRequestLog : BaseEntity
    {
        [Column("endpoint")]
        [MaxLength(64)]
        public string Endpoint { get; set; } = string.Empty;

        [Column("method")]
        [MaxLength(8)]
        public string Method { get; set; } = string.Empty;

        [Column("query_string")]
        public string? QueryString { get; set; }

        [Column("remote_ip")]
        [MaxLength(64)]
        public string? RemoteIp { get; set; }

        [Column("body_preview")]
        public string? BodyPreview { get; set; }
    }
}
