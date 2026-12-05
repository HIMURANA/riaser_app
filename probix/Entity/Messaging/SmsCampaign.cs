using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProBix.Entity.Messaging
{
    [Table("sms_campaigns")]
    public class SmsCampaign : BaseEntity
    {
        [Required]
        [Column("title")]
        [MaxLength(255)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [Column("message")]
        public string Message { get; set; } = string.Empty;

        [Column("send_type")]
        public int SendType { get; set; } = 1; // 1 = Immediate, 2 = Scheduled

        [Column("group_id")]
        public int? GroupId { get; set; }

        [Column("recipients")]
        public string? Recipients { get; set; }

        [Column("is_executed")]
        public bool IsExecuted { get; set; } = false;

        [Column("scheduled_time")]
        [MaxLength(100)]
        public string? ScheduledTime { get; set; }

        [Column("status")]
        public bool Status { get; set; } = true;
    }
}
