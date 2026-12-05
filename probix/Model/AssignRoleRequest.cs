using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model
{
    public class AssignRoleRequest
    {
        [Required]
        [JsonPropertyName("user_id")]
        public int UserId { get; set; }

        [Required]
        [JsonPropertyName("branch_id")]
        public int BranchId { get; set; }


        [Required]
        [JsonPropertyName("role_id")]
        public int RoleId { get; set; }
    }
}
