using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Messaging
{
    [Table("notices")]
    public class Notice : BaseEntity
    {
        [Required]
        [StringLength(255)]
        [Column("title")]
        [JsonPropertyName("title")]
        public string Title { get; set; } = string.Empty;

        [Required]
        [Column("content")]
        [JsonPropertyName("content")]
        public string Content { get; set; } = string.Empty;

        [Column("priority")]
        [JsonPropertyName("priority")]
        public ENoticePriority Priority { get; set; } = ENoticePriority.Normal;

        [Column("active_from")]
        [JsonPropertyName("activeFrom")]
        public long? ActiveFrom { get; set; }

        [Column("active_to")]
        [JsonPropertyName("activeTo")]
        public long? ActiveTo { get; set; }

        [Column("is_active")]
        [JsonPropertyName("isActive")]
        public bool IsActive { get; set; } = true;

        [Column("is_pinned")]
        [JsonPropertyName("isPinned")]
        public bool IsPinned { get; set; } = false;

        [StringLength(500)]
        [Column("attachment_url")]
        [JsonPropertyName("attachmentUrl")]
        public string? AttachmentUrl { get; set; }

        [StringLength(255)]
        [Column("attachment_name")]
        [JsonPropertyName("attachmentName")]
        public string? AttachmentName { get; set; }

        [StringLength(50)]
        [Column("attachment_type")]
        [JsonPropertyName("attachmentType")]
        public string? AttachmentType { get; set; }

        [Column("view_count")]
        [JsonPropertyName("viewCount")]
        public int ViewCount { get; set; } = 0;
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ENoticePriority
    {
        Normal = 0,
        Important = 1,
        Urgent = 2
    }
}
