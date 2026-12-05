using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Product;
using ProBix.Service.Listing;
using ProBix.Service.Submission;
using System.Globalization;
using System.Linq.Expressions;

namespace ProBix.Controllers.Submission
{
    /// Public read API for listings. It returns purpose-built DTOs: owner/seller identity, internal prices (bottom price,
    /// commission), staff ids, remarks and workflow data are never selected, so they cannot leak by accident.
    ///
    /// A property is public when the LATEST of its release decisions (ApproveOnboard / RejectOnboard / RejectListing / SoldOut)
    /// is ApproveOnboard with IsPublished = true and it has a public Property ID. Unpublishing (a later ApproveOnboard with
    /// IsPublished = false) or marking it sold takes it off the site immediately.
    [Route("api/public/properties")]
    [ApiController]
    [AllowAnonymous]
    public class PublicPropertyController : ControllerBase
    {
        private const int MaxPageSize = 48;
        private readonly AppDbContext _db;
        private readonly IPublicListingStore _store;
        private readonly IConfiguration _config;

        public PublicPropertyController(AppDbContext db, IPublicListingStore store, IConfiguration config)
        {
            _db = db;
            _store = store;
            _config = config;
        }

        private static readonly ProductOnboardStatus[] ReleaseDecisions =
        {
            ProductOnboardStatus.ApproveOnboard, ProductOnboardStatus.RejectOnboard, ProductOnboardStatus.RejectListing, ProductOnboardStatus.SoldOut
        };

        private IQueryable<ProductBasicInfo> Published() =>
            _db.ProductBasicInfo.AsNoTracking().Where(p =>
                p.PropertyId != null && p.PropertyId != "" &&
                _db.ProductOnboardActivities
                    .Where(a => a.ProductId == p.Id && ReleaseDecisions.Contains(a.Status))
                    .OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
                    .Select(a => a.Status == ProductOnboardStatus.ApproveOnboard && a.IsPublished == true)
                    .FirstOrDefault());

