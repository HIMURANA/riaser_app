using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Website
{
    public class AreaGuideOptionRequest
    {
        [Required]
        [JsonPropertyName("title_en")]
        [MaxLength(255)]
        public string TitleEn { get; set; } = string.Empty;

        [JsonPropertyName("title_bn")]
        [MaxLength(255)]
        public string? TitleBn { get; set; }

        [Required]
        [JsonPropertyName("area_list_id")]
        public int AreaListId { get; set; }

        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }

    public class AreaGuideOptionUpdateRequest : UpdateRequest
    {
        [JsonPropertyName("title_en")]
        [MaxLength(255)]
        public string? TitleEn { get; set; }

        [JsonPropertyName("title_bn")]
        [MaxLength(255)]
        public string? TitleBn { get; set; }

        [JsonPropertyName("area_list_id")]
        public int? AreaListId { get; set; }

        [JsonPropertyName("status")]
        public bool? Status { get; set; }
    }
}
