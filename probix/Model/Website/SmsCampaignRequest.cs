using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Website
{
    public class SmsCampaignRequest
    {
        [Required]
        [JsonPropertyName("title")]
        [MaxLength(255)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [JsonPropertyName("message")]
        public string Message { get; set; } = string.Empty;

        /// <summary>1 = Immediate, 2 = Scheduled.</summary>
        [JsonPropertyName("send_type")]
        public int SendType { get; set; } = 1;

        [JsonPropertyName("group_id")]
        public int? GroupId { get; set; }

        /// <summary>Ad-hoc comma/newline separated phone numbers, used when no group_id is set.</summary>
        [JsonPropertyName("recipients")]
        public string? Recipients { get; set; }

        [JsonPropertyName("scheduled_time")]
        [MaxLength(100)]
        public string? ScheduledTime { get; set; }

        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }

    public class SmsCampaignUpdateRequest : UpdateRequest
    {
        [JsonPropertyName("title")]
        [MaxLength(255)]
        public string? Title { get; set; }

        [JsonPropertyName("message")]
        public string? Message { get; set; }

        [JsonPropertyName("send_type")]
        public int? SendType { get; set; }

        [JsonPropertyName("group_id")]
        public int? GroupId { get; set; }

        [JsonPropertyName("recipients")]
        public string? Recipients { get; set; }

        [JsonPropertyName("scheduled_time")]
        [MaxLength(100)]
        public string? ScheduledTime { get; set; }

        [JsonPropertyName("status")]
        public bool? Status { get; set; }
    }
}
