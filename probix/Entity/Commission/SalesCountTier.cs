using ProBix.Entity.Product;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Commission
{
    /// Admin-configurable rate escalation by how many sales a participant closed in the same calendar
    /// month (e.g. Apartment: 1st=5%, 2nd=6%, 3rd=7%, 4th+=8%+flat bonus).
    [Table("sales_count_tier")]
    public class SalesCountTier : BaseEntity
    {
        [Required]
        [Column("participant_type")]
        [JsonPropertyName("participant_type")]
        public ECommissionParticipantType ParticipantType { get; set; }

        /// Null = applies to all purposes.
        [Column("purpose")]
        [JsonPropertyName("purpose")]
        public PurposeType? Purpose { get; set; }

        [Required]
        [Column("min_ordinal")]
        [JsonPropertyName("min_ordinal")]
        public int MinOrdinal { get; set; }

        /// Null = open-ended (e.g. "4th and beyond").
        [Column("max_ordinal")]
        [JsonPropertyName("max_ordinal")]
        public int? MaxOrdinal { get; set; }

        [Required]
        [Column("percentage")]
        [JsonPropertyName("percentage")]
        public decimal Percentage { get; set; }

        /// Extra flat amount paid on top of the percentage commission at this tier (e.g. the 4th-sale
        /// BDT 20,000 bonus), added as its own separate SaleCommissionEntry.
        [Column("flat_bonus_amount")]
        [JsonPropertyName("flat_bonus_amount")]
        public decimal? FlatBonusAmount { get; set; }

        [Column("is_active")]
        [JsonPropertyName("isActive")]
        public bool IsActive { get; set; } = true;

        [Column("description")]
        [JsonPropertyName("description")]
        public string? Description { get; set; }
    }
}
