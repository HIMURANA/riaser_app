using ProBix.Entity.Product;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Lead
{
    /// <summary>
    /// A completed registration of one product for a lead: the registered product, the registration amount and the
    /// commission earned. Created together with the lead's Registration activity; editable afterwards.
    /// </summary>
    [Table("lead_registration")]
    public class LeadRegistration : BaseEntity
    {
        [Required]
        [Column("lead_id")]
        public int LeadId { get; set; }

        [ForeignKey(nameof(LeadId))]
        [JsonIgnore]
        public virtual Lead? Lead { get; set; }

        /// <summary>The Registration activity this row came from.</summary>
        [Required]
        [Column("lead_activity_id")]
        public int LeadActivityId { get; set; }

        [ForeignKey(nameof(LeadActivityId))]
        [JsonIgnore]
        public virtual LeadActivity? LeadActivity { get; set; }

        [Required]
        [Column("product_id")]
        public int ProductId { get; set; }

        [ForeignKey(nameof(ProductId))]
        [JsonIgnore]
        public virtual ProductBasicInfo? Product { get; set; }

        /// <summary>The seller who registered it.</summary>
        [Required]
        [Column("seller_id")]
        public int SellerId { get; set; }

        [Column("registration_amount")]
        public decimal RegistrationAmount { get; set; }

        [Column("commission_amount")]
        public decimal CommissionAmount { get; set; }

        /// <summary>Unix milliseconds of the registration date the seller entered.</summary>
        [Column("registered_at")]
        public long RegisteredAt { get; set; }

        [Column("remarks")]
        [MaxLength(1000)]
        public string? Remarks { get; set; }
    }
}
