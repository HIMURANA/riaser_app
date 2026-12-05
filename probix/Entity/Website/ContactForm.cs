using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.Website
{
    [Table("contact_forms")]
    public class ContactForm : BaseEntity
    {
        [Required]
        [Column("name")]
        [JsonPropertyName("name")]
        [MaxLength(255)]
        public string Name { get; set; } = string.Empty;

        [Column("email")]
        [JsonPropertyName("email")]
        [MaxLength(255)]
        public string? Email { get; set; }

        [Column("phone")]
        [JsonPropertyName("phone")]
        [MaxLength(50)]
        public string? Phone { get; set; }

        [Column("subject")]
        [JsonPropertyName("subject")]
        [MaxLength(500)]
        public string? Subject { get; set; }

        [Column("message")]
        [JsonPropertyName("message")]
        public string? Message { get; set; }

        [Column("status")]
        [JsonPropertyName("status")]
        public bool Status { get; set; } = true;
    }
}
