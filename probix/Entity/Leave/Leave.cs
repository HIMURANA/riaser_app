using ProBix.Entity.Auth;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Leave
{
    [Table("leave")]
    public class Leave : BaseEntity
    {
        [Column("user_id")]
        [JsonPropertyName("user_id")]
        public int UserId { get; set; }

        [Column("leave_type_id")]
        [JsonPropertyName("leave_type_id")]
        public int LeaveTypeId { get; set; }

        [Column("status")]
        [JsonPropertyName("status")]
        public ELeaveStatusType Status { get; set; } = ELeaveStatusType.Pending;

        [Column("is_approved")]
        [JsonPropertyName("isApproved")]
        public bool IsApproved { get; set; } = false;

        [Column("is_review_requested")]
        [JsonPropertyName("isReviewRequested")]
        public bool IsReviewRequested { get; set; } = false;

        [Column("is_review_accepted")]
        [JsonPropertyName("isReviewAccepted")]
        public bool IsReviewAccepted { get; set; } = false;

        [Column("is_review_rejected")]
        [JsonPropertyName("isReviewRejected")]
        public bool IsReviewRejected { get; set; } = false;

        [Column("review_responded_by")]
        [JsonPropertyName("reviewRespondedBy")]
        public int? ReviewRespondedBy { get; set; }

        [Column("review_responded_at")]
        [JsonPropertyName("reviewRespondedAt")]
        public long? ReviewRespondedAt { get; set; }

        [Column("review_note")]
        [JsonPropertyName("review_note")]
        public string? ReviewNote { get; set; }

        [Column("approved_by")]
        [JsonPropertyName("approvedBy")]
        public int? ApprovedBy { get; set; }

        [Column("approved_at")]
        [JsonPropertyName("approvedAt")]
        public long? ApprovedAt { get; set; }

        [Column("approved_note")]
        [JsonPropertyName("approved_note")]
        public string? ApprovedNote { get; set; }

        [Column("is_rejected")]
        [JsonPropertyName("isRejected")]
        public bool IsRejected { get; set; } = false;

        [Column("rejected_by")]
        [JsonPropertyName("rejectedBy")]
        public int? RejectedBy { get; set; }

        [Column("rejected_at")]
        [JsonPropertyName("rejectedAt")]
        public long? RejectedAt { get; set; }

        [Column("rejected_note")]
        [JsonPropertyName("rejected_note")]
        public string? RejectedNote { get; set; }

        [Column("is_partial_day")]
        [JsonPropertyName("isPartialDay")]
        public bool IsPartialDay { get; set; } = false;

        [Column("partial_day_period")]
        [JsonPropertyName("partialDayPeriod")]
        public EPartialDayPeriod? PartialDayPeriod { get; set; }

        [Column("start_date")]
        [JsonPropertyName("start_date")]
        public long? StartDate { get; set; }

        [Column("end_date")]
        [JsonPropertyName("end_date")]
        public long? EndDate { get; set; }

        [Column("total_leave_duration_days")]
        [JsonPropertyName("total_leave_duration_days")]
        public decimal? TotalLeaveDurationDays { get; set; }

        [Column("assign_to")]
        [JsonPropertyName("assign_to")]
        public int? AssignTo { get; set; }

        [Column("roasterDate")]
        [JsonPropertyName("roaster_date")]
        public long? RoasterDate { get; set; }

        [Required]
        [Column("reason")]
        [JsonPropertyName("reason")]
        public string? Reason { get; set; }

        [Column("attachment_url")]
        [JsonPropertyName("attachment_url")]
        public string? AttachmentUrl { get; set; }

        [Column("attachment_name")]
        [JsonPropertyName("attachment_name")]
        public string? AttachmentName { get; set; }

        /* ================= Navigation Properties ================= */

        [ForeignKey(nameof(UserId))]
        public virtual User? User { get; set; }

        [ForeignKey(nameof(LeaveTypeId))]
        public virtual LeaveType? LeaveType { get; set; }
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ELeaveStatusType
    {
        Pending,
        Approved,
        Rejected,
        Requested,
        RequestApproved,
        RequestRejected
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum EPartialDayPeriod
    {
        Morning = 1,
        Afternoon = 2
    }
}
