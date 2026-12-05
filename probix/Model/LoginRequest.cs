using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model
{
    public class LoginRequest
    {
        [Required]
        [JsonPropertyName("phoneOrEmail")]
        public string? PhoneOrEmail { get; set; }

        [Required]
        [JsonPropertyName("password")]
        public string? Password { get; set; }
    }
}
