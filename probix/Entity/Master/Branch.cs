using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProBix.Entity.Master
{
    [Table("branches")]
    public class Branch : BaseEntity
    {
        [Required]
        [Column("name", TypeName = "nvarchar(500)")]
        [MaxLength(500)]
        public string? Name { get; set; }

        [Required]
        [Column("address", TypeName = "nvarchar(1000)")]
        [MaxLength(1000)]
        public string? Address { get; set; }
    }
}
