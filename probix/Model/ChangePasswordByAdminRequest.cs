using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model
{
    public class ChangePasswordByAdminRequest
    {
        [Required]
        [JsonPropertyName("userId")]
        public int UserId { get; set; }

        [Required]
        [JsonPropertyName("newPassword")]
        public string? NewPassword { get; set; }
    }
}
