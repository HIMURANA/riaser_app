using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Website
{
    public class PropertyAdRequest
    {
        [Required]
        [JsonPropertyName("title_en")]
        [MaxLength(255)]
        public string TitleEn { get; set; } = string.Empty;

        [JsonPropertyName("title_bn")]
        [MaxLength(255)]
        public string? TitleBn { get; set; }

        /// <summary>"banner" or "side".</summary>
        [Required]
        [JsonPropertyName("ad_type")]
        [MaxLength(50)]
        public string AdType { get; set; } = "banner";

        [JsonPropertyName("position")]
        [MaxLength(50)]
        public string? Position { get; set; }

        [JsonPropertyName("image_url")]
        [MaxLength(500)]
        public string? ImageUrl { get; set; }

        [JsonPropertyName("link_url")]
        [MaxLength(1000)]
        public string? LinkUrl { get; set; }

        [JsonPropertyName("serial_no")]
        public int SerialNo { get; set; } = 1;

        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }

    public class PropertyAdUpdateRequest : UpdateRequest
    {
        [JsonPropertyName("title_en")]
        [MaxLength(255)]
        public string? TitleEn { get; set; }

        [JsonPropertyName("title_bn")]
        [MaxLength(255)]
        public string? TitleBn { get; set; }

        [JsonPropertyName("ad_type")]
        [MaxLength(50)]
        public string? AdType { get; set; }

        [JsonPropertyName("position")]
        [MaxLength(50)]
        public string? Position { get; set; }

        [JsonPropertyName("image_url")]
        [MaxLength(500)]
        public string? ImageUrl { get; set; }

        [JsonPropertyName("link_url")]
        [MaxLength(1000)]
        public string? LinkUrl { get; set; }

        [JsonPropertyName("serial_no")]
        public int? SerialNo { get; set; }

        [JsonPropertyName("status")]
        public bool? Status { get; set; }
    }
}
