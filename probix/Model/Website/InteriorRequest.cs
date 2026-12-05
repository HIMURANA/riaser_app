using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Website
{
    public class InteriorRequest
    {
        [Required]
        [JsonPropertyName("title_en")]
        [MaxLength(500)]
        public string TitleEn { get; set; } = string.Empty;

        [JsonPropertyName("title_bn")]
        [MaxLength(500)]
        public string? TitleBn { get; set; }

        [JsonPropertyName("subtitle_en")]
        public string? SubtitleEn { get; set; }

        [JsonPropertyName("subtitle_bn")]
        public string? SubtitleBn { get; set; }

        [JsonPropertyName("banner_image")]
        [MaxLength(500)]
        public string? BannerImage { get; set; }

        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }

    public class InteriorUpdateRequest : UpdateRequest
    {
        [JsonPropertyName("title_en")]
        [MaxLength(500)]
        public string? TitleEn { get; set; }

        [JsonPropertyName("title_bn")]
        [MaxLength(500)]
        public string? TitleBn { get; set; }

        [JsonPropertyName("subtitle_en")]
        public string? SubtitleEn { get; set; }

        [JsonPropertyName("subtitle_bn")]
        public string? SubtitleBn { get; set; }

        [JsonPropertyName("banner_image")]
        [MaxLength(500)]
        public string? BannerImage { get; set; }

        [JsonPropertyName("status")]
        public bool? Status { get; set; }
    }
}
