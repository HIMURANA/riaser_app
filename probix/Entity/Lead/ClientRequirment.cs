using ProBix.Entity.Master;
using ProBix.Entity.Product;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProBix.Entity.Lead
{
    [Table("client_requirment")]
    public class ClientRequirment : BaseEntity
    {
        [Required]
        [Column("purpose")]
        public PurposeType Purpose { get; set; }

        [Required]
        [Column("product_type")]
        public ProductType ProductType { get; set; }

        [Required]
        [Column("property_type_id")]
        public int PropertyTypeId { get; set; }

        [ForeignKey("PropertyTypeId")]
        public virtual PropertyType? PropertyType { get; set; }

        [Required]
        [Column("city_id")]
        public int CityId { get; set; }

        public virtual City? City { get; set; }

        [Required]
        [Column("area_id")]
        public int AreaId { get; set; }

        public virtual Area? Area { get; set; }

        [Required]
        [Column("zone")]
        public string? Zone { get; set; }

        [Column("min_size")]
        public string? MinSize { get; set; }

        [Column("max_size")]
        public string? MaxSize { get; set; } 

        [Column("measurement_unit_id")]
        public int? MeasurementUnitId { get; set; }
        public virtual MeasurementUnit? MeasurementUnit { get; set; }

        [Column("facing")]
        [MaxLength(500)]
        public string? Facing { get; set; }

        [Column("min_budget")]
        public string? MinBudget { get; set; }

        [Column("max_budget")]
        public string? MaxBudget { get; set; }

        [Column("bed_room")]
        public string? BedRoom { get; set; }

        [Column("bath_room")]
        public string? BathRoom { get; set; }

        [Column("balcony")]
        public string? Balcony { get; set; }

        [Column("parking")]
        public string? Parking { get; set; }

        [Column("servant_room")]
        public bool? ServantRoom { get; set; }

        [Column("servant_bath")]
        public bool? ServantBath { get; set; }

        [Column("titas_gas")]
        public bool? TitasGas { get; set; }

        [Column("construction_status")]
        public ConstructionStatus? ConstructionStatus { get; set; }

        [Column("is_bachelor")]
        public bool? IsBachelor { get; set; }

        [Column("family_member")]
        public string? FamilyMember { get; set; }

        [Column("time_of_rent")]
        public long? TimeOfRent { get; set; }
    }
}
