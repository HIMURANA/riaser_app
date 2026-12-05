using ProBix.Entity.Auth;
using ProBix.Entity.Master;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProBix.Entity.Product
{
    [Table("product_feature")]
    public class ProductFeature : BaseEntity
    {
        [Required]
        [Column("property_id")]
        public int PropertyId { get; set; }

        [ForeignKey("PropertyId")]
        public virtual ProductBasicInfo? Product { get; set; }

        [Required]
        [Column("terrace")]
        [DefaultValue(false)]
        public bool Terrace { get; set; }

        [Required]
        [Column("planter")]
        [DefaultValue(false)]
        public bool Planter { get; set; }

        [Required]
        [Column("lobby_in_building")]
        [DefaultValue(false)]
        public bool LobbyInBuilding { get; set; }

        [Required]
        [Column("double_giazed_windows")]
        [DefaultValue(false)]
        public bool DoubleGiazedWindows { get; set; }

        [Required]
        [Column("central_air_con")]
        [DefaultValue(false)]
        public bool CentralAirCon { get; set; }

        [Required]
        [Column("electricity_backup")]
        [DefaultValue(true)]
        public bool ElectricityBackup { get; set; }

        [Required]
        [Column("flooring")]
        public Flooring Flooring { get; set; }

        [Required]
        [Column("elevator_in_building")]
        [DefaultValue(true)]
        public bool ElevatorInBuilding { get; set; }

        [Required]
        [Column("no_of_elevator")]
        [MaxLength(50)]
        public int NoOfElevator { get; set; }

        [Required]
        [Column("service_elevator")]
        [DefaultValue(false)]
        public bool ServiceElevator { get; set; }

        [Required]
        [Column("furnished")]
        [DefaultValue(false)]
        public bool Furnished { get; set; }

        [Required]
        [Column("twenty_four_hour_help_desk")]
        [DefaultValue(true)]
        public bool TwentyFourHoursHelpDesk { get; set; }

        [Column("prayer_room")]
        [DefaultValue(false)]
        public bool PrayerRoom { get; set; } = false;

        [Column("other_rooms")]
        [MaxLength(500)]
        public string OtherRooms { get; set; } = string.Empty;

        [Required]
        [Column("waiting_area")]
        [DefaultValue(false)]
        public bool WaitingArea { get; set; }

        [Required]
        [Column("storage_area")]
        [DefaultValue(false)]
        public bool StorageArea { get; set; }

        [Required]
        [Column("community_space")]
        [DefaultValue(false)]
        public bool CommunitySpace { get; set; }

        [Required]
        [Column("business_center")]
        [DefaultValue(false)]
        public bool BusinessCenter { get; set; }

        [Required]
        [Column("conference_room")]
        [DefaultValue(false)]
        public bool ConferenceRoom { get; set; }

        [Required]
        [Column("intercom")]
        [DefaultValue(true)]
        public bool Intercom { get; set; }

        [Required]
        [Column("atm_facilities")]
        [DefaultValue(false)]
        public bool AtmFacilities { get; set; }

        [Column("other_facilities")]
        public string OtherFacilities { get; set; } = string.Empty;

        [Required]
        [Column("barbeque_area")]
        [DefaultValue(false)]
        public bool BarbequeArea { get; set; }

        [Required]
        [Column("day_care_center")]
        [DefaultValue(false)]
        public bool DayCareCenter { get; set; }

        [Required]
        [Column("first_aid_medical_center")]
        [DefaultValue(false)]
        public bool FirstAidMedicalCenter { get; set; }

        [Required]
        [Column("gym")]
        [DefaultValue(false)]
        public bool Gym { get; set; }

        [Required]
        [Column("lawn_or_garden")]
        [DefaultValue(false)]
        public bool LawnOrGarden { get; set; }

        [Required]
        [Column("swimming_pool")]
        [DefaultValue(false)]
        public bool SwimmingPool { get; set; }

        [Required]
        [Column("steam_room")]
        [DefaultValue(false)]
        public bool SteamRoom { get; set; }

        [Required]
        [Column("jacuzzi")]
        [DefaultValue(false)] 
        public bool Jacuzzi { get; set; }

        [Required]
        [Column("sports_area")]
        [DefaultValue(false)]
        public bool SportsArea { get; set; }

        [Column("nearby_schools")]
        public string NearbySchools { get; set; } = string.Empty;

        [Column("nearby_hospitals")]
        public string NearbyHospitals { get; set; } = string.Empty ;

        [Column("nearby_shopping_mall")]
        public string NearbyShoppingMall { get; set; } = string.Empty;

        [Column("airport_distance")]
        [MaxLength(50)]
        public decimal AirportDistance { get; set; }

        [Column("nearby_public_transport")]
        public string NearbyPublicTransport { get; set; } = string.Empty;

        [Column("other_nearby_places")]
        public string OtherNearbyPlaces { get; set; } = string.Empty;

        [Required]
        [Column("pet_policy")]
        [DefaultValue(false)]
        public bool PetPolicy { get; set; }

        [Required]
        [Column("maintenance_staff")]
        [DefaultValue(false) ]
        public bool MaintenanceStaff { get; set; }

        [Required]
        [Column("canteen")]
        [DefaultValue(false)]
        public bool Canteen { get; set; }

        [Required]
        [Column("laundry")]
        [DefaultValue(false)]
        public bool Laundry { get; set; }

        [Required]
        [Column("cleaning_services")]
        [DefaultValue(true)]
        public bool CleaningServices { get; set; }

        [Required]
        [Column("interior")]
        [DefaultValue(false)]
        public bool Interior { get; set; }

        [Required]
        [Column("cctv_security")]
        [DefaultValue(true)]
        public bool CctvSecurity { get; set; }

        [Required]
        [Column("fire_exit")]
        [DefaultValue(true)]
        public bool FireExit { get; set; }

        [Required]
        [Column("fire_extenguisher")]
        [DefaultValue(true)]
        public bool FireExtenguisher { get; set; }

        [Required]
        [Column("fire_hose")] 
        [DefaultValue(false)]
        public bool FireHose { get; set; }

        [Required]
        [Column("sprinkler")]
        [DefaultValue(false)]
        public bool Sprinkler { get; set; }

        [Required]
        [Column("guard")]
        [DefaultValue(true)]
        public bool Guard { get; set; }

        [Required]
        [Column("visitor_log")]
        [DefaultValue(false)]
        public bool VisitorLog { get; set; }

        [Required]
        [Column("fire_alarm")]
        [DefaultValue(false)]
        public bool FireAlarm { get; set; }
    }

    public enum Flooring
    {
        Tiles = 1,
        Marble = 2,
        Wooden = 3,
        Chip = 4,
        Cement = 5,
        Other = 6
    }
}
