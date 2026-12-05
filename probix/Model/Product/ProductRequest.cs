using Microsoft.AspNetCore.Http.HttpResults;
using ProBix.Entity.Product;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Model.Product
{
    using System.ComponentModel.DataAnnotations;
    using System.Text.Json.Serialization;
    using ProBix.Entity.Product;

    public class ProductBasicInfoRequest
    {
        [JsonPropertyName("referrer")]
        public ReferrerType? Referrer { get; set; }

        [JsonPropertyName("referrer_name")]
        public string? ReferrerName { get; set; }

        [JsonPropertyName("referrer_phone")]
        public string? ReferrerPhone { get; set; }

        [JsonPropertyName("seller_name")]
        public string? SellerName { get; set; }

        [JsonPropertyName("seller_phone")]
        public string? SellerPhone { get; set; }

        [Required]
        [JsonPropertyName("purpose")]
        public PurposeType Purpose { get; set; }  // Enum (1 = Sell, 2 = Rent, 3 = Land)

        [Required]
        [JsonPropertyName("product_type")]
        public ProductType ProductType { get; set; }  // Enum (Primary, Secondary)

        [Required]
        [JsonPropertyName("property_type_id")]
        public int PropertyTypeId { get; set; }

        [Required]
        [JsonPropertyName("city_id")]
        public int CityId { get; set; }

        [Required]
        [JsonPropertyName("area_id")]
        public int AreaId { get; set; }

        [Required]
        [JsonPropertyName("zone_id")]
        public int ZoneId { get; set; }

        [Required]
        [JsonPropertyName("road")]
        public string Road { get; set; } = string.Empty;

        [Required]
        [JsonPropertyName("house_no")]
        public string HouseNo { get; set; } = string.Empty;

        [JsonPropertyName("asking_price")]
        public string? AskingPrice { get; set; }   // same as entity (string?)

        [JsonPropertyName("service_charge")]
        public string? ServiceCharge { get; set; }

        [JsonPropertyName("size")]
        public string? Size { get; set; }

        [JsonPropertyName("measurement_unit_id")]
        public int? MeasurementUnitId { get; set; }

        [JsonPropertyName("land_size")]
        public string LandSize { get; set; } = string.Empty;

        [JsonPropertyName("land_mou_unit_id")]
        public int landMouUnitId { get; set; }

        [Required]
        [JsonPropertyName("facing")]
        public string Facing { get; set; } = string.Empty;

        [JsonPropertyName("road_size")]
        public string? RoadSize { get; set; }

        [JsonPropertyName("bed_room")]
        public string? BedRoom { get; set; }

        [JsonPropertyName("bath_room")]
        public string? BathRoom { get; set; }

        [JsonPropertyName("servant_room")]
        public bool? ServantRoom { get; set; }

        [JsonPropertyName("servant_bath")]
        public bool? ServantBath { get; set; }

        [JsonPropertyName("balcony")]
        public string? Balcony { get; set; }

        [JsonPropertyName("parking")]
        public string? Parking { get; set; }

        [JsonPropertyName("titas_gas")]
        public bool? TitasGas { get; set; }

        [JsonPropertyName("no_of_elevator")]
        public string? NoOfElevator { get; set; }

        [JsonPropertyName("electricity_backup")]
        public bool? electricityBackup { get; set; }

        [JsonPropertyName("building_storied")]
        public string? BuildingStoried { get; set; }

        [JsonPropertyName("unit_per_floor")]
        public string? UnitPerFloor { get; set; }

        [JsonPropertyName("available_floor")]
        public string? AvailableFloor { get; set; }

        [JsonPropertyName("available_unit")]
        public string? AvailableUnit { get; set; }

        [JsonPropertyName("ownership_type")]
        public OwnershipType? OwnershipType { get; set; }

        [JsonPropertyName("developer_id")]
        public int? DeveloperId { get; set; }

        [JsonPropertyName("handover_year")]
        public string? HandoverYear { get; set; }

        [JsonPropertyName("construction_status")]
        public ConstructionStatus? ConstructionStatus { get; set; }

        [JsonPropertyName("is_occupied")]
        public bool? IsOccupied { get; set; }

        [JsonPropertyName("registration_status")]
        public RegistrationStatus? RegistrationStatus { get; set; }

        [JsonPropertyName("time_of_rent")]
        public long? TimeOfRent { get; set; }

        [JsonPropertyName("remarks")]
        public string? Remarks { get; set; }

        [JsonPropertyName("product_person_id")]
        public int? ProductPersonId { get; set; }

        [JsonPropertyName("public_description")]
        public string? PublicDescription { get; set; }

        /// Set when the DC form was opened from a public submission: the new property is then linked to it (see ProductController).
        [JsonPropertyName("submission_id")]
        public int? SubmissionId { get; set; }

        /// The data collector checked the listings that already use the same phone and confirms this is a different product.
        [JsonPropertyName("duplicate_phone_confirmed")]
        public bool? DuplicatePhoneConfirmed { get; set; }

        /// Why it is a different product (required with the confirmation).
        [JsonPropertyName("duplicate_phone_note")]
        public string? DuplicatePhoneNote { get; set; }
    }
}
