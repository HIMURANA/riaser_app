using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Website
{
    public class PartnerRequest
    {
        [Required]
        [JsonPropertyName("name")]
        [MaxLength(255)]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("logo")]
        [MaxLength(500)]
        public string? Logo { get; set; }

        [JsonPropertyName("website_url")]
        [MaxLength(500)]
        public string? WebsiteUrl { get; set; }

        [JsonPropertyName("serial_no")]
        public int SerialNo { get; set; } = 1;

        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }

    public class PartnerUpdateRequest : UpdateRequest
    {
        [JsonPropertyName("name")]
        [MaxLength(255)]
        public string? Name { get; set; }

        [JsonPropertyName("logo")]
        [MaxLength(500)]
        public string? Logo { get; set; }

        [JsonPropertyName("website_url")]
        [MaxLength(500)]
        public string? WebsiteUrl { get; set; }

        [JsonPropertyName("serial_no")]
        public int? SerialNo { get; set; }

        [JsonPropertyName("status")]
        public bool? Status { get; set; }
    }
}
