using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Website
{
    public class GuideListRequest
    {
        [Required]
        [JsonPropertyName("title_en")]
        [MaxLength(255)]
        public string TitleEn { get; set; } = string.Empty;

        [JsonPropertyName("title_bn")]
        [MaxLength(255)]
        public string? TitleBn { get; set; }

        [JsonPropertyName("thumbnail")]
        [MaxLength(500)]
        public string? Thumbnail { get; set; }

        [JsonPropertyName("banner")]
        [MaxLength(500)]
        public string? Banner { get; set; }

        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
        [JsonPropertyName("intro_en")]
        [MaxLength(1000)]
        public string? IntroEn { get; set; }

        [JsonPropertyName("intro_bn")]
        [MaxLength(1000)]
        public string? IntroBn { get; set; }

    }

    public class GuideListUpdateRequest : UpdateRequest
    {
        [JsonPropertyName("title_en")]
        [MaxLength(255)]
        public string? TitleEn { get; set; }

        [JsonPropertyName("title_bn")]
        [MaxLength(255)]
        public string? TitleBn { get; set; }

        [JsonPropertyName("thumbnail")]
        [MaxLength(500)]
        public string? Thumbnail { get; set; }

        [JsonPropertyName("banner")]
        [MaxLength(500)]
        public string? Banner { get; set; }

        [JsonPropertyName("status")]
        public bool? Status { get; set; }
        [JsonPropertyName("intro_en")]
        [MaxLength(1000)]
        public string? IntroEn { get; set; }

        [JsonPropertyName("intro_bn")]
        [MaxLength(1000)]
        public string? IntroBn { get; set; }

    }
}
