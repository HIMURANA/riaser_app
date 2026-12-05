using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model
{
    public class SelectRoleRequest
    {
        [Required]
        [JsonPropertyName("user_id")]
        public string? UserId { get; set; }

        [Required]
        [JsonPropertyName("role_id")]
        public string? RoleId { get; set; }
    }
}
