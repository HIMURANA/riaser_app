using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProBix.Entity.Product
{

    [Table("product_image_video")]
    public class ProductImageVideo : BaseEntity
    {
        [Required]
        [Column("property_id")]
        public int PropertyId { get; set; }

        [Required]
        [Column("media_type")]
        public FileType MediaType { get; set; }

        [Required]
        [Column("url")]
        public string Url { get; set; } = string.Empty;

        [Column("sort")]
        public int? Sort { get; set; }

    }

    public enum FileType
    {
        Image = 1,
        Video = 2,
        FloorPlan = 3,
        Thumbnail = 4,
        MouFile = 5,
    }
}
  