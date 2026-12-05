using System.Globalization;
using ProBix.Entity.Product;

namespace ProBix.Service.Listing
{
    /// Every filter the public search understands. All optional; empty = no restriction.
    public sealed class ListingFilter
    {
        public PurposeType? Purpose { get; set; }
        public PropertyCategory? Category { get; set; }
        public int[] TypeIds { get; set; } = Array.Empty<int>();
        public int[] CityIds { get; set; } = Array.Empty<int>();
        public int[] AreaIds { get; set; } = Array.Empty<int>();
        public int[] ZoneIds { get; set; } = Array.Empty<int>();
        public int[] DeveloperIds { get; set; } = Array.Empty<int>();
        public string[] Terms { get; set; } = Array.Empty<string>();
        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }
        public decimal? MinSizeSqft { get; set; }
        public decimal? MaxSizeSqft { get; set; }
        public NumberChoice Bedrooms { get; set; } = NumberChoice.None;
        public NumberChoice Bathrooms { get; set; } = NumberChoice.None;
        /// ready (used + brand new) | under_construction | brand_new | used
        public string[] Conditions { get; set; } = Array.Empty<string>();
        public string[] Facings { get; set; } = Array.Empty<string>();
        public ulong RequiredAmenities { get; set; }
        public bool Parking { get; set; }
        public bool HasVideo { get; set; }
        public bool NewOnly { get; set; }
        public string? HandoverYear { get; set; }

