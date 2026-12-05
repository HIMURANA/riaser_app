using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Website
{
    public class HeroSlideRequest
    {
        [Required, MaxLength(500)]
        [JsonPropertyName("image_path")]
        public string ImagePath { get; set; } = string.Empty;

        [MaxLength(300)] [JsonPropertyName("alt_en")] public string? AltEn { get; set; }
        [MaxLength(300)] [JsonPropertyName("alt_bn")] public string? AltBn { get; set; }
        [JsonPropertyName("status")] public bool Status { get; set; } = true;
    }

    /// Whole hero saved in one request (settings + ordered slides) so it is validated and stored atomically.
    public class HeroSettingsRequest
    {
        [Required, RegularExpression("^(video|slider)$", ErrorMessage = "Mode must be 'video' or 'slider'.")]
        [JsonPropertyName("mode")] public string Mode { get; set; } = "video";

        [MaxLength(500)] [JsonPropertyName("video_path")] public string? VideoPath { get; set; }
        [MaxLength(500)] [JsonPropertyName("poster_path")] public string? PosterPath { get; set; }

        [Range(2, 30)]
        [JsonPropertyName("slide_interval_seconds")] public int SlideIntervalSeconds { get; set; } = 5;

        [MaxLength(200)] [JsonPropertyName("eyebrow_en")] public string? EyebrowEn { get; set; }
        [MaxLength(200)] [JsonPropertyName("eyebrow_bn")] public string? EyebrowBn { get; set; }

        [MaxLength(300)] [JsonPropertyName("title_en")] public string TitleEn { get; set; } = string.Empty;
        [MaxLength(300)] [JsonPropertyName("title_bn")] public string TitleBn { get; set; } = string.Empty;
        [MaxLength(600)] [JsonPropertyName("subtitle_en")] public string SubtitleEn { get; set; } = string.Empty;
        [MaxLength(600)] [JsonPropertyName("subtitle_bn")] public string SubtitleBn { get; set; } = string.Empty;

        [MaxLength(12)]
        [JsonPropertyName("slides")] public List<HeroSlideRequest> Slides { get; set; } = new();
    }
}
