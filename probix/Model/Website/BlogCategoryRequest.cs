using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Website
{
    public class BlogCategoryRequest
    {
        [Required]
        [JsonPropertyName("name_en")]
        [MaxLength(255)]
        public string NameEn { get; set; } = string.Empty;

        [JsonPropertyName("name_bn")]
        [MaxLength(255)]
        public string? NameBn { get; set; }

        [JsonPropertyName("serial_no")]
        public int SerialNo { get; set; } = 1;

        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }

    public class BlogCategoryUpdateRequest : UpdateRequest
    {
        [JsonPropertyName("name_en")]
        [MaxLength(255)]
        public string? NameEn { get; set; }

        [JsonPropertyName("name_bn")]
        [MaxLength(255)]
        public string? NameBn { get; set; }

        [JsonPropertyName("serial_no")]
        public int? SerialNo { get; set; }

        [JsonPropertyName("status")]
        public bool? Status { get; set; }
    }
}
