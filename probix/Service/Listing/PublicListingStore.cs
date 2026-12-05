using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity;
using ProBix.Entity.Product;

namespace ProBix.Service.Listing
{
    public interface IPublicListingStore
    {
        /// The current snapshot (built on first use, then refreshed in the background).
        ValueTask<ListingSnapshot> GetAsync(CancellationToken ct = default);
        /// Rebuilds only if the data changed (cheap stamp check). <paramref name="force"/> rebuilds regardless.
        Task<bool> RefreshAsync(bool force, CancellationToken ct = default);
        /// Ask for a rebuild on the next refresh tick (call after publishing / editing a property).
        void Invalidate();
    }

    /// Search-optimised copy of every published property, held in memory.
    ///
    /// Why: the live schema keeps price, media, amenities and the "is it published" decision in separate tables, and size / bedrooms are
    /// free text. Answering a search straight from SQL means a sub-query per row plus in-memory parsing. Here that work is done ONCE per
    /// change (about 8 set-based queries), after which every search is a filter over an array: sub-millisecond for thousands of listings,
    /// no database round-trip, and the database is protected from public traffic. The stamp check runs every minute and is ~7 tiny queries.
    public sealed class PublicListingStore : IPublicListingStore
    {
        private static readonly ProductOnboardStatus[] ReleaseDecisions =
        {
            ProductOnboardStatus.ApproveOnboard, ProductOnboardStatus.RejectOnboard, ProductOnboardStatus.RejectListing, ProductOnboardStatus.SoldOut
        };

        private static readonly Dictionary<string, Func<ProductFeature, bool>> FeatureFlags = new()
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

        private readonly IServiceScopeFactory _scopes;
        private readonly ILogger<PublicListingStore> _log;
        private readonly SemaphoreSlim _gate = new(1, 1);
        private volatile ListingSnapshot _snapshot = ListingSnapshot.Empty;
        private volatile bool _invalidated;

        public PublicListingStore(IServiceScopeFactory scopes, ILogger<PublicListingStore> log)
        {
            _scopes = scopes;
            _log = log;
        }

        public void Invalidate() => _invalidated = true;

        public async ValueTask<ListingSnapshot> GetAsync(CancellationToken ct = default)
        {
            if (_snapshot.Version.Length == 0) await RefreshAsync(true, ct);
            return _snapshot;
        }

        public async Task<bool> RefreshAsync(bool force, CancellationToken ct = default)
        {
            await _gate.WaitAsync(ct);
            try
            {
                using var scope = _scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                var stamp = await StampAsync(db, ct);
                if (!force && !_invalidated && stamp == _snapshot.Version) return false;

                var started = DateTime.UtcNow;
                var items = await BuildAsync(db, ct);
                _snapshot = new ListingSnapshot { Items = items, BuiltAtUtc = DateTime.UtcNow, Version = stamp };
                _invalidated = false;
                _log.LogInformation("Public listing snapshot rebuilt: {Count} properties in {Ms} ms", items.Length, (DateTime.UtcNow - started).TotalMilliseconds);
                return true;
            }
            finally
            {
                _gate.Release();
            }
        }

        // ---- change detection --------------------------------------------------------------------------------------------------

        private static async Task<string> StampOf<T>(IQueryable<T> q, CancellationToken ct) where T : BaseEntity
        {
            var s = await q.AsNoTracking().GroupBy(_ => 1).Select(g => new { C = g.Count(), I = g.Max(x => x.Id), U = g.Max(x => x.UpdatedAt ?? x.CreatedAt) }).FirstOrDefaultAsync(ct);
            return s == null ? "0" : $"{s.C}.{s.I}.{s.U}";
        }

        private static async Task<string> StampAsync(AppDbContext db, CancellationToken ct) =>
            string.Join("|", new[]
            {
                await StampOf(db.ProductBasicInfo, ct), await StampOf(db.ProductOnboardActivities, ct), await StampOf(db.ProductPrice, ct),
                await StampOf(db.ProductImageVideo, ct), await StampOf(db.ProductFeature, ct), await StampOf(db.PropertyType, ct),
                await StampOf(db.Areas, ct), await StampOf(db.Zones, ct), await StampOf(db.Cities, ct), await StampOf(db.MeasurementUnits, ct),
            });

        // ---- build -------------------------------------------------------------------------------------------------------------

        private static decimal? Num(string? s) =>
            decimal.TryParse((s ?? "").Replace(",", "").Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var d) ? d : null;

