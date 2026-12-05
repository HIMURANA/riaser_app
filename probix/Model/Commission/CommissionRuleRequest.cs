using ProBix.Entity.Commission;
using ProBix.Entity.Product;
using System.Text.Json.Serialization;

namespace ProBix.Model.Commission
{
    public class CommissionRuleRequest
    {
        public int? Id { get; set; }

        [JsonPropertyName("participant_type")]
        public ECommissionParticipantType ParticipantType { get; set; }

        [JsonPropertyName("purpose")]
        public PurposeType? Purpose { get; set; }

        [JsonPropertyName("role_id")]
        public int? RoleId { get; set; }

        [JsonPropertyName("department_id")]
        public int? DepartmentId { get; set; }

        [JsonPropertyName("user_id")]
        public int? UserId { get; set; }

        [JsonPropertyName("mode")]
        public ECommissionRuleMode Mode { get; set; } = ECommissionRuleMode.Percentage;

        [JsonPropertyName("percentage")]
        public decimal? Percentage { get; set; }

        [JsonPropertyName("fixed_amount")]
        public decimal? FixedAmount { get; set; }

        [JsonPropertyName("self_generated_bonus_percentage")]
        public decimal? SelfGeneratedBonusPercentage { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }
    }
}