        public bool HasAny =>
            Category != null || TypeIds.Length > 0 || CityIds.Length > 0 || AreaIds.Length > 0 || ZoneIds.Length > 0 || DeveloperIds.Length > 0 ||
            Terms.Length > 0 || MinPrice != null || MaxPrice != null || MinSizeSqft != null || MaxSizeSqft != null || Bedrooms.Any || Bathrooms.Any ||
            Conditions.Length > 0 || Facings.Length > 0 || RequiredAmenities != 0 || Parking || HasVideo || NewOnly || HandoverYear != null;
    }

    /// "2,3,5+" -> exact 2, exact 3, or at least 5.
    public readonly struct NumberChoice
    {
        public int[] Exact { get; }
        public int? AtLeast { get; }
        public NumberChoice(int[] exact, int? atLeast) { Exact = exact; AtLeast = atLeast; }
        public static readonly NumberChoice None = new(Array.Empty<int>(), null);
        public bool Any => Exact.Length > 0 || AtLeast != null;
        public bool Matches(int? value) => !Any || (value != null && (Exact.Contains(value.Value) || (AtLeast != null && value >= AtLeast)));

        public static NumberChoice Parse(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return None;
            var exact = new List<int>();
            int? min = null;
            foreach (var tok in raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Take(12))
            {
                var plus = tok.EndsWith('+');
                if (!int.TryParse(plus ? tok[..^1] : tok, NumberStyles.None, CultureInfo.InvariantCulture, out var n) || n is < 0 or > 99) continue;
                if (plus) min = min == null ? n : Math.Min(min.Value, n); else exact.Add(n);
            }
            return new NumberChoice(exact.ToArray(), min);
        }
    }

    public static class ListingSearch
    {
        public static readonly TimeSpan NewWindow = TimeSpan.FromDays(14);

        /// A property can face several ways ("North, East, Lake View"); each part is matched and counted on its own.
        public static IEnumerable<string> SplitFacing(string facing) =>
            facing.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

        private static bool IsReady(ConstructionStatus? c) => c is ConstructionStatus.Used or ConstructionStatus.BrandNew;

        public static bool Matches(ListingItem p, ListingFilter f, long newSinceMs)
        {
            if (f.Purpose != null && p.Purpose != f.Purpose) return false;
            if (f.Category != null && p.Category != f.Category) return false;
            if (f.TypeIds.Length > 0 && !f.TypeIds.Contains(p.TypeId)) return false;
            if (f.CityIds.Length > 0 && !f.CityIds.Contains(p.CityId)) return false;
            if (f.AreaIds.Length > 0 && !f.AreaIds.Contains(p.AreaId)) return false;
            if (f.ZoneIds.Length > 0 && !f.ZoneIds.Contains(p.ZoneId)) return false;
            if (f.DeveloperIds.Length > 0 && (p.DeveloperId == null || !f.DeveloperIds.Contains(p.DeveloperId.Value))) return false;
            if (f.MinPrice != null && (p.Price == null || p.Price < f.MinPrice)) return false;
            if (f.MaxPrice != null && (p.Price == null || p.Price > f.MaxPrice)) return false;
            if (f.MinSizeSqft != null && (p.SizeSqft == null || p.SizeSqft < f.MinSizeSqft)) return false;
            if (f.MaxSizeSqft != null && (p.SizeSqft == null || p.SizeSqft > f.MaxSizeSqft)) return false;
            if (!f.Bedrooms.Matches(p.Bedrooms)) return false;
            if (!f.Bathrooms.Matches(p.Bathrooms)) return false;
            if (f.Conditions.Length > 0 && !f.Conditions.Any(c => ConditionMatches(c, p.Condition))) return false;
            if (f.Facings.Length > 0 && (p.Facing == null || !SplitFacing(p.Facing).Any(x => f.Facings.Contains(x, StringComparer.OrdinalIgnoreCase)))) return false;
            if (f.RequiredAmenities != 0 && (p.Amenities & f.RequiredAmenities) != f.RequiredAmenities) return false;
            if (f.Parking && !(p.Parking > 0 || ListingAmenities.TryBit("car_parking", out var bit) && (p.Amenities & bit) != 0)) return false;
            if (f.HasVideo && string.IsNullOrEmpty(p.Video)) return false;
            if (f.NewOnly && p.CreatedAt < newSinceMs) return false;
            if (f.HandoverYear != null && p.HandoverYear != f.HandoverYear) return false;
            foreach (var t in f.Terms)
                if (!p.SearchText.Contains(t, StringComparison.Ordinal)) return false;
            return true;
        }

        private static bool ConditionMatches(string key, ConstructionStatus? c) => key switch
        {
            "ready" => IsReady(c),
            "under_construction" => c == ConstructionStatus.UnderConstruction,
            "brand_new" => c == ConstructionStatus.BrandNew,
            "used" => c == ConstructionStatus.Used,
            _ => false
        };

        public static IEnumerable<ListingItem> Sort(IEnumerable<ListingItem> items, string? sort) => sort?.ToLowerInvariant() switch
        {
            // listings without a verified price go last so "price" sorts stay meaningful
            "price_asc" => items.OrderBy(x => x.Price == null).ThenBy(x => x.Price).ThenByDescending(x => x.Id),
            "price_desc" => items.OrderBy(x => x.Price == null).ThenByDescending(x => x.Price).ThenByDescending(x => x.Id),
            "size_asc" => items.OrderBy(x => x.SizeSqft == null).ThenBy(x => x.SizeSqft).ThenByDescending(x => x.Id),
            "size_desc" => items.OrderBy(x => x.SizeSqft == null).ThenByDescending(x => x.SizeSqft).ThenByDescending(x => x.Id),
            _ => items.OrderByDescending(x => x.UpdatedAt > x.CreatedAt ? x.UpdatedAt : x.CreatedAt).ThenByDescending(x => x.Id)
        };

        /// Properties similar to the current search, never repeating <paramref name="exclude"/>.
        /// Ladder: same purpose + category + area + price/size band, then drop the area, then drop the band.
        public static (string reason, List<ListingItem> items) Related(ListingItem[] all, ListingFilter f, IReadOnlyList<ListingItem> matches, HashSet<int> exclude, int take)
        {
            var anchorPurpose = f.Purpose ?? matches.FirstOrDefault()?.Purpose;
            var anchorCategory = f.Category ?? matches.FirstOrDefault()?.Category;
            var areaIds = f.AreaIds.Length > 0 ? f.AreaIds : matches.Select(m => m.AreaId).Distinct().Take(3).ToArray();
            var typeIds = f.TypeIds.Length > 0 ? f.TypeIds : matches.Select(m => m.TypeId).Distinct().Take(3).ToArray();

            decimal? lo = f.MinPrice, hi = f.MaxPrice;
            var prices = matches.Where(m => m.Price != null).Select(m => m.Price!.Value).ToList();
            if (prices.Count > 0) { lo ??= prices.Min(); hi ??= prices.Max(); }
            decimal? bandLo = lo == null ? null : lo * 0.7m, bandHi = hi == null ? null : hi * 1.3m;

            bool Base(ListingItem p) => !exclude.Contains(p.Id) && (anchorPurpose == null || p.Purpose == anchorPurpose) && (anchorCategory == null || p.Category == anchorCategory);
            bool Band(ListingItem p) => (bandLo == null || (p.Price != null && p.Price >= bandLo)) && (bandHi == null || (p.Price != null && p.Price <= bandHi));
            bool Area(ListingItem p) => areaIds.Length == 0 || areaIds.Contains(p.AreaId);
            bool Type(ListingItem p) => typeIds.Length == 0 || typeIds.Contains(p.TypeId);

            // a closeness score keeps the best fits first inside each step
            decimal Score(ListingItem p) =>
                (Type(p) ? 2 : 0) + (Area(p) ? 2 : 0) + (f.Bedrooms.Any && f.Bedrooms.Matches(p.Bedrooms) ? 1 : 0) + (p.Images.Length > 0 ? 0.5m : 0) + (!string.IsNullOrEmpty(p.Video) ? 0.25m : 0);

            var steps = new (string reason, Func<ListingItem, bool> pred)[]
            {
                ("similar", p => Base(p) && Area(p) && Band(p)),
                ("nearby", p => Base(p) && Band(p)),
                ("same_purpose", p => Base(p)),
            };
            foreach (var (reason, pred) in steps)
            {
                var found = all.Where(pred).OrderByDescending(Score).ThenByDescending(x => x.Id).Take(take).ToList();
                if (found.Count > 0) return (reason, found);
            }
            return ("none", new List<ListingItem>());
        }
    }
}