        /// Photos / files live under /uploads of the server that stores them. `Media:PublicBaseUrl` (e.g. https://propertyindexbd.com:8088)
        /// makes the links point there even when this API runs elsewhere (local development against the production database).
        private string Media(string? file)
        {
            if (string.IsNullOrEmpty(file)) return "";
            if (file.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return file;
            var configured = _config["Media:PublicBaseUrl"];
            var origin = !string.IsNullOrWhiteSpace(configured) ? configured.TrimEnd('/') : $"{Request.Scheme}://{Request.Host}";
            return $"{origin}/uploads/{Uri.EscapeDataString(file)}";
        }

        // Amenity filter: one predicate per catalog key that has a staff-side flag.
        private static readonly Dictionary<string, Expression<Func<ProductFeature, bool>>> FeatureFilters = new()
        {
            ["lift"] = f => f.ElevatorInBuilding, ["service_lift"] = f => f.ServiceElevator, ["lobby"] = f => f.LobbyInBuilding,
            ["terrace"] = f => f.Terrace, ["planter"] = f => f.Planter, ["central_ac"] = f => f.CentralAirCon,
            ["double_glazed"] = f => f.DoubleGiazedWindows, ["furnished"] = f => f.Furnished, ["intercom"] = f => f.Intercom,
            ["storage"] = f => f.StorageArea, ["community_space"] = f => f.CommunitySpace, ["prayer_room"] = f => f.PrayerRoom,
            ["helpdesk"] = f => f.TwentyFourHoursHelpDesk, ["cctv"] = f => f.CctvSecurity, ["guard"] = f => f.Guard,
            ["visitor_log"] = f => f.VisitorLog, ["fire_alarm"] = f => f.FireAlarm, ["fire_exit"] = f => f.FireExit,
            ["fire_extinguisher"] = f => f.FireExtenguisher, ["sprinkler"] = f => f.Sprinkler, ["fire_hose"] = f => f.FireHose,
            ["generator"] = f => f.ElectricityBackup, ["maintenance"] = f => f.MaintenanceStaff, ["cleaning"] = f => f.CleaningServices,
            ["laundry"] = f => f.Laundry, ["canteen"] = f => f.Canteen, ["gym"] = f => f.Gym, ["swimming_pool"] = f => f.SwimmingPool,
            ["garden"] = f => f.LawnOrGarden, ["sports"] = f => f.SportsArea, ["steam_room"] = f => f.SteamRoom, ["jacuzzi"] = f => f.Jacuzzi,
            ["bbq"] = f => f.BarbequeArea, ["daycare"] = f => f.DayCareCenter, ["first_aid"] = f => f.FirstAidMedicalCenter,
            ["atm"] = f => f.AtmFacilities, ["pet_friendly"] = f => f.PetPolicy,
        };

        private static List<string> AmenityKeys(ProductFeature? f, ProductBasicInfo p)
        {
            var keys = new List<string>();
            if (f != null)
                foreach (var (key, predicate) in FeatureFilters)
                    if (predicate.Compile()(f)) keys.Add(key);
            if (p.TitasGas == true) keys.Add("gas");
            if (!string.IsNullOrWhiteSpace(p.Parking) && p.Parking != "0") keys.Add("car_parking");
            return keys.Distinct().ToList();
        }

        private static decimal? ParseNumber(string? s)
            => decimal.TryParse((s ?? "").Replace(",", "").Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var d) ? d : null;

        private static string? ConditionKey(ConstructionStatus? c) => c switch
        {
            ConstructionStatus.UnderConstruction => "under_construction",
            ConstructionStatus.BrandNew => "brand_new",
            ConstructionStatus.Used => "used",
            _ => null
        };

        /// One card of the property list. Only public-safe fields: no owner/seller data, no internal prices, no staff ids.
        private object Card(ListingItem p, long newSinceMs) => new
        {
            property_id = p.PropertyId,
            slug = p.Slug,
            title = p.Title,
            purpose = p.Purpose.ToString().ToLowerInvariant(),
            property_type = new { id = p.TypeId, name = p.TypeName, category = p.Category.ToString().ToLowerInvariant(), is_land = p.IsLandType },
            location = new { city = p.City, city_bn = p.CityBn, area = p.Area, area_bn = p.AreaBn, zone = p.Zone, zone_bn = p.ZoneBn },
            size = new { value = p.SizeValue, unit = p.SizeUnit, unit_bn = p.SizeUnitBn, sqft = p.SizeSqft },
            bedrooms = p.Bedrooms,
            bathrooms = p.Bathrooms,
            balconies = p.Balconies,
            parking = p.Parking,
            floor = p.Floor,
            facing = p.Facing,
            condition = ConditionKey(p.Condition),
            handover_year = p.HandoverYear,
            developer = p.Developer,
            price = p.Price,
            price_per_sqft = p.PricePerSqft,
            images = p.Images.Select(Media),
            video = string.IsNullOrEmpty(p.Video) ? null : Media(p.Video),
            amenities = ListingAmenities.Expand(p.Amenities),
            is_new = p.CreatedAt >= newSinceMs,
            verified = true, // every listed property passed Property Index onboarding approval
            updated_at = p.UpdatedAt
        };

        /// GET api/public/properties — search with every filter documented on <see cref="PublicListQuery"/>.
        /// Served from the in-memory snapshot (see PublicListingStore): no database round-trip per request.
        /// Page 1 also carries "related": similar properties for the end of the list / the empty state.
        [HttpGet]
        [EnableRateLimiting("public-read")]
        public async Task<IActionResult> List([FromQuery] PublicListQuery query)
        {
            var page = Math.Max(1, query.Page);
            var pageSize = Math.Clamp(query.PageSize, 1, MaxPageSize);
            var filter = query.ToFilter();
            var snapshot = await _store.GetAsync(HttpContext.RequestAborted);
            var newSince = DateTimeOffset.UtcNow.Subtract(ListingSearch.NewWindow).ToUnixTimeMilliseconds();

            var matches = ListingSearch.Sort(snapshot.Items.Where(i => ListingSearch.Matches(i, filter, newSince)), query.Sort).ToList();
            var pageItems = matches.Skip((page - 1) * pageSize).Take(pageSize).ToList();

            object? related = null;
            if (page == 1 && query.WantsRelated)
            {
                var (reason, items) = ListingSearch.Related(snapshot.Items, filter, matches, pageItems.Select(i => i.Id).ToHashSet(), 6);
                if (items.Count > 0) related = new { reason, items = items.Select(i => Card(i, newSince)) };
            }

            Response.Headers.CacheControl = "public, max-age=30";
            return Ok(new
            {
                success = true,
                data = new
                {
                    items = pageItems.Select(i => Card(i, newSince)),
                    total = matches.Count,
                    page,
                    page_size = pageSize,
                    total_pages = (int)Math.Ceiling(matches.Count / (double)pageSize),
                    has_more = page * pageSize < matches.Count,
                    related,
                    refreshed_at = snapshot.BuiltAtUtc
                }
            });
        }

        /// GET api/public/properties/featured-areas — the admin-managed "Properties by area" list (Website management > Area highlights) with live counts
        /// from the snapshot; a FEATURED area also carries its newest properties for the carousel card. Counts and cards are public listings only.
        [HttpGet("featured-areas")]
        [EnableRateLimiting("public-read")]
        public async Task<IActionResult> FeaturedAreas([FromQuery(Name = "per_area")] int perArea = 8)
        {
            perArea = Math.Clamp(perArea, 1, 16);
            var areas = await _db.AreaHighlights.AsNoTracking().Where(a => a.Status).OrderBy(a => a.SerialNo).ThenBy(a => a.Id).ToListAsync();
            var snapshot = await _store.GetAsync(HttpContext.RequestAborted);
            var newSince = DateTimeOffset.UtcNow.Subtract(ListingSearch.NewWindow).ToUnixTimeMilliseconds();

            var data = areas.Select(a =>
            {
                var items = a.AreaId > 0 ? snapshot.Items.Where(i => i.AreaId == a.AreaId).ToList() : new List<ListingItem>();
                var cards = a.IsFeatured
                    ? items.Where(i => i.Purpose == PurposeType.Sell && !i.IsLandType).OrderByDescending(i => i.CreatedAt).Take(perArea).Select(i => Card(i, newSince)).ToList()
                    : new List<object>();
                return new
                {
                    id = a.Id,
                    area_id = a.AreaId,
                    slug = a.Slug,
                    name = new { en = a.NameEn, bn = string.IsNullOrWhiteSpace(a.NameBn) ? a.NameEn : a.NameBn },
                    tagline = string.IsNullOrWhiteSpace(a.TaglineEn) && string.IsNullOrWhiteSpace(a.TaglineBn) ? null : new { en = a.TaglineEn ?? "", bn = string.IsNullOrWhiteSpace(a.TaglineBn) ? a.TaglineEn ?? "" : a.TaglineBn },
                    image = string.IsNullOrWhiteSpace(a.Image) ? null : Media(a.Image),
                    is_featured = a.IsFeatured,
                    counts = new
                    {
                        total = items.Count,
                        sale = items.Count(i => i.Purpose == PurposeType.Sell && !i.IsLandType),
                        rent = items.Count(i => i.Purpose == PurposeType.Rent),
                        land = items.Count(i => i.IsLandType || i.Purpose == PurposeType.Land),
                    },
                    items = cards,
                };
            }).ToList();

            Response.Headers.CacheControl = "public, max-age=60";
            return Ok(new { success = true, data = new { areas = data, refreshed_at = snapshot.BuiltAtUtc } });
        }

        /// GET api/public/properties/tagged?tag=hot|urgent|exclusive|latest — the "Our exclusive properties" tabs. Hot / urgent / exclusive are the
        /// properties staff marked in Website management > Website tags (active, not past their end date, still published); "latest" is simply the newest listings.
        [HttpGet("tagged")]
        [EnableRateLimiting("public-read")]
        public async Task<IActionResult> Tagged([FromQuery] string? tag, [FromQuery] int limit = 12)
        {
            limit = Math.Clamp(limit, 1, 24);
            tag = (tag ?? "latest").Trim().ToLowerInvariant();
            var snapshot = await _store.GetAsync(HttpContext.RequestAborted);
            var newSince = DateTimeOffset.UtcNow.Subtract(ListingSearch.NewWindow).ToUnixTimeMilliseconds();
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            List<ListingItem> items;
            if (tag == "latest")
            {
                items = snapshot.Items.OrderByDescending(i => i.CreatedAt).Take(limit).ToList();
            }
            else
            {
                var tags = await _db.PropertyTags.AsNoTracking()
                    .Where(t => t.Status && t.Tag == tag && (t.EndsAt == null || t.EndsAt > now))
                    .OrderBy(t => t.SerialNo).ThenByDescending(t => t.Id).ToListAsync();
                // some stored Property IDs carry a trailing space (data entry), so match on the trimmed value
                var byId = new Dictionary<string, ListingItem>(StringComparer.OrdinalIgnoreCase);
                foreach (var i in snapshot.Items) byId[i.PropertyId.Trim()] = i;
                items = tags.Select(t => byId.TryGetValue(t.PropertyId.Trim(), out var p) ? p : null).Where(p => p != null).Select(p => p!).Take(limit).ToList();
            }

            Response.Headers.CacheControl = "public, max-age=30";
            return Ok(new { success = true, data = new { tag, items = items.Select(i => Card(i, newSince)) } });
        }

        /// GET api/public/properties/filters?purpose=&category= — every filter option that actually exists, with counts, so the
        /// website never offers a choice that returns nothing. Scoped by purpose/category only (so the tabs keep their own options).
        [HttpGet("filters")]
        [EnableRateLimiting("public-read")]
        public async Task<IActionResult> Filters([FromQuery] string? purpose, [FromQuery] string? category)
        {
            var snapshot = await _store.GetAsync(HttpContext.RequestAborted);
            var all = snapshot.Items;
            var purposeValue = PublicListQuery.ParsePurpose(purpose);
            PropertyCategory? cat = Enum.TryParse<PropertyCategory>(category, true, out var c) ? c : null;
            var scope = all.Where(i => (purposeValue == null || i.Purpose == purposeValue) && (cat == null || i.Category == cat)).ToArray();
            var newSince = DateTimeOffset.UtcNow.Subtract(ListingSearch.NewWindow).ToUnixTimeMilliseconds();

            Response.Headers.CacheControl = "public, max-age=60";
            return Ok(new
            {
                success = true,
                data = new
                {
                    total = scope.Length,
                    purposes = all.Where(i => cat == null || i.Category == cat).GroupBy(i => i.Purpose).OrderBy(g => g.Key)
                        .Select(g => new { key = g.Key.ToString().ToLowerInvariant(), count = g.Count() }),
                    categories = all.Where(i => purposeValue == null || i.Purpose == purposeValue).GroupBy(i => i.Category).OrderBy(g => g.Key)
                        .Select(g => new { key = g.Key.ToString().ToLowerInvariant(), count = g.Count() }),
                    types = scope.GroupBy(i => new { i.TypeId, i.TypeName, i.Category, i.IsLandType }).OrderBy(g => g.Key.Category).ThenBy(g => g.Key.TypeName)
                        .Select(g => new { id = g.Key.TypeId, name = g.Key.TypeName, category = g.Key.Category.ToString().ToLowerInvariant(), is_land = g.Key.IsLandType, count = g.Count() }),
                    cities = scope.GroupBy(i => new { i.CityId, i.City, i.CityBn }).OrderBy(g => g.Key.City)
                        .Select(g => new { id = g.Key.CityId, name = g.Key.City, name_bn = g.Key.CityBn, count = g.Count() }),
                    areas = scope.GroupBy(i => new { i.AreaId, i.CityId, i.Area, i.AreaBn }).OrderByDescending(g => g.Count()).ThenBy(g => g.Key.Area)
                        .Select(g => new
                        {
                            id = g.Key.AreaId, city_id = g.Key.CityId, name = g.Key.Area, name_bn = g.Key.AreaBn, count = g.Count(),
                            zones = g.Where(i => i.ZoneId > 0 && !string.IsNullOrEmpty(i.Zone)).GroupBy(i => new { i.ZoneId, i.Zone, i.ZoneBn }).OrderBy(z => z.Key.Zone)
                                .Select(z => new { id = z.Key.ZoneId, name = z.Key.Zone, name_bn = z.Key.ZoneBn, count = z.Count() })
                        }),
                    conditions = new[]
                    {
                        new { key = "ready", count = scope.Count(i => i.Condition is ConstructionStatus.Used or ConstructionStatus.BrandNew) },
                        new { key = "under_construction", count = scope.Count(i => i.Condition == ConstructionStatus.UnderConstruction) },
                        new { key = "brand_new", count = scope.Count(i => i.Condition == ConstructionStatus.BrandNew) },
                        new { key = "used", count = scope.Count(i => i.Condition == ConstructionStatus.Used) },
                    }.Where(x => x.count > 0),
                    bedrooms = scope.Where(i => i.Bedrooms != null).GroupBy(i => i.Bedrooms!.Value).OrderBy(g => g.Key).Select(g => new { value = g.Key, count = g.Count() }),
                    bathrooms = scope.Where(i => i.Bathrooms != null).GroupBy(i => i.Bathrooms!.Value).OrderBy(g => g.Key).Select(g => new { value = g.Key, count = g.Count() }),
                    facings = scope.Where(i => i.Facing != null).SelectMany(i => ListingSearch.SplitFacing(i.Facing!)).GroupBy(f => f, StringComparer.OrdinalIgnoreCase).OrderByDescending(g => g.Count()).Select(g => new { value = g.Key, count = g.Count() }),
                    handover_years = scope.Where(i => i.HandoverYear != null).GroupBy(i => i.HandoverYear!).OrderBy(g => g.Key).Select(g => new { value = g.Key, count = g.Count() }),
                    developers = scope.Where(i => i.DeveloperId != null && i.Developer != null).GroupBy(i => new { Id = i.DeveloperId!.Value, Name = i.Developer! }).OrderBy(g => g.Key.Name)
                        .Select(g => new { id = g.Key.Id, name = g.Key.Name, count = g.Count() }),
                    amenities = ListingAmenities.Keys
                        .Select((key, idx) => new { key, count = scope.Count(i => (i.Amenities & (1UL << idx)) != 0) }).Where(x => x.count > 0).OrderByDescending(x => x.count),
                    price = new { min = scope.Where(i => i.Price != null).Select(i => i.Price).DefaultIfEmpty().Min(), max = scope.Where(i => i.Price != null).Select(i => i.Price).DefaultIfEmpty().Max() },
                    size_sqft = new { min = scope.Where(i => i.SizeSqft != null).Select(i => i.SizeSqft).DefaultIfEmpty().Min(), max = scope.Where(i => i.SizeSqft != null).Select(i => i.SizeSqft).DefaultIfEmpty().Max() },
                    // which combinations really have listings: the website links only to these (no empty pages)
                    combos = new
                    {
                        type_area = scope.GroupBy(i => new { i.TypeId, i.AreaId }).Select(g => new { type_id = g.Key.TypeId, area_id = g.Key.AreaId, count = g.Count() }),
                        area_beds = scope.Where(i => i.Bedrooms != null && !i.IsLandType).GroupBy(i => new { i.AreaId, Beds = i.Bedrooms!.Value }).Select(g => new { area_id = g.Key.AreaId, beds = g.Key.Beds, count = g.Count() }),
                        type_beds = scope.Where(i => i.Bedrooms != null && !i.IsLandType).GroupBy(i => new { i.TypeId, Beds = i.Bedrooms!.Value }).Select(g => new { type_id = g.Key.TypeId, beds = g.Key.Beds, count = g.Count() }),
                        type_area_beds = scope.Where(i => i.Bedrooms != null && !i.IsLandType).GroupBy(i => new { i.TypeId, i.AreaId, Beds = i.Bedrooms!.Value }).Select(g => new { type_id = g.Key.TypeId, area_id = g.Key.AreaId, beds = g.Key.Beds, count = g.Count() }),
                    },
                    with_video = scope.Count(i => !string.IsNullOrEmpty(i.Video)),
                    new_listings = scope.Count(i => i.CreatedAt >= newSince),
                    refreshed_at = snapshot.BuiltAtUtc
                }
            });
        }

        /// Everything the public may see about one property, grouped for the details page. Never selected: seller / referrer / DC / product person /
        /// branch / role, road & house number, asking & bottom price, commission, ownership type, remarks, MoU & agreement files, activities.
        private static string Slug(string? title, string? type, PurposeType purpose, string? area, string propertyId)
        {
            var fallback = string.Join(" ", new[] { type, purpose switch { PurposeType.Rent => "for rent", PurposeType.Land => "land for sale", _ => "for sale" }, area == null ? null : $"in {area}" }.Where(x => !string.IsNullOrWhiteSpace(x)));
            var source = string.IsNullOrWhiteSpace(title) ? fallback : title!;
            var normalized = source.Normalize(System.Text.NormalizationForm.FormD);
            var ascii = new string(normalized.Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark && c < 128).ToArray());
            var slug = System.Text.RegularExpressions.Regex.Replace(ascii.ToLowerInvariant().Replace("&", " and "), "[^a-z0-9]+", "-").Trim('-');
            if (slug.Length == 0) slug = System.Text.RegularExpressions.Regex.Replace(propertyId.ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');
            return slug.Length > 120 ? slug[..120].TrimEnd('-') : slug;
        }

        private async Task<object?> Detail(ProductBasicInfo p)
        {
            var price = await _db.ProductPrice.AsNoTracking().Where(x => x.PropertyId == p.Id).OrderByDescending(x => x.Id).Select(x => (decimal?)x.OfferPrice).FirstOrDefaultAsync();
            var feature = await _db.ProductFeature.AsNoTracking().FirstOrDefaultAsync(f => f.PropertyId == p.Id);
            var media = await _db.ProductImageVideo.AsNoTracking().Where(i => i.PropertyId == p.Id && i.MediaType != FileType.MouFile)
                .OrderBy(i => i.Sort).ThenBy(i => i.Id).Select(i => new { i.MediaType, i.Url }).ToListAsync();
            var type = await _db.PropertyType.AsNoTracking().Where(t => t.Id == p.PropertyTypeId).Select(t => new { t.Id, t.Name, t.PropertyCategory }).FirstAsync();
            var city = await _db.Cities.AsNoTracking().Where(c => c.Id == p.CityId).Select(c => new { c.Name, c.NameBn }).FirstOrDefaultAsync();
            var area = await _db.Areas.AsNoTracking().Where(a => a.Id == p.AreaId).Select(a => new { a.Name, a.NameBn }).FirstOrDefaultAsync();
            var zone = await _db.Zones.AsNoTracking().Where(z => z.Id == p.ZoneId).Select(z => new { z.Name, z.NameBn }).FirstOrDefaultAsync();
            var developer = p.DeveloperId == null ? null : await _db.DeveloperCompanies.AsNoTracking().Where(d => d.Id == p.DeveloperId).Select(d => new { d.Name, d.NameBn }).FirstOrDefaultAsync();
            var unit = p.MeasurementUnitId == null ? null : await _db.MeasurementUnits.AsNoTracking().Where(u => u.Id == p.MeasurementUnitId).Select(u => new { u.ShortName, u.ShortNameBn }).FirstOrDefaultAsync();
            var landUnit = p.landMouUnitId == 0 ? null : await _db.MeasurementUnits.AsNoTracking().Where(u => u.Id == p.landMouUnitId).Select(u => new { u.ShortName, u.ShortNameBn }).FirstOrDefaultAsync();
            var isLand = p.Purpose == PurposeType.Land;

            var size = ParseNumber(isLand ? p.LandSize : p.Size);
            var sizeUnit = isLand ? landUnit : unit;
            var landSize = DetailValues.Number(p.LandSize);
            var parking = DetailValues.Number(p.Parking);
            int? lifts = feature?.NoOfElevator > 0 ? feature.NoOfElevator : (DetailValues.Number(p.NoOfElevator) is { } l && l > 0 ? (int)l : null);
            var sqftPrice = !isLand && price > 0 && size > 0 && (sizeUnit?.ShortName ?? "").Contains("sq", StringComparison.OrdinalIgnoreCase) ? Math.Round(price.Value / size.Value) : (decimal?)null;

            return new
            {
                property_id = p.PropertyId,
                slug = Slug(p.Title, type.Name, p.Purpose, area?.Name, p.PropertyId!),
                title = p.Title,
                purpose = p.Purpose.ToString().ToLowerInvariant(),
                property_type = new { id = type.Id, name = type.Name, category = type.PropertyCategory.ToString().ToLowerInvariant() },
                location = new { city = city?.Name, city_bn = city?.NameBn, area_id = p.AreaId, area = area?.Name, area_bn = area?.NameBn, zone = DetailValues.Clean(zone?.Name), zone_bn = DetailValues.Clean(zone?.NameBn) },
                size,
                size_unit = sizeUnit?.ShortName,
                size_unit_bn = sizeUnit?.ShortNameBn,
                price,
                price_per_sqft = sqftPrice,
                service_charge = DetailValues.Number(p.ServiceCharge),
                bedrooms = ParseNumber(p.BedRoom) is { } b ? (int?)b : null,
                bathrooms = ParseNumber(p.BathRoom) is { } t ? (int?)t : null,
                balconies = ParseNumber(p.Balcony) is { } bc ? (int?)bc : null,
                facing = string.IsNullOrWhiteSpace(p.Facing) ? null : p.Facing,
                floor = p.AvailableFloor,
                building_storied = p.BuildingStoried,
                condition = p.ConstructionStatus?.ToString(),
                handover_year = HandoverYears.Normalize(p.HandoverYear),
                registration_status = p.RegistrationStatus?.ToString(),
                description = p.PublicDescription,
                amenities = DetailAmenities.For(feature, p, parking),

                // ---- grouped facts for the details page (every public field; empty ones are null / omitted by the page) ----
                facts = new
                {
                    new_or_resale = p.ProductType == ProductType.Primary ? "new" : "resale",
                    land_size = landSize,
                    land_size_unit = landUnit?.ShortName,
                    land_size_unit_bn = landUnit?.ShortNameBn,
                    road_size_ft = DetailValues.Number(p.RoadSize),
                    parking_count = parking,
                    lifts,
                    flooring = feature == null ? null : DetailValues.Flooring(feature.Flooring),
                    other_rooms = DetailValues.Clean(feature?.OtherRooms),
                    is_occupied = p.IsOccupied,
                    available_from = DetailValues.Date(p.TimeOfRent),
                    storied = DetailValues.Clean(p.BuildingStoried),
                    units_per_floor = DetailValues.Clean(p.UnitPerFloor),
                    available_floor = DetailValues.Clean(p.AvailableFloor),
                    available_unit = DetailValues.Clean(p.AvailableUnit),
                    developer = developer == null ? null : new { name = developer.Name, name_bn = developer.NameBn },
                },
                other_facilities = DetailValues.Items(feature?.OtherFacilities),
                nearby = feature == null ? null : new
                {
                    schools = DetailValues.Items(feature.NearbySchools),
                    hospitals = DetailValues.Items(feature.NearbyHospitals),
                    shopping = DetailValues.Items(feature.NearbyShoppingMall),
                    transport = DetailValues.Items(feature.NearbyPublicTransport),
                    other = DetailValues.Items(feature.OtherNearbyPlaces),
                    airport_km = feature.AirportDistance > 0 ? feature.AirportDistance : (decimal?)null,
                },

                images = media.Where(m => m.MediaType is FileType.Thumbnail or FileType.Image && MediaValues.IsUsable(m.Url)).Select(m => Media(m.Url)),
                floor_plan = media.Where(m => m.MediaType == FileType.FloorPlan && MediaValues.IsUsable(m.Url)).Select(m => Media(m.Url)),
                videos = media.Where(m => m.MediaType == FileType.Video && MediaValues.IsVideo(m.Url)).Select(m => Media(m.Url)),
                verified = true,
                updated_at = p.UpdatedAt ?? p.CreatedAt
            };
        }

        /// GET api/public/properties/{propertyId} — the public Property ID.
        [HttpGet("{propertyId}")]
        [EnableRateLimiting("public-read")]
        public async Task<IActionResult> Get(string propertyId)
        {
            var id = propertyId.Trim();
            if (id.Length is 0 or > 40) return NotFound(new { success = false, status = "not_found", message = "We couldn't find a property with that ID." });
            var p = await Published().FirstOrDefaultAsync(x => x.PropertyId == id);
            if (p == null) return NotFound(new { success = false, status = "not_found", message = "We couldn't find a property with that ID." });
            return Ok(new { success = true, status = "available", data = await Detail(p) });
        }

        /// Forgiving ID match for the search box: "690", "PI690", "pi-690" and "PI 690" all find the ID "PI 690" (spaces, dashes and case are ignored).
        /// A bare number matches the ID whose number part it is (several prefixes: "PI" wins, then the shortest ID). Returns the real stored ID or null.
        private static async Task<string?> ResolveId(IQueryable<ProductBasicInfo> q, string input)
        {
            var compact = new string(input.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
            var digits = System.Text.RegularExpressions.Regex.Match(compact, @"\d+$").Value;
            if (compact.Length == 0 || digits.Length == 0) return null;
            var rows = await q.Where(x => x.PropertyId != null && x.PropertyId.Replace(" ", "").Replace("-", "").EndsWith(digits))
                .Select(x => x.PropertyId!).Take(50).ToListAsync();
            var bareNumber = compact == digits;
            return rows
                .Select(r => new { Id = r, C = new string(r.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant() })
                .Where(r => bareNumber ? System.Text.RegularExpressions.Regex.IsMatch(r.C, "^[A-Z]*0*" + digits + "$") : r.C == compact)
                .OrderByDescending(r => r.C.StartsWith("PI")).ThenBy(r => r.Id.Length)
                .Select(r => r.Id).FirstOrDefault();
        }

        /// GET api/public/properties/lookup/{propertyId} — for the header "search by Property ID".
        ///   available   -> the public details
        ///   unavailable -> the ID exists but isn't public (unpublished/sold/pending): says so and nothing else
        ///   not_found   -> friendly 404
        [HttpGet("lookup/{propertyId}")]
        [EnableRateLimiting("public-lookup")]
        public async Task<IActionResult> Lookup(string propertyId)
        {
            var id = propertyId.Trim();
            if (id.Length is 0 or > 40) return NotFound(new { success = false, status = "not_found", message = "We couldn't find a property with that ID. Please check it and try again." });

            var published = await Published().FirstOrDefaultAsync(x => x.PropertyId == id);
            if (published == null && await ResolveId(Published(), id) is { } resolved) published = await Published().FirstOrDefaultAsync(x => x.PropertyId == resolved);
            if (published != null) return Ok(new { success = true, status = "available", data = await Detail(published) });

            var exists = await _db.ProductBasicInfo.AsNoTracking().AnyAsync(x => x.PropertyId == id)
                || await ResolveId(_db.ProductBasicInfo.AsNoTracking(), id) != null;
            if (exists) return Ok(new { success = false, status = "unavailable", message = "This property is not currently available." });

            return NotFound(new { success = false, status = "not_found", message = "We couldn't find a property with that ID. Please check it and try again." });
        }
    }
}
