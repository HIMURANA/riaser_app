using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Notification
{
    [Table("notification")]
    public class Notification : BaseEntity
    {
        [Column("user_id")]
        [JsonPropertyName("userId")]
        public int UserId { get; set; }

        [Column("type")]
        [JsonPropertyName("type")]
        public ENotificationType Type { get; set; }

        [Column("title")]
        [JsonPropertyName("title")]
        public string Title { get; set; } = string.Empty;

        [Column("message")]
        [JsonPropertyName("message")]
        public string Message { get; set; } = string.Empty;

        /// Frontend route the notification should navigate to when clicked, e.g. "/lead-management".
        [Column("link")]
        [JsonPropertyName("link")]
        public string? Link { get; set; }

        /// Id of the entity this notification is about (leadId, productId, leaveId, noticeId, ...).
        [Column("related_id")]
        [JsonPropertyName("relatedId")]
        public int? RelatedId { get; set; }

        [Column("is_read")]
        [JsonPropertyName("isRead")]
        public bool IsRead { get; set; } = false;

        [Column("read_at")]
        [JsonPropertyName("readAt")]
        public long? ReadAt { get; set; }
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ENotificationType
    {
        LeadAssigned,
        ProductAssigned,
        LeaveRequested,
        LeaveApproved,
        LeaveRejected,
        Notice,
        ResignationApplied,
        ResignationApproved,
        ResignationRejected,
        // Appended last: enum values are stored as ints.
        PropertySubmissionAssigned,
        // Media production & ad campaign workflow
        MediaRequestCreated,
        MediaShootScheduled,
        MediaShootDone,
        MediaReshootRequested,
        MediaPiCodeAssigned,
        MediaEditDue,
        MediaEditingDone,
        AdCampaignPublished,
        AdCampaignFailed,
        AdLeadReceived,
        AdQueryReceived,
        AdQueryOverdue,
        // Public property submissions: follow-up and onboarding hand-off
        PropertySubmissionOverdue,
        PropertySubmissionOnboarding,
        // Lead junk requests: seller asks, call center approves or reassigns
        LeadJunkRequested,
        LeadJunkDecided
    }
}
