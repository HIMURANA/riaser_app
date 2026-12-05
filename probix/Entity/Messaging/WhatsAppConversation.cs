using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProBix.Entity.Messaging
{
    /// <summary>One WhatsApp customer chat (one row per customer WhatsApp number) for the staff inbox.</summary>
    [Table("whatsapp_conversation")]
    public class WhatsAppConversation : BaseEntity
    {
        /// <summary>Customer's WhatsApp id (digits, country code first), as sent by the Cloud API.</summary>
        [Required, MaxLength(32)]
        [Column("wa_id")]
        public string WaId { get; set; } = "";

        [MaxLength(200)]
        [Column("profile_name")]
        public string? ProfileName { get; set; }

        /// <summary>Unix ms of the newest message (either direction); drives list order.</summary>
        [Column("last_message_at")]
        public long LastMessageAt { get; set; }

        /// <summary>Unix ms of the customer's newest message; WhatsApp allows free-form replies for 24 h after it.</summary>
        [Column("last_inbound_at")]
        public long? LastInboundAt { get; set; }

        [MaxLength(300)]
        [Column("last_message_preview")]
        public string? LastMessagePreview { get; set; }

        [Column("unread_count")]
        public int UnreadCount { get; set; }

        /// <summary>While in the future, n8n must not auto-reply (a staff member took over). Null = bot active.</summary>
        [Column("bot_paused_until")]
        public long? BotPausedUntil { get; set; }

        /// <summary>Where the chat comes from: the WhatsApp number (n8n) or the live chat widget on the public website.</summary>
        [Column("channel")]
        public WhatsAppChannel Channel { get; set; } = WhatsAppChannel.WhatsApp;

        /// <summary>Web chat only: SHA-256 (hex) of the visitor session token kept in the visitor's browser.</summary>
        [MaxLength(64)]
        [Column("visitor_token_hash")]
        public string? VisitorTokenHash { get; set; }

        /// <summary>Web chat only: the phone / WhatsApp number the visitor gave.</summary>
        [MaxLength(32)]
        [Column("visitor_phone")]
        public string? VisitorPhone { get; set; }

        public virtual ICollection<WhatsAppMessage> Messages { get; set; } = new List<WhatsAppMessage>();
    }

    public enum WhatsAppChannel { WhatsApp = 0, Web = 1, Ai = 2 }

    public enum WhatsAppDirection { Inbound = 0, Outbound = 1 }

    public enum WhatsAppSender { Customer = 0, Bot = 1, Staff = 2 }

    public enum WhatsAppMessageStatus { Received = 0, Sent = 1, Failed = 2 }

    [Table("whatsapp_message")]
    public class WhatsAppMessage : BaseEntity
    {
        [Column("conversation_id")]
        public int ConversationId { get; set; }

        [ForeignKey(nameof(ConversationId))]
        public virtual WhatsAppConversation? Conversation { get; set; }

        /// <summary>Meta message id (wamid...). Unique when present: makes n8n retries idempotent.</summary>
        [MaxLength(200)]
        [Column("wa_message_id")]
        public string? WaMessageId { get; set; }

        [Column("direction")]
        public WhatsAppDirection Direction { get; set; }

        [Column("sender")]
        public WhatsAppSender Sender { get; set; }

        [Column("body")]
        public string Body { get; set; } = "";

        [Column("status")]
        public WhatsAppMessageStatus Status { get; set; }

        [MaxLength(500)]
        [Column("error_text")]
        public string? ErrorText { get; set; }

        /// <summary>AI chat only: JSON with quick replies and the PI codes of the properties shown with this reply.</summary>
        [Column("payload", TypeName = "nvarchar(max)")]
        public string? Payload { get; set; }

        /// <summary>Staff member who sent it (Sender = Staff).</summary>
        [Column("staff_user_id")]
        public int? StaffUserId { get; set; }

        /// <summary>Unix ms when the message happened.</summary>
        [Column("sent_at")]
        public long SentAt { get; set; }
    }
}
