 using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProBix.Entity.Product
{
    [Table("for_sale_other_info")]
    public class ProductOthersInfo : BaseEntity
    {
        [Required]
        [Column("for_sale_property_id")]
        [MaxLength(50)]
        public int PropertyId { get; set; }

        [Required]
        [Column("others_info")]
        [MaxLength(50)]
        public string OthersInfo { get; set; }

        [Required]
        [Column("hot_offer")]
        [MaxLength(50)]
        public string HotOffer { get; set; }

        [Required]
        [Column("sticker_id")]
        [MaxLength(50)]
        public int StickerId { get; set; }

        [Required]
        [Column("available_in")]
        [MaxLength(50)]
        public string AvailableIn { get; set; }

    }
}
