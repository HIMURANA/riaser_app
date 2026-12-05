using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Website
{
    // Public (anonymous) contact form submission.
    public class ContactFormSubmitRequest
    {
        [Required]
        [JsonPropertyName("name")]
        [MaxLength(255)]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("email")]
        [MaxLength(255)]
        public string? Email { get; set; }

        [JsonPropertyName("phone")]
        [MaxLength(50)]
        public string? Phone { get; set; }

        [JsonPropertyName("subject")]
        [MaxLength(500)]
        public string? Subject { get; set; }

        [JsonPropertyName("message")]
        public string? Message { get; set; }
    }
}
