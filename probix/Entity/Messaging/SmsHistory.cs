using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProBix.Entity.Messaging
{
    [Table("sms_histories")]
    public class SmsHistory : BaseEntity
    {
        [Required]
        [Column("recipients")]
        public string Recipients { get; set; } = string.Empty;

        [Required]
        [Column("message")]
        public string Message { get; set; } = string.Empty;

        [Column("send_type")]
        public int SendType { get; set; } = 1;

        [Column("status")]
        public bool Status { get; set; } = true;
    }
}
