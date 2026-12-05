using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Model.Master
{
    public class CityRequest
    {


        [Required]
        [JsonPropertyName("name")]
        [MaxLength(255)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [JsonPropertyName("name_bn")]
        [MaxLength(255)]
        public string NameBn { get; set; } = string.Empty;

        [Required]
        [JsonPropertyName("content_key")]
        [MaxLength(200)]
        public string? ContentKey { get; set; } = string.Empty;

        [JsonPropertyName("image_url")]
        [MaxLength(500)]
        public string? ImageUrl { get; set; }

        [JsonPropertyName("district_id")]
        public int? DistrictId { get; set; }

    }

    public class CityUpdateRequest : UpdateRequest
    {



        [JsonPropertyName("name")]
        [MaxLength(255)]
        public string? Name { get; set; }


        [JsonPropertyName("name_bn")]
        [MaxLength(255)]
        public string? NameBn { get; set; }


        [JsonPropertyName("content_key")]
        [MaxLength(200)]
        public string? ContentKey { get; set; }

        [JsonPropertyName("image_url")]
        [MaxLength(500)]
        public string? ImageUrl { get; set; }

        [JsonPropertyName("district_id")]
        public int? DistrictId { get; set; }

    }
}
