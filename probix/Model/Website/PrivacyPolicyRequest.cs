using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Website
{
    // Singleton content block (one row, no list/delete).
    public class PrivacyPolicyRequest
    {
        [JsonPropertyName("policy_en")]
        public string? PolicyEn { get; set; }

        [JsonPropertyName("policy_bn")]
        public string? PolicyBn { get; set; }

        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }
}
