using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProBix.Entity.Messaging
{
    [Table("sms_recipient_groups")]
    public class SmsRecipientGroup : BaseEntity
    {
        [Required]
        [Column("name")]
        [MaxLength(255)]
        public string Name { get; set; } = string.Empty;

        [Column("description")]
        [MaxLength(500)]
        public string? Description { get; set; }

        [Column("status")]
        public bool Status { get; set; } = true;
    }
}
