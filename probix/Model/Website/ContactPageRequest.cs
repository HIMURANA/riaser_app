using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Website
{
    // Singleton content block (one row, no list/delete).
    public class ContactPageRequest
    {
        [Required]
        [JsonPropertyName("title_en")]
        [MaxLength(255)]
        public string TitleEn { get; set; } = "Contact Us";

        [JsonPropertyName("title_bn")]
        [MaxLength(255)]
        public string? TitleBn { get; set; }

        [JsonPropertyName("address_en")]
        public string? AddressEn { get; set; }

        [JsonPropertyName("address_bn")]
        public string? AddressBn { get; set; }

        [JsonPropertyName("phone")]
        [MaxLength(100)]
        public string? Phone { get; set; }

        [JsonPropertyName("email")]
        [MaxLength(255)]
        public string? Email { get; set; }

        [JsonPropertyName("map_url")]
        [MaxLength(1000)]
        public string? MapUrl { get; set; }

        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }
}
