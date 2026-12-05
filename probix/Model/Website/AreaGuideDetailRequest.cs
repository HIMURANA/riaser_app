using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Website
{
    public class AreaGuideDetailRequest
    {
        [Required]
        [JsonPropertyName("area_id")]
        public int AreaId { get; set; }

        [Required]
        [JsonPropertyName("option_id")]
        public int OptionId { get; set; }

        [JsonPropertyName("description_en")]
        public string? DescriptionEn { get; set; }

        [JsonPropertyName("description_bn")]
        public string? DescriptionBn { get; set; }

        [JsonPropertyName("image")]
        [MaxLength(500)]
        public string? Image { get; set; }

        [JsonPropertyName("first_video_url")]
        [MaxLength(500)]
        public string? FirstVideoUrl { get; set; }

        [JsonPropertyName("second_video_url")]
        [MaxLength(500)]
        public string? SecondVideoUrl { get; set; }

        [JsonPropertyName("meta_description")]
        [MaxLength(1000)]
        public string? MetaDescription { get; set; }

        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }

    public class AreaGuideDetailUpdateRequest : UpdateRequest
    {
        [JsonPropertyName("area_id")]
        public int? AreaId { get; set; }

        [JsonPropertyName("option_id")]
        public int? OptionId { get; set; }

        [JsonPropertyName("description_en")]
        public string? DescriptionEn { get; set; }

        [JsonPropertyName("description_bn")]
        public string? DescriptionBn { get; set; }

        [JsonPropertyName("image")]
        [MaxLength(500)]
        public string? Image { get; set; }

        [JsonPropertyName("first_video_url")]
        [MaxLength(500)]
        public string? FirstVideoUrl { get; set; }

        [JsonPropertyName("second_video_url")]
        [MaxLength(500)]
        public string? SecondVideoUrl { get; set; }

        [JsonPropertyName("meta_description")]
        [MaxLength(1000)]
        public string? MetaDescription { get; set; }

        [JsonPropertyName("status")]
        public bool? Status { get; set; }
    }
}
