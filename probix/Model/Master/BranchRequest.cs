using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Model.Master
{
    public class BranchRequest
    {
        [Required]
        [JsonPropertyName("name")]
        [MaxLength(500)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [JsonPropertyName("address")]
        [MaxLength(1000)]
        public string Address { get; set; } = string.Empty;
    }

    public class BranchUpdateRequest: UpdateRequest
    {
        [JsonPropertyName("name")]
        [MaxLength(500)]
        public string? Name { get; set; }

        [JsonPropertyName("address")]
        [MaxLength(1000)]
        public string? Address { get; set; }
    }
}
