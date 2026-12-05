using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Lead
{
    [Table("lead_activities")]
    public class LeadActivity : BaseEntity
    {
        [Required]
        [Column("lead_id")]
        public int LeadId { get; set; }

        [ForeignKey("LeadId")]
        [JsonIgnore]   // 👈 break the cycle
        public virtual Lead? Lead { get; set; }

        [Required]
        [Column("status")]
        public LeadActivityStatus Status { get; set; }

        [Column("assign_to")]
        public int? AssignTo { get; set; }

        [Column("activity_at")]
        public long? ActivityAt { get; set; }

        [Column("price_match")]
        public long? PriceMatch { get; set; }

        [Column("offered_price")]
        public long? OfferedPrice { get; set; }

        [Column("products")]
        public int[]? ProductIds { get; set; }

        [Column("token_amount")]
        public long? TokenAmount { get; set; }

        [Column("remarks")]
        [MaxLength(1000)]
        public string? Remarks { get; set; }
    }
}

public enum LeadActivityStatus
{
    All = 0,
    LeadEntry = 1,
    Transfer = 2,
    Assign = 3,
    KYC = 4,
    Prospect = 5,
    HighProspect = 6,
    Token = 7,
    Registration = 8,
    Hold = 9,
    Junk = 10
}

