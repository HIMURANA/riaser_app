using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Website
{
    // Singleton-per-interior content block (one row per interior_id).
    public class JustCallAwayRequest
    {
        [Required]
        [JsonPropertyName("interior_id")]
        public int InteriorId { get; set; }

        [JsonPropertyName("title_en")]
        [MaxLength(255)]
        public string TitleEn { get; set; } = "Just A Call Away";

        [JsonPropertyName("title_bn")]
        [MaxLength(255)]
        public string? TitleBn { get; set; }

        [JsonPropertyName("description_en")]
        public string? DescriptionEn { get; set; }

        [JsonPropertyName("description_bn")]
        public string? DescriptionBn { get; set; }

        [Required]
        [JsonPropertyName("phone_no")]
        [MaxLength(50)]
        public string PhoneNo { get; set; } = string.Empty;

        [JsonPropertyName("image")]
        [MaxLength(500)]
        public string? Image { get; set; }
    }
}
