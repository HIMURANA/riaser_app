using ProBix.Entity.Messaging;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Notice
{
    public class NoticeCreateRequest
    {
        [Required]
        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [Required]
        [JsonPropertyName("content")]
        public string? Content { get; set; }

        [JsonPropertyName("priority")]
        public ENoticePriority Priority { get; set; } = ENoticePriority.Normal;

        [JsonPropertyName("activeFrom")]
        public long? ActiveFrom { get; set; }

        [JsonPropertyName("activeTo")]
        public long? ActiveTo { get; set; }

        [JsonPropertyName("isActive")]
        public bool IsActive { get; set; } = true;

        [JsonPropertyName("isPinned")]
        public bool IsPinned { get; set; } = false;

        [JsonPropertyName("attachmentUrl")]
        public string? AttachmentUrl { get; set; }

        [JsonPropertyName("attachmentName")]
        public string? AttachmentName { get; set; }

        [JsonPropertyName("attachmentType")]
        public string? AttachmentType { get; set; }
    }
}
