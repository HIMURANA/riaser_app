using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProBix.Entity.Master
{
    [Table("lead_source")]
    [Index(nameof(Name), IsUnique = true)]
    public class LeadSource: BaseEntity
    {
            [Required]
            [Column("name")]
            [MaxLength(500)]
            public string Name { get; set; } = string.Empty;

            [Column("serial_no")]
            public int SerialNo { get; set; }   
    }
}
