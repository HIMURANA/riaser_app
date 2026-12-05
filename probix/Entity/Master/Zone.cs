using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProBix.Entity.Master
{
    [Table("zones")]
    public class Zone : BaseEntity
    {
        [Required]
        [Column("name")]
        [MaxLength(255)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [Column("name_bn")]
        [MaxLength(255)]
        public string NameBn { get; set; } = string.Empty;

        [Column("serial_no")]
        public int SerialNo { get; set; }

        [Column("image_url")]
        [MaxLength(500)]
        public string? ImageUrl { get; set; }

        [Required]
        [Column("area_id")]
        public int AreaId { get; set; }
    }
}
