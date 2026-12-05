using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model
{
    public class ResetPasswordRequest
    {
        [Required]
        [JsonPropertyName("userPhone")]
        public string? UserPhone { get; set; }

        [Required]
        [JsonPropertyName("newPassword")]
        public string? NewPassword { get; set; }

        [JsonPropertyName("verifyToken")]
        public string? VerifyToken { get; set; }
    }
}
