using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Leave
{
    [Table("leave_type")]
    public class LeaveType : BaseEntity
    {
        [Required]
        [StringLength(255)]
        [Column("name")]
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [Column("is_partial_day_request_allowed")]
        [JsonPropertyName("is_partial_day_request_allowed")]
        public bool IsPartialDayRequestAllowed { get; set; } = true;

        [Column("max_days_allowed")]
        [JsonPropertyName("max_days_allowed")]
        public int? MaxDaysAllowed { get; set; }

        [Column("is_leave_in_advance_days_enabled")]
        [JsonPropertyName("is_leave_in_advance_days_enabled")]
        public bool IsLeaveInAdvanceDaysEnabled { get; set; } = false;

        [Column("leave_in_advance_days")]
        [JsonPropertyName("leave_in_advance_days")]
        public int? LeaveInAdvanceDays { get; set; }

        [Column("auto_assign_new_employee_enabled")]
        [JsonPropertyName("auto_assign_new_employee_enabled")]
        public bool AutoAssignNewEmployeeEnabled { get; set; } = false;

        [Column("isUnpaid")]
        [JsonPropertyName("isUnPaid")]
        public bool IsUnPaid { get; set; } = false;

        [Column("isRoaster")]
        [JsonPropertyName("isRoaster")]
        public bool IsRoaster { get; set; } = false;

        [Column("description")]
        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [Column("is_past_date_leave_allowed")]
        [JsonPropertyName("is_past_date_leave_allowed")]
        public bool IsPastDateLeaveAllowed { get; set; } = false;
    }
}
