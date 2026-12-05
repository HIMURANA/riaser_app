using ProBix.Entity.Product;

namespace ProBix.Service.Listing
{
    /// One published property, flattened and pre-parsed for the public search. Immutable: a new snapshot replaces the old one,
    /// so requests never see half-updated data and need no locking.
    public sealed class ListingItem
    {
        public int Id { get; init; }
        public string PropertyId { get; init; } = "";
        public string Slug { get; init; } = "";
        public string? Title { get; init; }
        public PurposeType Purpose { get; init; }

        public int TypeId { get; init; }
        public string TypeName { get; init; } = "";
        public PropertyCategory Category { get; init; }
        public bool IsLandType { get; init; }

        public int CityId { get; init; }
        public string City { get; init; } = "";
        public string CityBn { get; init; } = "";
        public int AreaId { get; init; }
        public string Area { get; init; } = "";
        public string AreaBn { get; init; } = "";
        public int ZoneId { get; init; }
        public string? Zone { get; init; }
        public string? ZoneBn { get; init; }

        public decimal? Price { get; init; }
        /// Size as the seller entered it (e.g. 20 katha / 2200 sqft)
        public decimal? SizeValue { get; init; }
        public string? SizeUnit { get; init; }
        public string? SizeUnitBn { get; init; }
        /// Size normalised to square feet so every size filter / sort works across units
        public decimal? SizeSqft { get; init; }

        public int? Bedrooms { get; init; }
        public int? Bathrooms { get; init; }
        public int? Balconies { get; init; }
        public int? Parking { get; init; }
        public string? Facing { get; init; }
        public string? Floor { get; init; }
        public ConstructionStatus? Condition { get; init; }
        public string? HandoverYear { get; init; }
        public int? DeveloperId { get; init; }
        public string? Developer { get; init; }

        /// Bit i set = amenity <see cref="ListingAmenities.Keys"/>[i] is present
        public ulong Amenities { get; init; }

        /// File names relative to /uploads (cover first)
        public string[] Images { get; init; } = Array.Empty<string>();
        public string? Video { get; init; }

        public long CreatedAt { get; init; }
        public long UpdatedAt { get; init; }

        /// Lower-cased haystack for the free-text search (id, title, type, area, block, developer, English + Bangla)
        public string SearchText { get; init; } = "";

        public decimal? PricePerSqft => Price is > 0 && SizeSqft is > 0 ? Math.Round(Price.Value / SizeSqft.Value, 0) : null;
    }

    public sealed class ListingSnapshot
    {
        public ListingItem[] Items { get; init; } = Array.Empty<ListingItem>();
        public DateTime BuiltAtUtc { get; init; }
        public string Version { get; init; } = "";
        public static readonly ListingSnapshot Empty = new();
    }

    /// Amenity keys in a fixed order = bit positions in <see cref="ListingItem.Amenities"/>.
    public static class ListingAmenities
    {
        public static readonly string[] Keys =
        {
            "lift", "service_lift", "lobby", "terrace", "planter", "central_ac", "double_glazed", "furnished", "intercom",
            "storage", "community_space", "prayer_room", "helpdesk", "cctv", "guard", "visitor_log", "fire_alarm", "fire_exit",
            "fire_extinguisher", "sprinkler", "fire_hose", "generator", "maintenance", "cleaning", "laundry", "canteen", "gym",
            "swimming_pool", "garden", "sports", "steam_room", "jacuzzi", "bbq", "daycare", "first_aid", "atm", "pet_friendly",
            "gas", "car_parking",
        };

        private static readonly Dictionary<string, int> Index = Keys.Select((k, i) => (k, i)).ToDictionary(x => x.k, x => x.i);

        public static bool TryBit(string key, out ulong bit)
        {
            if (Index.TryGetValue(key, out var i)) { bit = 1UL << i; return true; }
            bit = 0;
            return false;
        }

        public static IEnumerable<string> Expand(ulong mask)
        {
            for (var i = 0; i < Keys.Length; i++)
                if ((mask & (1UL << i)) != 0) yield return Keys[i];
        }
    }

    /// Unit -> square feet. Bangladesh land units; the master data has no conversion table we can rely on.
    public static class AreaUnits
    {
        public static decimal? ToSqft(string? unitName, string? shortName, decimal value)
        {
            var key = (shortName ?? unitName ?? "").Trim().ToLowerInvariant();
            var name = (unitName ?? "").Trim().ToLowerInvariant();
            decimal? f = key switch
            {
                "sqft" or "sq ft" or "sft" => 1m,
                "katha" or "kata" or "kathas" => 720m,
                "bigha" => 14400m,
                "dec" or "decimal" or "shatak" => 435.6m,
                "acre" => 43560m,
                "ha" or "hectare" => 107639.1m,
                "sqm" or "m²" or "m2" => 10.7639m,
                "sqyd" => 9m,
                _ => null
            };
            f ??= name switch
            {
                "square feet" or "square foot" => 1m,
                "square meter" or "square metre" => 10.7639m,
                "square yard" => 9m,
                _ => null
            };
            return f == null ? null : Math.Round(value * f.Value, 1);
        }
    }
}

namespace ProBix.Service.Listing
{
    /// The media table holds whatever the admin forms saved, including the literal text "undefined" / "null" for empty fields.
    /// Anything that is not a plausible file name or link is ignored so cards never show a dead photo or Video chip.
    public static class MediaValues
    {
        private static readonly string[] VideoExtensions = { ".mp4", ".webm", ".mov", ".m4v" };

        public static bool IsUsable(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return false;
            var v = value.Trim();
            return !v.Equals("undefined", StringComparison.OrdinalIgnoreCase) && !v.Equals("null", StringComparison.OrdinalIgnoreCase) && !v.Equals("none", StringComparison.OrdinalIgnoreCase);
        }

        /// A playable video: an http(s) link (YouTube, Facebook, ...) or an uploaded video file.
        public static bool IsVideo(string? value) =>
            IsUsable(value) && (value!.Trim().StartsWith("http", StringComparison.OrdinalIgnoreCase) || VideoExtensions.Any(e => value.Trim().EndsWith(e, StringComparison.OrdinalIgnoreCase)));
    }
}
