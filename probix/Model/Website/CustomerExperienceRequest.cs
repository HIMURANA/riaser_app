using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Website
{
    public class CustomerExperienceRequest
    {
        [Required]
        [JsonPropertyName("title_en")]
        [MaxLength(500)]
        public string TitleEn { get; set; } = string.Empty;

        [JsonPropertyName("title_bn")]
        [MaxLength(500)]
        public string? TitleBn { get; set; }

        [JsonPropertyName("video_url")]
        [MaxLength(1000)]
        public string? VideoUrl { get; set; }

        [JsonPropertyName("thumbnail_image")]
        [MaxLength(500)]
        public string? ThumbnailImage { get; set; }

        [JsonPropertyName("serial_no")]
        public int SerialNo { get; set; } = 1;

        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }

    public class CustomerExperienceUpdateRequest : UpdateRequest
    {
        [JsonPropertyName("title_en")]
        [MaxLength(500)]
        public string? TitleEn { get; set; }

        [JsonPropertyName("title_bn")]
        [MaxLength(500)]
        public string? TitleBn { get; set; }

        [JsonPropertyName("video_url")]
        [MaxLength(1000)]
        public string? VideoUrl { get; set; }

        [JsonPropertyName("thumbnail_image")]
        [MaxLength(500)]
        public string? ThumbnailImage { get; set; }

        [JsonPropertyName("serial_no")]
        public int? SerialNo { get; set; }

        [JsonPropertyName("status")]
        public bool? Status { get; set; }
    }
}
