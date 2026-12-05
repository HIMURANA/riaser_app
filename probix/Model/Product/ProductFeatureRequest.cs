using ProBix.Entity.Product;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProBix.Model.Product
{
    public class ProductFeatureRequest
    {

        [Required]
        [JsonPropertyName("property_id")]
        public int PropertyId { get; set; }

        [JsonPropertyName("terrace")]
        public bool Terrace { get; set; }

        [JsonPropertyName("planter")]
        public bool Planter { get; set; }

        [JsonPropertyName("lobby_in_building")]
        public bool LobbyInBuilding { get; set; }

        [JsonPropertyName("double_giazed_windows")]
        public bool DoubleGiazedWindows { get; set; }

        [JsonPropertyName("central_air_con")]
        public bool CentralAirCon { get; set; }

        [JsonPropertyName("electricity_backup")]
        public bool ElectricityBackup { get; set; } = true;

        [Required]
        [JsonPropertyName("flooring")]
        public Flooring Flooring { get; set; }

        [JsonPropertyName("elevator_in_building")]
        public bool ElevatorInBuilding { get; set; } = true;

        [JsonPropertyName("no_of_elevator")]
        public int NoOfElevator { get; set; }

        [JsonPropertyName("service_elevator")]
        public bool ServiceElevator { get; set; }

        [JsonPropertyName("furnished")]
        public bool Furnished { get; set; }

        [JsonPropertyName("twenty_four_hour_help_desk")]
        public bool TwentyFourHoursHelpDesk { get; set; }

        [JsonPropertyName("prayer_room")]
        public bool PrayerRoom { get; set; }

        [JsonPropertyName("other_rooms")]
        public string OtherRooms { get; set; } = string.Empty;

        [JsonPropertyName("waiting_area")]
        public bool WaitingArea { get; set; }

        [JsonPropertyName("storage_area")]
        public bool StorageArea { get; set; }

        [JsonPropertyName("community_space")]
        public bool CommunitySpace { get; set; }

        [JsonPropertyName("business_center")]
        public bool BusinessCenter { get; set; }

        [JsonPropertyName("conference_room")]
        public bool ConferenceRoom { get; set; }

        [JsonPropertyName("intercom")]
        public bool Intercom { get; set; }

        [JsonPropertyName("atm_facilities")]
        public bool AtmFacilities { get; set; }

        [JsonPropertyName("other_facilities")]
        public string OtherFacilities { get; set; } = string.Empty;

        [JsonPropertyName("barbeque_area")]
        public bool BarbequeArea { get; set; }

        [JsonPropertyName("day_care_center")]
        public bool DayCareCenter { get; set; }

        [JsonPropertyName("first_aid_medical_center")]
        public bool FirstAidMedicalCenter { get; set; }

        [JsonPropertyName("gym")]
        public bool Gym { get; set; }

        [JsonPropertyName("lawn_or_garden")]
        public bool LawnOrGarden { get; set; }

        [JsonPropertyName("swimming_pool")]
        public bool SwimmingPool { get; set; }

        [JsonPropertyName("steam_room")]
        public bool SteamRoom { get; set; }

        [JsonPropertyName("jacuzzi")]
        public bool Jacuzzi { get; set; }

        [JsonPropertyName("sports_area")]
        public bool SportsArea { get; set; }

        [JsonPropertyName("nearby_schools")]
        public string NearbySchools { get; set; } = string.Empty;

        [JsonPropertyName("nearby_hospitals")]
        public string NearbyHospitals { get; set; } = string.Empty;

        [JsonPropertyName("nearby_shopping_mall")]
        public string NearbyShoppingMall { get; set; } = string.Empty;

        [JsonPropertyName("airport_distance")]
        public decimal AirportDistance { get; set; }

        [JsonPropertyName("nearby_public_transport")]
        public string NearbyPublicTransport { get; set; } = string.Empty;

        [JsonPropertyName("other_nearby_places")]
        public string OtherNearbyPlaces { get; set; } = string.Empty;

        [JsonPropertyName("pet_policy")]
        public bool PetPolicy { get; set; }

        [JsonPropertyName("maintenance_staff")]
        public bool MaintenanceStaff { get; set; }

        [JsonPropertyName("canteen")]
        public bool Canteen { get; set; }

        [JsonPropertyName("laundry")]
        public bool Laundry { get; set; }

        [JsonPropertyName("cleaning_services")]
        public bool CleaningServices { get; set; } = true;

        [JsonPropertyName("interior")]
        public bool Interior { get; set; }

        [JsonPropertyName("cctv_security")]
        public bool CctvSecurity { get; set; } = true;

        [JsonPropertyName("fire_exit")]
        public bool FireExit { get; set; } = true;

        [JsonPropertyName("fire_extenguisher")]
        public bool FireExtenguisher { get; set; } = true;

        [JsonPropertyName("fire_hose")]
        public bool FireHose { get; set; }

        [JsonPropertyName("sprinkler")]
        public bool Sprinkler { get; set; }

        [JsonPropertyName("guard")]
        public bool Guard { get; set; } = true;

        [JsonPropertyName("visitor_log")]
        public bool VisitorLog { get; set; }

        [JsonPropertyName("fire_alarm")]
        public bool FireAlarm { get; set; }
    }
}
