using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model
{
    public class SignupRequest
    {
        [Required]
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [Required]
        [JsonPropertyName("phone")]
        public string? Phone { get; set; }

        [Required]
        [JsonPropertyName("password")]
        public string? Password { get; set; }

        [Required]
        [JsonPropertyName("email")]
        public string? Email { get; set; }

    }
}