        public static string Slug(string? title, string? type, PurposeType purpose, string? area, string propertyId)
        {
            var fallback = string.Join(" ", new[] { type, purpose switch { PurposeType.Rent => "for rent", PurposeType.Land => "land for sale", _ => "for sale" }, area == null ? null : $"in {area}" }.Where(x => !string.IsNullOrWhiteSpace(x)));
            var source = string.IsNullOrWhiteSpace(title) ? fallback : title!;
            var normalized = source.Normalize(NormalizationForm.FormD);
            var ascii = new string(normalized.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark && c < 128).ToArray());
            var slug = Regex.Replace(ascii.ToLowerInvariant().Replace("&", " and "), "[^a-z0-9]+", "-").Trim('-');
            if (slug.Length == 0) slug = Regex.Replace(propertyId.ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');
            return slug.Length > 120 ? slug[..120].TrimEnd('-') : slug;
        }

        private static async Task<ListingItem[]> BuildAsync(AppDbContext db, CancellationToken ct)
        {
            // 1) published = the latest release decision per property is "approved + published"
            var decisions = await db.ProductOnboardActivities.AsNoTracking()
                .Where(a => ReleaseDecisions.Contains(a.Status))
                .Select(a => new { a.ProductId, a.Status, a.IsPublished, a.CreatedAt, a.Id })
                .ToListAsync(ct);
            var ids = decisions.GroupBy(d => d.ProductId)
                .Select(g => g.OrderByDescending(d => d.CreatedAt).ThenByDescending(d => d.Id).First())
                .Where(d => d.Status == ProductOnboardStatus.ApproveOnboard && d.IsPublished == true)
                .Select(d => d.ProductId).ToList();
            if (ids.Count == 0) return Array.Empty<ListingItem>();

            // 2) the properties themselves (one projection, joined master data)
            var rows = await db.ProductBasicInfo.AsNoTracking()
                .Where(p => ids.Contains(p.Id) && p.PropertyId != null && p.PropertyId != "")
                .Select(p => new
                {
                    p.Id, p.PropertyId, p.Title, p.Purpose,
                    p.PropertyTypeId, TypeName = p.PropertyType!.Name, Category = p.PropertyType.PropertyCategory, IsLand = p.PropertyType.IsLand,
                    p.CityId, City = p.City!.Name, CityBn = p.City.NameBn,
                    p.AreaId, Area = p.Area!.Name, AreaBn = p.Area.NameBn,
                    p.ZoneId, Zone = p.Zone != null ? p.Zone.Name : null, ZoneBn = p.Zone != null ? p.Zone.NameBn : null,
                    p.Size, p.LandSize, p.MeasurementUnitId, p.landMouUnitId,
                    p.BedRoom, p.BathRoom, p.Balcony, p.Parking, p.Facing, p.AvailableFloor, p.ConstructionStatus, p.HandoverYear, p.TitasGas,
                    p.DeveloperId, Developer = p.DeveloperCompany != null ? p.DeveloperCompany.Name : null,
                    p.CreatedAt, p.UpdatedAt,
                }).ToListAsync(ct);
            var found = rows.Select(r => r.Id).ToHashSet();

            // 3) latest price, media, amenities, units: set-based, grouped in memory
            var prices = (await db.ProductPrice.AsNoTracking().Where(x => found.Contains(x.PropertyId)).Select(x => new { x.PropertyId, x.Id, x.OfferPrice }).ToListAsync(ct))
                .GroupBy(x => x.PropertyId).ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.Id).First().OfferPrice);

            var media = (await db.ProductImageVideo.AsNoTracking()
                    .Where(i => found.Contains(i.PropertyId) && (i.MediaType == FileType.Thumbnail || i.MediaType == FileType.Image || i.MediaType == FileType.Video))
                    .Select(i => new { i.PropertyId, i.MediaType, i.Url, i.Sort, i.Id }).ToListAsync(ct))
                .GroupBy(i => i.PropertyId).ToDictionary(g => g.Key, g => g.ToList());

            var features = (await db.ProductFeature.AsNoTracking().Where(f => found.Contains(f.PropertyId)).ToListAsync(ct))
                .GroupBy(f => f.PropertyId).ToDictionary(g => g.Key, g => g.OrderByDescending(f => f.Id).First());

            var units = await db.MeasurementUnits.AsNoTracking().ToDictionaryAsync(u => u.Id, ct);

