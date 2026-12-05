using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProBix.Entity.Master
{
    [Table("developer_company")]
    [Index(nameof(Name), IsUnique = true)]
    public class DeveloperCompany : BaseEntity
    {
        [Required]
        [Column("name")]
        [MaxLength(500)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [Column("name_bn")]
        public string NameBn { get; set; } = string.Empty;

        [Column("serial_no")]
        public int SerialNo { get; set; }
    }
}
