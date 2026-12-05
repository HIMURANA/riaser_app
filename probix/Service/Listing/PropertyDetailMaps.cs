using System.Globalization;
using System.Text.RegularExpressions;
using ProBix.Entity.Product;

namespace ProBix.Service.Listing
{
    /// Public property details: the maps that turn raw rows into public-safe values.
    /// NOTHING from the internal side (seller / referrer / DC / product person / branch / role / road & house number / asking price /
    /// bottom price / commission / remarks / MoU files / activities) is ever read here.
    public static class DetailAmenities
    {
        /// Every boolean flag staff can tick in the feature form. Only the TRUE ones are returned to the website.
        public static readonly (string Key, Func<ProductFeature, bool> IsOn)[] Features =
        {
            ("terrace", f => f.Terrace), ("planter", f => f.Planter), ("lobby", f => f.LobbyInBuilding), ("double_glazed", f => f.DoubleGiazedWindows),
            ("central_ac", f => f.CentralAirCon), ("generator", f => f.ElectricityBackup), ("lift", f => f.ElevatorInBuilding), ("service_lift", f => f.ServiceElevator),
            ("furnished", f => f.Furnished), ("helpdesk", f => f.TwentyFourHoursHelpDesk), ("prayer_room", f => f.PrayerRoom), ("waiting_area", f => f.WaitingArea),
            ("storage", f => f.StorageArea), ("community_space", f => f.CommunitySpace), ("business_center", f => f.BusinessCenter), ("conference_room", f => f.ConferenceRoom),
            ("intercom", f => f.Intercom), ("atm", f => f.AtmFacilities), ("bbq", f => f.BarbequeArea), ("daycare", f => f.DayCareCenter), ("first_aid", f => f.FirstAidMedicalCenter),
            ("gym", f => f.Gym), ("garden", f => f.LawnOrGarden), ("swimming_pool", f => f.SwimmingPool), ("steam_room", f => f.SteamRoom), ("jacuzzi", f => f.Jacuzzi),
            ("sports", f => f.SportsArea), ("pet_friendly", f => f.PetPolicy), ("maintenance", f => f.MaintenanceStaff), ("canteen", f => f.Canteen), ("laundry", f => f.Laundry),
            ("cleaning", f => f.CleaningServices), ("interior", f => f.Interior), ("cctv", f => f.CctvSecurity), ("fire_exit", f => f.FireExit), ("fire_extinguisher", f => f.FireExtenguisher),
            ("fire_hose", f => f.FireHose), ("sprinkler", f => f.Sprinkler), ("guard", f => f.Guard), ("visitor_log", f => f.VisitorLog), ("fire_alarm", f => f.FireAlarm),
        };

        /// The ticked amenities of one property: its feature form plus the yes/no fields on the basic form (gas, generator, servant room / bath, parking, lift).
        public static List<string> For(ProductFeature? feature, ProductBasicInfo p, decimal? parkingCount)
        {
            var keys = new List<string>();
            if (feature != null)
                foreach (var (key, isOn) in Features)
                    if (isOn(feature)) keys.Add(key);

            if (p.TitasGas == true) keys.Add("gas");
            if (p.ElectricityBackup == true) keys.Add("generator");
            if (p.ServantRoom == true) keys.Add("servant_room");
            if (p.ServantBath == true) keys.Add("servant_bath");
            if (parkingCount is > 0 || (!string.IsNullOrWhiteSpace(p.Parking) && p.Parking != "0" && !p.Parking.Equals("no", StringComparison.OrdinalIgnoreCase))) keys.Add("car_parking");
            if (feature?.NoOfElevator > 0 || int.TryParse(p.NoOfElevator, out var lifts) && lifts > 0) keys.Add("lift");
            return keys.Distinct().ToList();
        }
    }

    public static class DetailValues
    {
        public static string? Clean(string? v) => MediaValues.IsUsable(v) ? v!.Trim() : null;

        public static decimal? Number(string? s) =>
            decimal.TryParse((s ?? "").Replace(",", "").Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var d) ? d : null;

        /// "aiub university, 7 star mall; bashundhara city" -> separate items. Free text without separators stays one item.
        public static List<string> Items(string? text)
        {
            if (!MediaValues.IsUsable(text)) return new List<string>();
            return Regex.Split(text!, @"[,;\n|]+").Select(x => x.Trim()).Where(x => x.Length > 0 && MediaValues.IsUsable(x))
                .Distinct(StringComparer.OrdinalIgnoreCase).Take(12).ToList();
        }

        public static string? Key(Enum? e) => e == null ? null : Regex.Replace(e.ToString(), "(?<!^)([A-Z])", "_$1").ToLowerInvariant();

        public static string? Flooring(Flooring f) => f == 0 ? null : Key(f);

        /// Epoch milliseconds -> ISO date (rent availability); implausible values are dropped.
        public static string? Date(long? ms)
        {
            if (ms is not > 0) return null;
            try { return DateTimeOffset.FromUnixTimeMilliseconds(ms.Value).UtcDateTime.ToString("yyyy-MM-dd"); }
            catch { return null; }
        }
    }

    public static class HandoverYears
    {
        /// The form stores a date (e.g. "2025-12-31T18:00:00.000Z" = 1 Jan 2026 in Bangladesh) or a plain year. Returns the year, or null.
        public static string? Normalize(string? raw)
        {
            if (!MediaValues.IsUsable(raw)) return null;
            var v = raw!.Trim();
            if (Regex.IsMatch(v, @"^(19|20)\d{2}$")) return v;
            if (DateTimeOffset.TryParse(v, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var d))
                return d.ToOffset(TimeSpan.FromHours(6)).Year.ToString(CultureInfo.InvariantCulture);
            return null;
        }
    }
}
