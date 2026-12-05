using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Website
{
    public class GalleryAlbumRequest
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

        [JsonPropertyName("homepage")]
        public bool Homepage { get; set; } = true;

        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }

    public class GalleryAlbumUpdateRequest : UpdateRequest
    {
        [JsonPropertyName("name_en")]
        [MaxLength(255)]
        public string? NameEn { get; set; }

        [JsonPropertyName("name_bn")]
        [MaxLength(255)]
        public string? NameBn { get; set; }

        [JsonPropertyName("serial_no")]
        public int? SerialNo { get; set; }

        [JsonPropertyName("homepage")]
        public bool? Homepage { get; set; }

        [JsonPropertyName("status")]
        public bool? Status { get; set; }
    }
}
