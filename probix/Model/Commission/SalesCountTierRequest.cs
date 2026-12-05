using ProBix.Entity.Commission;
using ProBix.Entity.Product;
using System.Text.Json.Serialization;

namespace ProBix.Model.Commission
{
    public class SalesCountTierRequest
    {
        public int? Id { get; set; }

        [JsonPropertyName("participant_type")]
        public ECommissionParticipantType ParticipantType { get; set; }

        [JsonPropertyName("purpose")]
        public PurposeType? Purpose { get; set; }

        [JsonPropertyName("min_ordinal")]
        public int MinOrdinal { get; set; }

        [JsonPropertyName("max_ordinal")]
        public int? MaxOrdinal { get; set; }

        [JsonPropertyName("percentage")]
        public decimal Percentage { get; set; }

        [JsonPropertyName("flat_bonus_amount")]
        public decimal? FlatBonusAmount { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }
    }
}
