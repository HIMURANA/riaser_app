using ProBix.Entity.Master;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProBix.Entity.Auth
{
    [Table("user_roles")]
    public class UserRole
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [Column("user_id")]
        public int UserId { get; set; }

        public virtual User? User { get; set; }

        [Required]
        [Column("role_id")]
        public int RoleId { get; set; }

        public virtual Role? Role { get; set; }

        [Column("branch_id")]
        public int? BranchId { get; set; }

        public virtual Branch? Branch { get; set; }

        [Required]
        [Column("assign_by")]
        public int AssignBy { get; set; }

        [Required]
        [Column("assign_at")]
        public long AssignAt { get; set; }

        [Column("updated_by")]
        public int? UpdatedBy { get; set; }

        [Column("updated_at")]
        public long? UpdatedAt { get; set; }
    }
}
