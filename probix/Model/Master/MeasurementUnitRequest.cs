using ProBix.Entity;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Model.Master
{

    public class MeasurementUnitRequest
    {
        [Required]
        [JsonPropertyName("name")]
        [MaxLength(500)]
        public string Name { get; set; }= string.Empty;

        [Required]
        [JsonPropertyName("short_name")]
        [MaxLength(100)]
        public string ShortName { get; set; }=string.Empty;

        [Required]
        [JsonPropertyName("name_bn")]
        [MaxLength(500)]
        public string NameBn { get; set; }= string.Empty;

        [Required]
        [JsonPropertyName("short_name_bn")]
        [MaxLength(100)]
        public string ShortNameBn { get; set; }= string.Empty;

    }

    public class MeasurementUnitUpdateRequest:UpdateRequest
    {
        
        [JsonPropertyName("name")]
        [MaxLength(500)]
        public string? Name { get; set; }

        
        [JsonPropertyName("short_name")]
        [MaxLength(100)]
        public string? ShortName { get; set; }

        
        [JsonPropertyName("name_bn")]
        [MaxLength(500)]
        public string? NameBn { get; set; }

        
        [JsonPropertyName("short_name_bn")]
        [MaxLength(100)]
        public string? ShortNameBn { get; set; } 

    }

}
