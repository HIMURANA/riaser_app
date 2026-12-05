using ProBix.Entity.Auth;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProBix.Entity.Messaging
{
    [Table("conversation")]
    public class Conversation
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Column("is_group")]
        public bool IsGroup { get; set; }

        [Column("name")]
        public string? Name { get; set; }

        [Column("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<User> Members { get; set; } = new List<User>();

        public ICollection<Message> Messages { get; set; } = new List<Message>();
    }

    [Table("message")]
    public class Message : BaseEntity
    {

        [Column("conversation_id")]
        public int ConversationId { get; set; }

        public Conversation Conversation { get; set; } = null!;

        [Column("sender_id")]
        public int SenderId { get; set; }

        public User Sender { get; set; } = null!;

        [Column("content")]
        public string? Content { get; set; }

        [Column("is_deleted")]
        public bool IsDeleted { get; set; } = false;

        public ICollection<MessageAttachment> Attachments { get; set; } = new List<MessageAttachment>();

        public ICollection<MessageReadReceipt> ReadReceipts { get; set; } = new List<MessageReadReceipt>();
    }

    [Table("message_attachment")]
    public class MessageAttachment
    {
        [Key] 
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Column("message_id")]
        public int MessageId { get; set; }

        public Message Message { get; set; } = null!;

        [Column("file_url")]
        [Length(3, 500)]
        public string FileUrl { get; set; } = null!;

        [Column("file_name")]
        [Length(1, 200)]
        public string? FileName { get; set; }

        [Column("file_size")]
        public long FileSize { get; set; }

        [Column("content_type")]
        [Length(1, 200)]
        public string? ContentType { get; set; }
    }

    [Table("message_read_receipt")]
    public class MessageReadReceipt
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Column("message_id")]
        public int MessageId { get; set; }

        public Message Message { get; set; } = null!;

        [Column("user_id")]
        public int UserId { get; set; }

        [Column("read_at")]
        public DateTime ReadAt { get; set; } = DateTime.UtcNow;
    }

    [Table("user_connection")]
    public class UserConnection
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Column("user_id")]
        public int UserId { get; set; }

        public User User { get; set; } = null!;

        [Column("connection_id")]
        [Length(1, 200)]
        public string ConnectionId { get; set; } = null!;

        [Column("device_info")]
        [Length(0, 500)]
        public string? DeviceInfo { get; set; }

        [Column("last_seen")]
        public long? LastSeen { get; set; }
    }
}
 