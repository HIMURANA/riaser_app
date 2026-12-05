using ProBix.Entity.Master;
using ProBix.Entity.Product;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Commission
{
    /// Admin-configurable monthly sales target. BranchId null = company-wide (used for Rent/Land);
    /// BranchId set = per-branch (used for Apartment/Sell). The most recent row (by EffectiveFrom,
    /// not after "now") for the given Purpose+BranchId applies.
    [Table("monthly_target")]
    public class MonthlyTarget : BaseEntity
    {
        [Required]
        [Column("purpose")]
        [JsonPropertyName("purpose")]
        public PurposeType Purpose { get; set; }

        [Column("branch_id")]
        [JsonPropertyName("branch_id")]
        public int? BranchId { get; set; }

        [Required]
        [Column("target_amount")]
        [JsonPropertyName("target_amount")]
        public decimal TargetAmount { get; set; }

        [Required]
        [Column("effective_from")]
        [JsonPropertyName("effective_from")]
        public long EffectiveFrom { get; set; }

        [Column("is_active")]
        [JsonPropertyName("isActive")]
        public bool IsActive { get; set; } = true;

        [ForeignKey(nameof(BranchId))]
        public virtual Branch? Branch { get; set; }
    }
}
