using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Model.Master
{
    public class AreaRequest
    {
        [Required]
        [JsonPropertyName("name")]
        [MaxLength(500)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [JsonPropertyName("name_bn")]
        [MaxLength(500)]
        public string NameBn { get; set; } = string.Empty;

        [JsonPropertyName("serial_no")]
        public int SerialNo { get; set; }

        [JsonPropertyName("image_url")]
        public string? ImageUrl { get; set; }

        [Required]
        [JsonPropertyName("city_id")]
        public int CityId { get; set; }
    }

    public class AreaUpdateRequest : UpdateRequest
    {
        [JsonPropertyName("name")]
        [MaxLength(500)]
        public string? Name { get; set; }

        [JsonPropertyName("name_bn")]
        [MaxLength(500)]
        public string? NameBn { get; set; }

        [JsonPropertyName("serial_no")]
        public int? SerialNo { get; set; }

        [JsonPropertyName("image_url")]
        public string? ImageUrl { get; set; }

        [JsonPropertyName("city_id")]
        public int? CityId { get; set; }
    }
}
