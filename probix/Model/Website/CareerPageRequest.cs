using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Website
{
    // Singleton content block (one row, no list/delete).
    public class CareerPageRequest
    {
        [Required]
        [JsonPropertyName("title_en")]
        [MaxLength(500)]
        public string TitleEn { get; set; } = "Careers";

        [JsonPropertyName("title_bn")]
        [MaxLength(500)]
        public string? TitleBn { get; set; }

        [JsonPropertyName("description_en")]
        public string? DescriptionEn { get; set; }

        [JsonPropertyName("description_bn")]
        public string? DescriptionBn { get; set; }

        [JsonPropertyName("banner_image")]
        [MaxLength(500)]
        public string? BannerImage { get; set; }

        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }
}
