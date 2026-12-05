using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProBix.Entity.Product
{
    [Table("property_type")]
    public class PropertyType : BaseEntity
    {
        [Required]
        [Column("name")]
        [MaxLength(255)]
        public string Name { get; set; } = string.Empty;

        [Column("property_category")]
        public PropertyCategory PropertyCategory { get; set; }

        [Column("is_land")]
        [DefaultValue(false)]
        public bool IsLand { get; set; } = false;

        // Navigation property
        public ICollection<ProductBasicInfo>? Products { get; set; }
    }

    public enum PropertyCategory
    {
        Residential = 1,
        Commercial = 2,
    }
}
