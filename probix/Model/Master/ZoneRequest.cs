using ProBix.Entity;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Model.Master
{
    public class ZoneRequest
    {
       
            [Required]
            [JsonPropertyName("name")]
            [MaxLength(255)]
            public string Name { get; set; } = string.Empty;

            [Required]
            [JsonPropertyName("name_bn")]
            [MaxLength(255)]
            public string NameBn { get; set; } = string.Empty;

            [JsonPropertyName("serial_no")]
            public int SerialNo { get; set; }

            [JsonPropertyName("image_url")]
            [MaxLength(500)]
            public string? ImageUrl { get; set; }

            [Required]
            [JsonPropertyName("area_id")]
            public int AreaId { get; set; }
        
    }
    public class ZoneUpdateRequest:UpdateRequest
    {

        
        [JsonPropertyName("name")]
        [MaxLength(255)]
        public string? Name { get; set; }

        
        [JsonPropertyName("name_bn")]
        [MaxLength(255)]
        public string? NameBn { get; set; } 

        [JsonPropertyName("serial_no")]
        public int? SerialNo { get; set; }

        [JsonPropertyName("image_url")]
        [MaxLength(500)]
        public string? ImageUrl { get; set; }

       
        [JsonPropertyName("area_id")]
        public int? AreaId { get; set; }

    }
}
