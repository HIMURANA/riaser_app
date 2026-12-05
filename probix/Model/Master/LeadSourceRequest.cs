using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Master
{
    public class LeadSourceRequest
    {

        [Required]
        [JsonPropertyName("name")]
        [MaxLength(500)]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("serial_no")]
        public int? SerialNo { get; set; }
    }
    public class LeadSourceUpdateRequest : UpdateRequest
    {

        [JsonPropertyName("name")]
        [MaxLength(500)]
        public string? Name { get; set; }

        [JsonPropertyName("serial_no")]
        public int? SerialNo { get; set; }
    }
}

