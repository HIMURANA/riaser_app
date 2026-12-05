using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Website
{
    public class GuideDetailRequest
    {
        [Required]
        [JsonPropertyName("guide_id")]
        public int GuideId { get; set; }

        [Required]
        [JsonPropertyName("title_en")]
        [MaxLength(255)]
        public string TitleEn { get; set; } = string.Empty;

        [JsonPropertyName("title_bn")]
        [MaxLength(255)]
        public string? TitleBn { get; set; }

        [JsonPropertyName("description_en")]
        public string? DescriptionEn { get; set; }

        [JsonPropertyName("description_bn")]
        public string? DescriptionBn { get; set; }

        [JsonPropertyName("image")]
        [MaxLength(500)]
        public string? Image { get; set; }

        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }

    public class GuideDetailUpdateRequest : UpdateRequest
    {
        [JsonPropertyName("guide_id")]
        public int? GuideId { get; set; }

        [JsonPropertyName("title_en")]
        [MaxLength(255)]
        public string? TitleEn { get; set; }

        [JsonPropertyName("title_bn")]
        [MaxLength(255)]
        public string? TitleBn { get; set; }

        [JsonPropertyName("description_en")]
        public string? DescriptionEn { get; set; }

        [JsonPropertyName("description_bn")]
        public string? DescriptionBn { get; set; }

        [JsonPropertyName("image")]
        [MaxLength(500)]
        public string? Image { get; set; }

        [JsonPropertyName("status")]
        public bool? Status { get; set; }
    }
}
