using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProBix.Entity.Master
{
    [Table("departments")]
    public class Department : BaseEntity
    {
        [Required]
        [Column("name")]
        [MaxLength(500)]
        public string? Name { get; set; }
    }
}