            var items = new List<ListingItem>(rows.Count);
            foreach (var r in rows)
            {
                prices.TryGetValue(r.Id, out var price);
                media.TryGetValue(r.Id, out var m);
                features.TryGetValue(r.Id, out var feature);

                var useLand = r.Purpose == PurposeType.Land || string.IsNullOrWhiteSpace(r.Size);
                var sizeValue = Num(useLand ? r.LandSize : r.Size);
                units.TryGetValue(useLand ? r.landMouUnitId : (r.MeasurementUnitId ?? 0), out var unit);
                decimal? sqft = sizeValue != null && unit != null ? AreaUnits.ToSqft(unit.Name, unit.ShortName, sizeValue.Value) : null;

                ulong mask = 0;
                if (feature != null)
                    foreach (var (key, flag) in FeatureFlags)
                        if (flag(feature) && ListingAmenities.TryBit(key, out var b)) mask |= b;
                if (r.TitasGas == true && ListingAmenities.TryBit("gas", out var gasBit)) mask |= gasBit;
                var parkingCount = Num(r.Parking);
                var hasParking = parkingCount is > 0 || (!string.IsNullOrWhiteSpace(r.Parking) && r.Parking != "0" && !r.Parking.Equals("no", StringComparison.OrdinalIgnoreCase));
                if (hasParking && ListingAmenities.TryBit("car_parking", out var parkBit)) mask |= parkBit;

                var images = (m ?? new()).Where(x => x.MediaType != FileType.Video)
                    .OrderBy(x => x.MediaType == FileType.Thumbnail ? 0 : 1).ThenBy(x => x.Sort ?? int.MaxValue).ThenBy(x => x.Id)
                    .Select(x => x.Url).Where(MediaValues.IsUsable).Distinct().Take(12).ToArray();
                var video = (m ?? new()).Where(x => x.MediaType == FileType.Video).OrderBy(x => x.Sort ?? int.MaxValue).ThenBy(x => x.Id).Select(x => x.Url).FirstOrDefault(MediaValues.IsVideo);

                var purposeWords = r.Purpose switch { PurposeType.Sell => "sale buy sell", PurposeType.Rent => "rent", _ => "land plot sale" };
                items.Add(new ListingItem
                {
                    Id = r.Id, PropertyId = r.PropertyId!, Slug = Slug(r.Title, r.TypeName, r.Purpose, r.Area, r.PropertyId!), Title = r.Title, Purpose = r.Purpose,
                    TypeId = r.PropertyTypeId, TypeName = r.TypeName, Category = r.Category, IsLandType = r.IsLand,
                    CityId = r.CityId, City = r.City, CityBn = r.CityBn, AreaId = r.AreaId, Area = r.Area, AreaBn = r.AreaBn,
                    ZoneId = r.ZoneId, Zone = r.Zone, ZoneBn = r.ZoneBn,
                    Price = price > 0 ? price : null,
                    SizeValue = sizeValue, SizeUnit = unit?.ShortName ?? unit?.Name, SizeUnitBn = unit?.ShortNameBn ?? unit?.NameBn, SizeSqft = sqft,
                    Bedrooms = Num(r.BedRoom) is { } bd ? (int)bd : null, Bathrooms = Num(r.BathRoom) is { } bt ? (int)bt : null,
                    Balconies = Num(r.Balcony) is { } bc ? (int)bc : null,
                    Parking = parkingCount is { } pc ? (int)pc : hasParking ? 1 : null,
                    Facing = string.IsNullOrWhiteSpace(r.Facing) ? null : r.Facing, Floor = r.AvailableFloor,
                    Condition = r.ConstructionStatus, HandoverYear = string.IsNullOrWhiteSpace(r.HandoverYear) ? null : r.HandoverYear,
                    DeveloperId = r.DeveloperId, Developer = r.Developer,
                    Amenities = mask, Images = images, Video = video,
                    CreatedAt = r.CreatedAt, UpdatedAt = r.UpdatedAt ?? r.CreatedAt,
                    SearchText = string.Join(' ', new[] { r.PropertyId, r.Title, r.TypeName, r.Area, r.AreaBn, r.Zone, r.ZoneBn, r.City, r.CityBn, r.Developer, purposeWords }
                        .Where(s => !string.IsNullOrWhiteSpace(s))).ToLowerInvariant(),
                });
            }
            return items.ToArray();
        }
    }

    /// Keeps the snapshot fresh: builds at start-up, then checks the change stamp every 45 seconds.
    public sealed class PublicListingRefreshService : BackgroundService
    {
        private readonly IPublicListingStore _store;
        private readonly ILogger<PublicListingRefreshService> _log;

        public PublicListingRefreshService(IPublicListingStore store, ILogger<PublicListingRefreshService> log)
        {
            _store = store;
            _log = log;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // let the app finish starting (migrations / seeders) before the first build
            try { await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken); } catch (OperationCanceledException) { return; }
            while (!stoppingToken.IsCancellationRequested)
            {
                try { await _store.RefreshAsync(false, stoppingToken); }
                catch (OperationCanceledException) { return; }
                catch (Exception ex) { _log.LogWarning(ex, "Public listing refresh failed; keeping the previous snapshot"); }
                try { await Task.Delay(TimeSpan.FromSeconds(45), stoppingToken); } catch (OperationCanceledException) { return; }
            }
        }
    }
}
