using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Website
{
    [Table("privacy_policies")]
    public class PrivacyPolicy : BaseEntity
    {
        [Column("policy_en")]
        [JsonPropertyName("policy_en")]
        public string? PolicyEn { get; set; }

        [Column("policy_bn")]
        [JsonPropertyName("policy_bn")]
        public string? PolicyBn { get; set; }

        [Column("status")]
        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }
}
