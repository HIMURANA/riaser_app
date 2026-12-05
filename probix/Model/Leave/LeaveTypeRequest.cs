using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Model.Leave
{
    public class LeaveTypeRequest
    {
        [Required]
        [StringLength(255)]
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("is_partial_day_request_allowed")]
        public bool IsPartialDayRequestAllowed { get; set; } = true;

        [JsonPropertyName("max_days_allowed")]
        public int? MaxDaysAllowed { get; set; }

        [JsonPropertyName("is_leave_in_advance_days_enabled")]
        public bool IsLeaveInAdvanceDaysEnabled { get; set; } = false;

        [JsonPropertyName("leave_in_advance_days")]
        public int? LeaveInAdvanceDays { get; set; }

        [JsonPropertyName("auto_assign_new_employee_enabled")]
        public bool AutoAssignNewEmployeeEnabled { get; set; } = false;

        [JsonPropertyName("isUnPaid")]
        public bool IsUnPaid { get; set; } = false;

        [JsonPropertyName("isRoaster")]
        public bool IsRoaster { get; set; } = false;

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("is_past_date_leave_allowed")]
        public bool IsPastDateLeaveAllowed { get; set; } = false;
    }

    public class LeaveTypeUpdateRequest : UpdateRequest
    {
        [StringLength(255)]
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("is_partial_day_request_allowed")]
        public bool IsPartialDayRequestAllowed { get; set; } = true;

        [JsonPropertyName("max_days_allowed")]
        public int? MaxDaysAllowed { get; set; }

        [JsonPropertyName("is_leave_in_advance_days_enabled")]
        public bool IsLeaveInAdvanceDaysEnabled { get; set; } = false;

        [JsonPropertyName("leave_in_advance_days")]
        public int? LeaveInAdvanceDays { get; set; }

        [JsonPropertyName("auto_assign_new_employee_enabled")]
        public bool AutoAssignNewEmployeeEnabled { get; set; } = false;

        // These were missing — update now covers all fields
        [JsonPropertyName("isUnPaid")]
        public bool IsUnPaid { get; set; } = false;

        [JsonPropertyName("isRoaster")]
        public bool IsRoaster { get; set; } = false;

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("is_past_date_leave_allowed")]
        public bool IsPastDateLeaveAllowed { get; set; } = false;
    }
}
