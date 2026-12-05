using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Website
{
    public class SmsRecipientGroupRequest
    {
        [Required]
        [JsonPropertyName("name")]
        [MaxLength(255)]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("description")]
        [MaxLength(500)]
        public string? Description { get; set; }

        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }

    public class SmsRecipientGroupUpdateRequest : UpdateRequest
    {
        [JsonPropertyName("name")]
        [MaxLength(255)]
        public string? Name { get; set; }

        [JsonPropertyName("description")]
        [MaxLength(500)]
        public string? Description { get; set; }

        [JsonPropertyName("status")]
        public bool? Status { get; set; }
    }
}
