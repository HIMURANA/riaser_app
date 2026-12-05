using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProBix.Entity.Messaging
{
    [Table("recipient_group_clients")]
    public class RecipientGroupClient : BaseEntity
    {
        [Column("group_id")]
        public int GroupId { get; set; }

        [Column("client_name")]
        [MaxLength(255)]
        public string? ClientName { get; set; }

        [Required]
        [Column("phone_no")]
        [MaxLength(50)]
        public string PhoneNo { get; set; } = string.Empty;

        [Column("status")]
        public bool Status { get; set; } = true;
    }
}
