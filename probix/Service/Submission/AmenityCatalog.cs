using ProBix.Entity.Product;

namespace ProBix.Service.Submission
{
    public record AmenityDef(string Key, string Group, string LabelEn, string LabelBn);

    /// The amenity vocabulary of the public Add Property form. The public site never hardcodes it — it reads this list
    /// from GET api/public/property-submissions/options — and conversion maps each key onto the staff-side
    /// ProductFeature / ProductBasicInfo flags, so a seller's ticks pre-fill the amenities step instead of being retyped.
    public static class AmenityCatalog
    {
        public static readonly IReadOnlyList<AmenityDef> All = new List<AmenityDef>
        {
            // Building
            new("lift", "building", "Lift / Elevator", "লিফট"),
            new("service_lift", "building", "Service lift", "সার্ভিস লিফট"),
            new("lobby", "building", "Lobby", "লবি"),
            new("terrace", "building", "Terrace", "টেরেস"),
            new("planter", "building", "Planter / balcony garden", "প্ল্যান্টার"),
            new("central_ac", "building", "Central air conditioning", "সেন্ট্রাল এসি"),
            new("double_glazed", "building", "Double glazed windows", "ডাবল গ্লাস জানালা"),
            new("furnished", "building", "Furnished", "আসবাবসহ"),
            new("intercom", "building", "Intercom", "ইন্টারকম"),
            new("storage", "building", "Storage area", "স্টোরেজ"),
            new("community_space", "building", "Community space", "কমিউনিটি স্পেস"),
            new("prayer_room", "building", "Prayer room", "নামাজের ঘর"),
            new("helpdesk", "building", "24-hour help desk", "২৪ ঘণ্টা হেল্পডেস্ক"),
            // Security
            new("cctv", "security", "CCTV", "সিসিটিভি"),
            new("guard", "security", "Security guard", "নিরাপত্তা প্রহরী"),
            new("visitor_log", "security", "Visitor log", "ভিজিটর লগ"),
            new("fire_alarm", "security", "Fire alarm", "ফায়ার অ্যালার্ম"),
            new("fire_exit", "security", "Fire exit", "ফায়ার এক্সিট"),
            new("fire_extinguisher", "security", "Fire extinguisher", "ফায়ার এক্সটিঙ্গুইশার"),
            new("sprinkler", "security", "Sprinkler", "স্প্রিঙ্কলার"),
            new("fire_hose", "security", "Fire hose", "ফায়ার হোস"),
            // Utilities
            new("generator", "utilities", "Generator / power backup", "জেনারেটর / পাওয়ার ব্যাকআপ"),
            new("gas", "utilities", "Titas gas connection", "তিতাস গ্যাস"),
            new("maintenance", "utilities", "Maintenance staff", "মেইনটেন্যান্স স্টাফ"),
            new("cleaning", "utilities", "Cleaning service", "ক্লিনিং সার্ভিস"),
            new("laundry", "utilities", "Laundry", "লন্ড্রি"),
            new("canteen", "utilities", "Canteen", "ক্যান্টিন"),
            // Parking
            new("car_parking", "parking", "Car parking", "গাড়ি পার্কিং"),
            // Lifestyle
            new("gym", "lifestyle", "Gym", "জিম"),
            new("swimming_pool", "lifestyle", "Swimming pool", "সুইমিং পুল"),
            new("garden", "lifestyle", "Lawn / garden", "লন / বাগান"),
            new("sports", "lifestyle", "Sports area", "খেলার জায়গা"),
            new("steam_room", "lifestyle", "Steam room", "স্টিম রুম"),
            new("jacuzzi", "lifestyle", "Jacuzzi", "জাকুজি"),
            new("bbq", "lifestyle", "Barbecue area", "বারবিকিউ এরিয়া"),
            new("daycare", "lifestyle", "Day care", "ডে কেয়ার"),
            new("first_aid", "lifestyle", "First aid / medical", "ফার্স্ট এইড"),
            new("atm", "lifestyle", "ATM", "এটিএম"),
            new("pet_friendly", "lifestyle", "Pet friendly", "পোষা প্রাণী অনুমোদিত"),
            // Accessibility (no staff-side flag yet: kept on the submission and shown to staff)
            new("wheelchair_ramp", "accessibility", "Wheelchair ramp", "হুইলচেয়ার র‍্যাম্প"),
            new("step_free_entry", "accessibility", "Step-free entry", "সিঁড়িবিহীন প্রবেশ"),
        };

        private static readonly HashSet<string> Keys = All.Select(a => a.Key).ToHashSet();

        /// Drops unknown keys, de-duplicates and caps the list, so the stored JSON can never carry arbitrary text.
        public static List<string> Sanitize(IEnumerable<string>? keys)
            => (keys ?? Array.Empty<string>())
                .Select(k => (k ?? "").Trim().ToLowerInvariant())
                .Where(Keys.Contains)
                .Distinct()
                .Take(60)
                .ToList();

        /// Sets the staff-side flag(s) for each key. Returns the basic-info overrides some keys imply.
        public static (bool? TitasGas, bool? ElectricityBackup, bool Parking) Apply(ProductFeature f, IEnumerable<string> keys)
        {
            bool? gas = null, backup = null;
            var parking = false;
            foreach (var k in keys)
            {
                switch (k)
                {
                    case "lift": f.ElevatorInBuilding = true; break;
                    case "service_lift": f.ServiceElevator = true; break;
                    case "lobby": f.LobbyInBuilding = true; break;
                    case "terrace": f.Terrace = true; break;
                    case "planter": f.Planter = true; break;
                    case "central_ac": f.CentralAirCon = true; break;
                    case "double_glazed": f.DoubleGiazedWindows = true; break;
                    case "furnished": f.Furnished = true; break;
                    case "intercom": f.Intercom = true; break;
                    case "storage": f.StorageArea = true; break;
                    case "community_space": f.CommunitySpace = true; break;
                    case "prayer_room": f.PrayerRoom = true; break;
                    case "helpdesk": f.TwentyFourHoursHelpDesk = true; break;
                    case "cctv": f.CctvSecurity = true; break;
                    case "guard": f.Guard = true; break;
                    case "visitor_log": f.VisitorLog = true; break;
                    case "fire_alarm": f.FireAlarm = true; break;
                    case "fire_exit": f.FireExit = true; break;
                    case "fire_extinguisher": f.FireExtenguisher = true; break;
                    case "sprinkler": f.Sprinkler = true; break;
                    case "fire_hose": f.FireHose = true; break;
                    case "generator": f.ElectricityBackup = true; backup = true; break;
                    case "gas": gas = true; break;
                    case "maintenance": f.MaintenanceStaff = true; break;
                    case "cleaning": f.CleaningServices = true; break;
                    case "laundry": f.Laundry = true; break;
                    case "canteen": f.Canteen = true; break;
                    case "car_parking": parking = true; break;
                    case "gym": f.Gym = true; break;
                    case "swimming_pool": f.SwimmingPool = true; break;
                    case "garden": f.LawnOrGarden = true; break;
                    case "sports": f.SportsArea = true; break;
                    case "steam_room": f.SteamRoom = true; break;
                    case "jacuzzi": f.Jacuzzi = true; break;
                    case "bbq": f.BarbequeArea = true; break;
                    case "daycare": f.DayCareCenter = true; break;
                    case "first_aid": f.FirstAidMedicalCenter = true; break;
                    case "atm": f.AtmFacilities = true; break;
                    case "pet_friendly": f.PetPolicy = true; break;
                }
            }
            return (gas, backup, parking);
        }
    }
}
