using System.Text.Json.Serialization;

namespace ProBix.Model.Leave
{
    public class LeaveBalanceDto
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("userId")]
        public int UserId { get; set; }

        [JsonPropertyName("leaveTypeId")]
        public int LeaveTypeId { get; set; }

        [JsonPropertyName("allocated_leave_days")]
        public decimal AllocatedLeaveDays { get; set; }

        [JsonPropertyName("remaining_leave_days")]
        public decimal RemainingLeaveDays { get; set; }

        [JsonPropertyName("leaveType")]
        public LeaveTypeDto? LeaveType { get; set; }
    }

    public class LeaveTypeDto
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("is_partial_day_request_allowed")]
        public bool IsPartialDayRequestAllowed { get; set; }

        [JsonPropertyName("max_days_allowed")]
        public int? MaxDaysAllowed { get; set; }

        [JsonPropertyName("is_leave_in_advance_days_enabled")]
        public bool IsLeaveInAdvanceDaysEnabled { get; set; }

        [JsonPropertyName("leave_in_advance_days")]
        public int? LeaveInAdvanceDays { get; set; }

        [JsonPropertyName("isUnPaid")]
        public bool IsUnPaid { get; set; }

        [JsonPropertyName("isRoaster")]
        public bool IsRoaster { get; set; }
    }
}
