using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Website
{
    public class AreaGuideListRequest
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

        [JsonPropertyName("meta_description")]
        [MaxLength(1000)]
        public string? MetaDescription { get; set; }

        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
        [JsonPropertyName("tagline_en")]
        [MaxLength(400)]
        public string? TaglineEn { get; set; }

        [JsonPropertyName("tagline_bn")]
        [MaxLength(400)]
        public string? TaglineBn { get; set; }

        [JsonPropertyName("listing_area_id")]
        public int? ListingAreaId { get; set; }

        [JsonPropertyName("serial_no")]
        public int SerialNo { get; set; } = 1;

    }

    public class AreaGuideListUpdateRequest : UpdateRequest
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

        [JsonPropertyName("meta_description")]
        [MaxLength(1000)]
        public string? MetaDescription { get; set; }

        [JsonPropertyName("status")]
        public bool? Status { get; set; }
        [JsonPropertyName("tagline_en")]
        [MaxLength(400)]
        public string? TaglineEn { get; set; }

        [JsonPropertyName("tagline_bn")]
        [MaxLength(400)]
        public string? TaglineBn { get; set; }

        [JsonPropertyName("listing_area_id")]
        public int? ListingAreaId { get; set; }

        [JsonPropertyName("serial_no")]
        public int? SerialNo { get; set; }

    }
}
