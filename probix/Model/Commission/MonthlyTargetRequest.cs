using ProBix.Entity.Product;
using System.Text.Json.Serialization;

namespace ProBix.Model.Commission
{
    public class MonthlyTargetRequest
    {
        public int? Id { get; set; }

        [JsonPropertyName("purpose")]
        public PurposeType Purpose { get; set; }

        [JsonPropertyName("branch_id")]
        public int? BranchId { get; set; }

        [JsonPropertyName("target_amount")]
        public decimal TargetAmount { get; set; }

        [JsonPropertyName("effective_from")]
        public long EffectiveFrom { get; set; }
    }
}
