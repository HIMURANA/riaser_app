using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Auth
{
    public class MenuPermissionDto
    {
        [Required]
        [JsonPropertyName("Id")]
        public int Id { get; set; }

        [Required]
        [JsonPropertyName("role_id")]
        public int RoleId { get; set; }

        [Required]
        [JsonPropertyName("serial")]
        public int Serial { get; set; }

        [Required]
        [JsonPropertyName("icon")]
        public string Icon { get; set; }  = String.Empty;

        [Required]
        [JsonPropertyName("label")]
        public string Label { get; set; } = String.Empty;

        [Required]
        [JsonPropertyName("content_key")]
        public string ContentKey { get; set; } = String.Empty;

        [JsonPropertyName("menus")]
        public List<MenuItemDto>? Menus { get; set; }
    }

    public class MenuItemDto
    {
        [Required]
        [JsonPropertyName("Id")]
        public int Id { get; set; }

        [Required]
        [JsonPropertyName("serial")]
        public int Serial { get; set; }

        [Required]
        [JsonPropertyName("label")]
        public string Label { get; set; } = String.Empty;

        [Required]
        [JsonPropertyName("icon")]
        public string Icon { get; set; } = String.Empty;

        [Required]
        [JsonPropertyName("content_key")]
        public string ContentKey { get; set; } = String.Empty;

        [Required]
        [JsonPropertyName("router_link")]
        public string RouterLink { get; set; } = String.Empty;

        [Required]
        [JsonPropertyName("is_menu")]
        public bool IsMenu { get; set; }

        [Required]
        [JsonPropertyName("is_read")]
        public bool IsRead { get; set; }

        [Required]
        [JsonPropertyName("is_write")]
        public bool IsWrite { get; set; }

        [Required]
        [JsonPropertyName("is_delete")]
        public bool isDelete { get; set; }

        [Required]
        [JsonPropertyName("is_print")]
        public bool isPrint { get; set; }

        /// Row visibility for this feature: "own", "branch" or "all" (see EDataScope).
        [JsonPropertyName("data_scope")]
        public string DataScope { get; set; } = "all";

        /// Id of the folder this item sits in (0 = top level of its group). Folders are menu rows without a route; the sidebar nests children under them.
        [JsonPropertyName("parent_id")]
        public int ParentId { get; set; }
    }
}
