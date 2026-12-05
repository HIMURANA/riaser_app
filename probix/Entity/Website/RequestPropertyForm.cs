using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Website
{
    [Table("request_property_forms")]
    public class RequestPropertyForm : BaseEntity
    {
        [Required]
        [Column("name")]
        [JsonPropertyName("name")]
        [MaxLength(255)]
        public string Name { get; set; } = string.Empty;

        [Column("phone")]
        [JsonPropertyName("phone")]
        [MaxLength(50)]
        public string? Phone { get; set; }

        [Column("email")]
        [JsonPropertyName("email")]
        [MaxLength(255)]
        public string? Email { get; set; }

        [Column("property_type")]
        [JsonPropertyName("property_type")]
        [MaxLength(100)]
        public string? PropertyType { get; set; }

        [Column("purpose")]
        [JsonPropertyName("purpose")]
        [MaxLength(100)]
        public string? Purpose { get; set; }

        [Column("city")]
        [JsonPropertyName("city")]
        [MaxLength(100)]
        public string? City { get; set; }

        [Column("area")]
        [JsonPropertyName("area")]
        [MaxLength(100)]
        public string? Area { get; set; }

        [Column("budget")]
        [JsonPropertyName("budget")]
        [MaxLength(100)]
        public string? Budget { get; set; }

        [Column("description")]
        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [Column("status")]
        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }
}
