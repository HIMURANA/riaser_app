using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Commission
{
    /// Admin-configurable flat bonus bracket keyed by a Land sale's profit (Sale.TotalCommission),
    /// on top of the normal percentage commission. Paid to the sale-closer (SalePersonId) only.
    [Table("land_profit_bonus_tier")]
    public class LandProfitBonusTier : BaseEntity
    {
        [Required]
        [Column("min_profit")]
        [JsonPropertyName("min_profit")]
        public decimal MinProfit { get; set; }

        /// Null = open-ended (e.g. "3 crore and above").
        [Column("max_profit")]
        [JsonPropertyName("max_profit")]
        public decimal? MaxProfit { get; set; }

        [Required]
        [Column("bonus_amount")]
        [JsonPropertyName("bonus_amount")]
        public decimal BonusAmount { get; set; }

        [Column("is_active")]
        [JsonPropertyName("isActive")]
        public bool IsActive { get; set; } = true;

        [Column("description")]
        [JsonPropertyName("description")]
        public string? Description { get; set; }
    }
}
