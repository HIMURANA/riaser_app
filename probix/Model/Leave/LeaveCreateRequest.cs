using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using ProBix.Entity.Leave;

namespace ProBix.Model.Leave
{
    public class LeaveCreateRequest
    {
        [Required]
        [JsonPropertyName("userId")]
        public int UserId { get; set; }

        [Required]
        [JsonPropertyName("leaveTypeId")]
        public int LeaveTypeId { get; set; }

        [JsonPropertyName("isPartialDay")]
        public bool IsPartialDay { get; set; } = false;

        [JsonPropertyName("partialDayPeriod")]
        public EPartialDayPeriod? PartialDayPeriod { get; set; }

        [JsonPropertyName("startDate")]
        public long? StartDate { get; set; }

        [JsonPropertyName("endDate")]
        public long? EndDate { get; set; }

        [JsonPropertyName("totalLeaveDurationDays")]
        public decimal? TotalLeaveDurationDays { get; set; }

        [JsonPropertyName("roasterDate")]
        public long? RoasterDate { get; set; }

        [JsonPropertyName("assignTo")]
        public int? AssignTo { get; set; }

        [Required]
        [JsonPropertyName("reason")]
        public string? Reason { get; set; }

        [JsonPropertyName("attachmentUrl")]
        public string? AttachmentUrl { get; set; }

        [JsonPropertyName("attachmentName")]
        public string? AttachmentName { get; set; }
    }
}
