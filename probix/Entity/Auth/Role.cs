using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel;
using ProBix.Entity.Master;

namespace ProBix.Entity.Auth
{
    [Table("roles")]
    public class Role : BaseEntity
    {
        [Required]
        [Column("name", TypeName = "nvarchar(500)")]
        [MaxLength(500)]
        public string? Name { get; set; }

        [Required]
        [Column("access_level")]
        public int AccessLevel { get; set; }

        [Column("department_id")]
        public int? DepartmentId { get; set; }

        public virtual Department? Department { get; set; }

        public virtual ICollection<MenuPermission>? Permissions { get; set; }
    }
}
