using ProBix.Entity.Product;

namespace ProBix.Model.Product.Dto
{
    public class ProductBasicInfoDto
    {
        public int Id { get; set; }
        public string? PropertyId { get; set; }

        public ReferrerType? Referrer { get; set; }
        public string? ReferrerName { get; set; }
        public string? ReferrerPhone { get; set; }

        public string? SellerName { get; set; }
        public string? SellerPhone { get; set; }

        public PurposeType Purpose { get; set; }
        public ProductType ProductType { get; set; }

        public int PropertyTypeId { get; set; }
        public string? PropertyTypeName { get; set; }

        public int CityId { get; set; }
        public string? CityName { get; set; }

        public int AreaId { get; set; }
        public string? AreaName { get; set; }

        public int ZoneId { get; set; }
        public string? ZoneName { get; set; }

        public string Road { get; set; } = string.Empty;
        public string HouseNo { get; set; } = string.Empty;

        public string? Size { get; set; }
        public string? AskingPrice { get; set; }
        public string? ServiceCharge { get; set; }

        public int? MeasurementUnitId { get; set; }
        public string? MeasurementUnitName { get; set; }

        public string? LandSize { get; set; }
        public int? landMouUnitId { get; set; }

        public string? Facing { get; set; }
        public string? RoadSize { get; set; }

        public string? BedRoom { get; set; }
        public string? BathRoom { get; set; }
        public bool? ServantRoom { get; set; }
        public bool? ServantBath { get; set; }
        public string? Balcony { get; set; }
        public string? Parking { get; set; }
        public bool? TitasGas { get; set; }
        public string? NoOfElevator { get; set; }
        public bool? ElectricityBackup { get; set; }

        public string? BuildingStoried { get; set; }
        public string? UnitPerFloor { get; set; }
        public string? AvailableFloor { get; set; }
        public string? AvailableUnit { get; set; }
        public OwnershipType? OwnershipType { get; set; }

        public int? DeveloperId { get; set; }
        public string? DeveloperName { get; set; }
        public string? HandoverYear { get; set; }

        public ConstructionStatus? ConstructionStatus { get; set; }
        public bool? IsOccupied { get; set; }

        public RegistrationStatus? RegistrationStatus { get; set; }
        public string? Remarks { get; set; }

        public int DcId { get; set; }
        public string? DcName { get; set; }

        public int? BranchId { get; set; }
        public string? BranchName { get; set; }

        public long CreatedAt { get; set; }

        public ProductOnboardActivity? lastStatus { get; set; }
        public ICollection<ProductOnboardActivity>? Activities  { get; set; }
    }
}
