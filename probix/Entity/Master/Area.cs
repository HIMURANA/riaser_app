using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProBix.Entity.Master
{
    [Table("areas")]
    [Index(nameof(ContentKey), IsUnique = true)]
    public class Area : BaseEntity
    {
        [Required]
        [Column("name")]
        [MaxLength(255)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [Column("name_bn")]
        [MaxLength(255)]
        public string NameBn { get; set; } = string.Empty;

        [Required]
        [Column("content_key")]
        [MaxLength(200)]
        public string? ContentKey { get; set; }

        [Column("serial_no")]
        public int SerialNo { get; set; }

        [Column("image_url")]
        [MaxLength(500)]
        public string? ImageUrl { get; set; }

        [Required]
        [Column("city_id")]
        public int CityId { get; set; }
    }
}
