using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProBix.Entity.Master
{
    [Table("measurement_units")]
    public class MeasurementUnit : BaseEntity
    {
        [Required]
        [Column("name")]
        [MaxLength(500)]
        public string? Name { get; set; }

        [Required]
        [Column("short_name")]
        [MaxLength(100)]
        public string? ShortName { get; set; }

        [Required]
        [Column("name_bn")]
        [MaxLength(500)]
        public string? NameBn { get; set; }

        [Required]
        [Column("short_name_bn")]
        [MaxLength(100)]
        public string? ShortNameBn { get; set; }

        [Column("for_Land")]
        [DefaultValue(false)]
        public bool ForLand { get; set; } = false;

        [Column("is_default")]
        [DefaultValue(false)]
        public bool IsDefault { get; set; } = false;   
    }

    [Table("m_unit_conversions")]
    public class UnitConversion : BaseEntity
    {
        [Required]
        [ForeignKey("MeasurementUnit")]
        [Column("primary_unit_id")]
        public int UnitId { get; set; }

        [Required]
        [Column("conversion_unit_id")]
        public int ConversionUnitId { get; set; }

        [Required]
        [Column("conversion_rate")]
        public decimal ConversionRate { get; set; }

        [Column("unit")]
        public virtual MeasurementUnit? MeasurementUnit { get; set; }
    }
}
