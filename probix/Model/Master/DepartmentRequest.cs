using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Model.Master
{
    public class DepartmentRequest
    {
        [Required]
        [JsonPropertyName("name")]
        [MaxLength(500)]
        public string Name { get; set; }= string.Empty;
    }
    public class DepartmentUpdateRequest:UpdateRequest
    {
        
        [JsonPropertyName("name")]
        [MaxLength(500)]
        public string? Name { get; set; }
    }
}
