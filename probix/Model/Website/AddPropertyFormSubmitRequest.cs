using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Website
{
    // Public (anonymous) "Add Property" lead submission.
    public class AddPropertyFormSubmitRequest
    {
        [Required]
        [JsonPropertyName("name")]
        [MaxLength(255)]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("phone")]
        [MaxLength(50)]
        public string? Phone { get; set; }

        [JsonPropertyName("email")]
        [MaxLength(255)]
        public string? Email { get; set; }

        [JsonPropertyName("property_type")]
        [MaxLength(100)]
        public string? PropertyType { get; set; }

        [JsonPropertyName("purpose")]
        [MaxLength(100)]
        public string? Purpose { get; set; }

        [JsonPropertyName("city")]
        [MaxLength(100)]
        public string? City { get; set; }

        [JsonPropertyName("area")]
        [MaxLength(100)]
        public string? Area { get; set; }

        [JsonPropertyName("address")]
        [MaxLength(500)]
        public string? Address { get; set; }

        [JsonPropertyName("price")]
        [MaxLength(100)]
        public string? Price { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }
    }
}
