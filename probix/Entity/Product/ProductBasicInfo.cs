using ProBix.Entity.Auth;
using ProBix.Entity.Master;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProBix.Entity.Product
{
    [Table("product_basic_info")]
    public class ProductBasicInfo : BaseEntity
    {

        [Column("property_id")]
        public string? PropertyId { get; set; }

        [Column("title")]
        public string? Title { get; set; }

        [Column("referrer")]
        public ReferrerType? Referrer { get; set; }

        [Column("referrer_name")]
        [Length(3, 500)]
        public string? ReferrerName { get; set; }

        [Column("referrer_phone")]
        [Length(11, 50)]
        public string? ReferrerPhone { get; set; }

        [Column("seller_name")]
        [Length(3, 500)]
        public string? SellerName { get; set; }

        [Column("seller_phone")]
        [Length(11, 50)]
        public string? SellerPhone { get; set; }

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
        [Column("zone_id")]
        public int ZoneId { get; set; }

        public virtual Zone? Zone { get; set; }

        [Required]
        [Column("road")]
        [Length(2, 500)]
        public string Road { get; set; } = string.Empty;

        [Required]
        [Column("house_no")]
        [Length(1, 50)]
        public string HouseNo { get; set; } = string.Empty;

        [Column("asking_price")]
        public string? AskingPrice { get; set; }

        [Column("service_charge")]
        public string? ServiceCharge { get; set; }

        [Column("ownership_type")]
        public OwnershipType? OwnershipType { get; set; }

        [Column("size")]
        public string? Size { get; set; }

        [Column("measurement_unit_id")]
        public int? MeasurementUnitId { get; set; }
        public virtual MeasurementUnit? MeasurementUnit { get; set; }

        [Column("land_size")]
        public string LandSize { get; set; } = string.Empty;

        [Column("land_mou_unit_id")]
        public int landMouUnitId { get; set; }

        [Required]
        [Column("facing")]
        [MaxLength(500)]
        public string Facing { get; set; } = string.Empty;

        [Column("road_size")]
        public string? RoadSize { get; set; }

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

        [Column("no_of_elevator")]
        public string? NoOfElevator { get; set; }

        [Column("electricity_backup")]
        public bool? ElectricityBackup { get; set; }

        [Column("building_storied")]
        [MaxLength(50)]
        public string? BuildingStoried { get; set; }

        [Column("available_floor")]
        [MaxLength(50)]
        public string? AvailableFloor { get; set; }

        [Column("available_unit")]
        [MaxLength(50)]
        public string? AvailableUnit { get; set; }

        [Column("handover_year")]
        [MaxLength(100)]
        public string? HandoverYear { get; set; }

        [Column("unit_per_floor")]
        public string? UnitPerFloor { get; set; }

        [Column("construction_status")]
        public ConstructionStatus? ConstructionStatus { get; set; }

        [ForeignKey("DeveloperCompany")]
        [Column("developer_id")]
        public int? DeveloperId { get; set; }

        public virtual DeveloperCompany? DeveloperCompany { get; set; }

        [Column("is_occupied")]
        public bool? IsOccupied { get; set; }

        [Column("registration_status")]
        public RegistrationStatus? RegistrationStatus { get; set; }

        [Column("time_of_rent")]
        public long? TimeOfRent { get; set; }

        [Required]
        [Column("dc_id")]
        public int DcId { get; set; }

        public virtual User? Dc { get; set; }

        //[Required]
        [Column("product_person_id")]
        public int? ProductPersonId { get; set; }

        public virtual User? ProductPerson { get; set; }

        [Required]
        [Column("branch_id")]
        public int BranchId { get; set; }

        public virtual Branch? Branch { get; set; }

        [Required]
        [Column("role_id")]
        public int RoleId { get; set; }

        public virtual Role? Role { get; set; }

        [Column("remarks")]
        public string? Remarks { get; set; }

        /// Seller-facing description shown on the public website. Remarks stay internal and are never exposed.
        [Column("public_description", TypeName = "nvarchar(max)")]
        public string? PublicDescription { get; set; }

        /// Why the data collector confirmed this is a different product although the seller/referrer phone is already on other listings.
        [Column("duplicate_phone_note")]
        [MaxLength(500)]
        public string? DuplicatePhoneNote { get; set; }

        /// Comma separated ids of the listings that shared the phone when the data collector confirmed.
        [Column("duplicate_phone_of")]
        [MaxLength(300)]
        public string? DuplicatePhoneOf { get; set; }

        public virtual ICollection<ProductOnboardActivity>? ProductOnboardActivities { get; set; }
    }

    public enum PurposeType
    {
        Sell = 1,
        Rent = 2,
        Land = 3,
    }

    public enum ProductType
    {
        Primary = 1,
        Secondary = 2
    }

    public enum ReferrerType
    {
        Guard = 1,
        Caretaker = 2,
        Manager = 3,
        Agent = 4,
        Other = 5,
        Company = 6,
    }

    public enum ConstructionStatus
    {
        UnderConstruction = 1,
        Used = 2,
        BrandNew = 3,
    }

    public enum RegistrationStatus
    {
        Registered = 1,
        Unregistered = 2,
        Mutation = 3,
        RajukApproval = 4,
    }

    public enum OwnershipType
    {
        LandOwner = 1,
        FlatOwner = 2,
        Developer = 3,
        OwnerByAgreement = 4,
    }
}
