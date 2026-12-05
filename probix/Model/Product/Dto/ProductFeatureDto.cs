namespace ProBix.Model.Product.Dto
{
    public class ProductFeatureDto
    {
        public int Id { get; set; }

        public int PropertyId { get; set; }

        public bool Terrace { get; set; }
        public bool Planter { get; set; }
        public bool LobbyInBuilding { get; set; }
        public bool DoubleGiazedWindows { get; set; }
        public bool CentralAirCon { get; set; }
        public bool ElectricityBackup { get; set; }

        public int Flooring { get; set; }

        public bool ElevatorInBuilding { get; set; }
        public int NoOfElevator { get; set; }
        public bool ServiceElevator { get; set; }
        public bool Furnished { get; set; }
        public bool TwentyFourHoursHelpDesk { get; set; }
        public bool PrayerRoom { get; set; }
        public string OtherRooms { get; set; } = string.Empty;
        public bool WaitingArea { get; set; }
        public bool StorageArea { get; set; }
        public bool CommunitySpace { get; set; }
        public bool BusinessCenter { get; set; }
        public bool ConferenceRoom { get; set; }
        public bool Intercom { get; set; }
        public bool AtmFacilities { get; set; }
        public string OtherFacilities { get; set; } = string.Empty;
        public bool BarbequeArea { get; set; }
        public bool DayCareCenter { get; set; }
        public bool FirstAidMedicalCenter { get; set; }
        public bool Gym { get; set; }
        public bool LawnOrGarden { get; set; }
        public bool SwimmingPool { get; set; }
        public bool SteamRoom { get; set; }
        public bool Jacuzzi { get; set; }
        public bool SportsArea { get; set; }

        public string NearbySchools { get; set; } = string.Empty;
        public string NearbyHospitals { get; set; } = string.Empty;
        public string NearbyShoppingMall { get; set; } = string.Empty;
        public int AirportDistance { get; set; }
        public string NearbyPublicTransport { get; set; } = string.Empty;
        public string OtherNearbyPlaces { get; set; } = string.Empty;

        public bool PetPolicy { get; set; }
        public bool MaintenanceStaff { get; set; }
        public bool Canteen { get; set; }
        public bool Laundry { get; set; }
        public bool CleaningServices { get; set; }
        public bool Interior { get; set; }
        public bool CctvSecurity { get; set; }
        public bool FireExit { get; set; }
        public bool FireExtenguisher { get; set; }
        public bool FireHose { get; set; }
        public bool Sprinkler { get; set; }
        public bool Guard { get; set; }
        public bool VisitorLog { get; set; }
        public bool FireAlarm { get; set; }
    }
}
