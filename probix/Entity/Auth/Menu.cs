using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel;

namespace ProBix.Entity.Auth
{
    [Table("menus")]
    [Index(nameof(Name), IsUnique = true)]
    [Index(nameof(ContentKey), IsUnique = true)]
    public class Menu : BaseEntity
    {
        [Required]
        [Column("name")]
        [MaxLength(200)]
        public string? Name { get; set; }

        [Required]
        [Column("serial_no")]
        public int SerialNo { get; set; }

        [Column("icon")]
        public string? Icon { get; set; } = string.Empty;

        [Required]
        [Column("content_key")]
        [MaxLength(200)]
        public string? ContentKey { get; set; }

        [DefaultValue(true)]
        [Column("is_menu")]
        public bool IsMenu { get; set; }

        [Column("route")]
        [MaxLength(200)]
        public string? Route { get; set; }

        [Column("is_parent")]
        [DefaultValue(true)]
        public bool IsParent { get; set; }

        [Column("parent_id")]
        public int ParentId { get; set; }

        [ForeignKey("MenuGroup")]
        [Column("group_id")]
        public int GroupId { get; set; }
        public virtual MenuGroup? MenuGroup { get; set; }

        public virtual ICollection<MenuPermission>? Permissions { get; set; }
    }

    [Table("menu_group")]
    [Index(nameof(Name), IsUnique = true)]
    [Index(nameof(ContentKey), IsUnique = true)]
    public class MenuGroup : BaseEntity
    {
        [Required]
        [Column("name")]
        [MaxLength(200)]
        public string? Name { get; set; }

        [Required]
        [Column("serial_no")]
        public int SerialNo { get; set; }

        [Column("icon")]
        public string? Icon { get; set; } = string.Empty;

        [Required]
        [Column("content_key")]
        [MaxLength(200)]
        public string? ContentKey { get; set; }

        public virtual ICollection<Menu>? Menus { get; set; }
    }

    [Table("menu_permission")]
    public class MenuPermission
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [Column("name")]
        [MaxLength(500)]
        public string? Name { get; set; }

        [Column("is_read")]
        [DefaultValue(true)]
        public bool IsRead { get; set; }

        [Column("is_write")]
        [DefaultValue(false)]
        public bool IsWrite { get; set; }

        [Column("is_delete")]
        [DefaultValue(false)]
        public bool IsDelete { get; set; }

        [Column("is_print")]
        [DefaultValue(false)]
        public bool IsPrint { get; set; }

        /// Which records of this screen/feature the role sees: only its own, its branch, or all.
        /// Set per role in the Role Permission screen; features that have no per-record visibility ignore it.
        [Column("data_scope")]
        public EDataScope DataScope { get; set; } = EDataScope.All;

        [Column("role_id")]
        public int RoleId { get; set; }

        public Role? Role { get; set; }

        [Column("menu_id")]
        public int MenuId { get; set; }

        public Menu? Menu { get; set; }

        [Column("updated_by")]
        public int? UpdatedBy { get; set; }

        [Column("updated_at")]
        public long? UpdatedAt { get; set; }
    }
}
