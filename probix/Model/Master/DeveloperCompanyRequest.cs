using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Model.Master
{
    public class DeveloperCompanyRequest
    {
        [Required]
        [JsonPropertyName("name")]
        [MaxLength(500)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [JsonPropertyName("name_bn")]
        public string NameBn { get; set; } = string.Empty;

        [JsonPropertyName("serial_no")]
        public int? SerialNo { get; set; }
    }
    public class DeveloperCompanyUpdateRequest:UpdateRequest
    {
        
        [JsonPropertyName("name")]
        [MaxLength(500)]
        public string? Name { get; set; }

        
        [JsonPropertyName("name_bn")]
        public string? NameBn { get; set; } 

        [JsonPropertyName("serial_no")]
        public int? SerialNo { get; set; }
    }
}
