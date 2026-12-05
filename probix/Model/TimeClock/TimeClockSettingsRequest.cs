using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Model.TimeClock
{
    public class TimeClockSettingsRequest
    {
        [JsonPropertyName("office_start_time")]
        public long? OfficeStartTime { get; set; }

        [JsonPropertyName("office_end_time")]
        public long? OfficeEndTime { get; set; }

        [JsonPropertyName("off_day")]
        public int[]? OffDay { get; set; }

        [JsonPropertyName("late_grace_time")]
        public int? LateGraceTime { get; set; }

        [JsonPropertyName("early_exit_grace_time")]
        public int? EarlyExitGraceTime { get; set; }

        [JsonPropertyName("device_ips")]
        public string[]? DeviceIps { get; set; }

        [JsonPropertyName("lead_follow_up_hours")]
        public double? LeadFollowUpHours { get; set; }

        [JsonPropertyName("query_follow_up_hours")]
        public double? QueryFollowUpHours { get; set; }

        [JsonPropertyName("danger_rate_threshold")]
        public int? DangerRateThreshold { get; set; }

        [JsonPropertyName("danger_late_count")]
        public int? DangerLateCount { get; set; }

        [JsonPropertyName("danger_absent_days")]
        public int? DangerAbsentDays { get; set; }

        [JsonPropertyName("warning_rate_threshold")]
        public int? WarningRateThreshold { get; set; }

        [JsonPropertyName("warning_late_count")]
        public int? WarningLateCount { get; set; }

        [JsonPropertyName("warning_absent_days")]
        public int? WarningAbsentDays { get; set; }

        [JsonPropertyName("very_good_rate_threshold")]
        public int? VeryGoodRateThreshold { get; set; }

        [JsonPropertyName("very_good_late_count")]
        public int? VeryGoodLateCount { get; set; }

        [JsonPropertyName("warning_leave_days")]
        public int? WarningLeaveDays { get; set; }

        [JsonPropertyName("danger_leave_days")]
        public int? DangerLeaveDays { get; set; }

        [JsonPropertyName("late_count_per_deduction_day")]
        public int? LateCountPerDeductionDay { get; set; }

        [JsonPropertyName("late_exit_grace_time")]
        public int? LateExitGraceTime { get; set; }

        [JsonPropertyName("roster_half_day_min_hours")]
        public decimal? RosterHalfDayMinHours { get; set; }

        [JsonPropertyName("roster_full_day_min_hours")]
        public decimal? RosterFullDayMinHours { get; set; }

        [JsonPropertyName("roster_monthly_limit")]
        public bool? RosterMonthlyLimit { get; set; }

        [JsonPropertyName("roster_carry_last_week")]
        public bool? RosterCarryLastWeek { get; set; }

        [JsonPropertyName("roster_carry_days")]
        public int? RosterCarryDays { get; set; }

        [JsonPropertyName("allow_edit_off_day_attendance")]
        public bool? AllowEditOffDayAttendance { get; set; }
    }
}
