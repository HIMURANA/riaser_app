using System.Text.Json.Serialization;

namespace ProBix.Model.Commission
{
    public class LandProfitBonusTierRequest
    {
        public int? Id { get; set; }

        [JsonPropertyName("min_profit")]
        public decimal MinProfit { get; set; }

        [JsonPropertyName("max_profit")]
        public decimal? MaxProfit { get; set; }

        [JsonPropertyName("bonus_amount")]
        public decimal BonusAmount { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }
    }
}
