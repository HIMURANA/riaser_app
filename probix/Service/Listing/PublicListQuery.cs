using Microsoft.AspNetCore.Mvc;
using ProBix.Entity.Product;

namespace ProBix.Service.Listing
{
    /// Query string of GET api/public/properties. Everything is optional; comma lists are OR within a field, AND across fields.
    ///
    ///   purpose      sell|buy|rent|land            category   residential|commercial
    ///   type_id      1,2 (property types)          city_id / area_id / zone_id (block/sector) / developer_id   1,2
    ///   q            free text: property id, title, type, area, block, developer (English or Bangla); every word must match
    ///   min_price / max_price   BDT                min_size / max_size   in sqft, or in katha when size_unit=katha
    ///   bedrooms / bathrooms    "3", "2,3", "4+" (exact values and/or "at least")
    ///   condition    ready|under_construction|brand_new|used (comma list)
    ///   facing       North,East ...                amenities  lift,gym,generator (ALL must be present)
    ///   parking=1  has_video=1  new=1 (listed in the last 14 days)   handover_year=2027
    ///   sort         newest (default) | price_asc | price_desc | size_asc | size_desc
    ///   page, page_size (1-48, default 12)         related=0 to skip the "related properties" block
    public sealed class PublicListQuery
    {
        [FromQuery(Name = "purpose")] public string? Purpose { get; set; }
        [FromQuery(Name = "category")] public string? Category { get; set; }
        [FromQuery(Name = "type_id")] public string? TypeId { get; set; }
        [FromQuery(Name = "city_id")] public string? CityId { get; set; }
        [FromQuery(Name = "area_id")] public string? AreaId { get; set; }
        [FromQuery(Name = "zone_id")] public string? ZoneId { get; set; }
        [FromQuery(Name = "developer_id")] public string? DeveloperId { get; set; }
        [FromQuery(Name = "q")] public string? Q { get; set; }
        [FromQuery(Name = "min_price")] public decimal? MinPrice { get; set; }
        [FromQuery(Name = "max_price")] public decimal? MaxPrice { get; set; }
        [FromQuery(Name = "min_size")] public decimal? MinSize { get; set; }
        [FromQuery(Name = "max_size")] public decimal? MaxSize { get; set; }
        [FromQuery(Name = "size_unit")] public string? SizeUnit { get; set; }
        [FromQuery(Name = "bedrooms")] public string? Bedrooms { get; set; }
        [FromQuery(Name = "bathrooms")] public string? Bathrooms { get; set; }
        [FromQuery(Name = "condition")] public string? Condition { get; set; }
        [FromQuery(Name = "facing")] public string? Facing { get; set; }
        [FromQuery(Name = "amenities")] public string? Amenities { get; set; }
        [FromQuery(Name = "parking")] public string? Parking { get; set; }
        [FromQuery(Name = "has_video")] public string? HasVideo { get; set; }
        [FromQuery(Name = "new")] public string? New { get; set; }
        [FromQuery(Name = "handover_year")] public string? HandoverYear { get; set; }
        [FromQuery(Name = "sort")] public string? Sort { get; set; }
        [FromQuery(Name = "page")] public int Page { get; set; } = 1;
        [FromQuery(Name = "page_size")] public int PageSize { get; set; } = 12;
        [FromQuery(Name = "related")] public string? Related { get; set; }

        private static int[] Ints(string? csv) =>
            (csv ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Take(24)
                .Select(s => int.TryParse(s, out var i) ? (int?)i : null).Where(i => i != null).Select(i => i!.Value).ToArray();

        private static string[] Words(string? csv) =>
            (csv ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Take(24).Select(s => s.ToLowerInvariant()).ToArray();

        private static bool Flag(string? v) => v is "1" or "true" or "yes";

        public static PurposeType? ParsePurpose(string? p) => p?.ToLowerInvariant() switch
        {
            "sell" or "buy" or "sale" => PurposeType.Sell,
            "rent" => PurposeType.Rent,
            "land" => PurposeType.Land,
            _ => null
        };

        public ListingFilter ToFilter()
        {
            var f = new ListingFilter
            {
                Purpose = ParsePurpose(Purpose),
                Category = Enum.TryParse<PropertyCategory>(Category, true, out var cat) ? cat : null,
                TypeIds = Ints(TypeId), CityIds = Ints(CityId), AreaIds = Ints(AreaId), ZoneIds = Ints(ZoneId), DeveloperIds = Ints(DeveloperId),
                MinPrice = MinPrice, MaxPrice = MaxPrice,
                Bedrooms = NumberChoice.Parse(Bedrooms), Bathrooms = NumberChoice.Parse(Bathrooms),
                Conditions = Words(Condition), Facings = Words(Facing),
                Parking = Flag(Parking), HasVideo = Flag(HasVideo), NewOnly = Flag(New),
                HandoverYear = string.IsNullOrWhiteSpace(HandoverYear) ? null : HandoverYear.Trim(),
            };

            var unit = string.Equals(SizeUnit, "katha", StringComparison.OrdinalIgnoreCase) ? 720m : 1m;
            f.MinSizeSqft = MinSize * unit;
            f.MaxSizeSqft = MaxSize * unit;

            ulong need = 0;
            foreach (var key in Words(Amenities))
                if (ListingAmenities.TryBit(key, out var bit)) need |= bit;
            f.RequiredAmenities = need;

            if (!string.IsNullOrWhiteSpace(Q))
            {
                var q = Q.Trim();
                if (q.Length > 80) q = q[..80];
                f.Terms = q.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(6).ToArray();
            }
            return f;
        }

        public bool WantsRelated => !string.Equals(Related, "0", StringComparison.Ordinal);
    }
}
