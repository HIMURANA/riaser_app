using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Website
{
    public class BannerSectionRequest
    {
        [Required]
        [JsonPropertyName("title_en")]
        [MaxLength(500)]
        public string TitleEn { get; set; } = string.Empty;

        [JsonPropertyName("title_bn")]
        [MaxLength(500)]
        public string? TitleBn { get; set; }

        [JsonPropertyName("subtitle_en")]
        [MaxLength(1000)]
        public string? SubtitleEn { get; set; }

        [JsonPropertyName("subtitle_bn")]
        [MaxLength(1000)]
        public string? SubtitleBn { get; set; }

        [JsonPropertyName("description_en")]
        public string? DescriptionEn { get; set; }

        [JsonPropertyName("description_bn")]
        public string? DescriptionBn { get; set; }

        [JsonPropertyName("banner_image")]
        [MaxLength(500)]
        public string? BannerImage { get; set; }

        [JsonPropertyName("video_url")]
        [MaxLength(1000)]
        public string? VideoUrl { get; set; }

        [JsonPropertyName("button_url")]
        [MaxLength(1000)]
        public string? ButtonUrl { get; set; }

        /// <summary>"home" (site homepage) or "add_property" (Add Property page). Matches legacy banner_type 0/1.</summary>
        [JsonPropertyName("banner_type")]
        [MaxLength(100)]
        public string BannerType { get; set; } = "add_property";

        [JsonPropertyName("serial_no")]
        public int SerialNo { get; set; } = 1;

        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }

    public class BannerSectionUpdateRequest : UpdateRequest
    {
        [JsonPropertyName("title_en")]
        [MaxLength(500)]
        public string? TitleEn { get; set; }

        [JsonPropertyName("title_bn")]
        [MaxLength(500)]
        public string? TitleBn { get; set; }

        [JsonPropertyName("subtitle_en")]
        [MaxLength(1000)]
        public string? SubtitleEn { get; set; }

        [JsonPropertyName("subtitle_bn")]
        [MaxLength(1000)]
        public string? SubtitleBn { get; set; }

        [JsonPropertyName("description_en")]
        public string? DescriptionEn { get; set; }

        [JsonPropertyName("description_bn")]
        public string? DescriptionBn { get; set; }

        [JsonPropertyName("banner_image")]
        [MaxLength(500)]
        public string? BannerImage { get; set; }

        [JsonPropertyName("video_url")]
        [MaxLength(1000)]
        public string? VideoUrl { get; set; }

        [JsonPropertyName("button_url")]
        [MaxLength(1000)]
        public string? ButtonUrl { get; set; }

        [JsonPropertyName("banner_type")]
        [MaxLength(100)]
        public string? BannerType { get; set; }

        [JsonPropertyName("serial_no")]
        public int? SerialNo { get; set; }

        [JsonPropertyName("status")]
        public bool? Status { get; set; }
    }
}
