using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using ProBix.Data;
using ProBix.Entity.Auth;
using ProBix.Entity.Lead;
using ProBix.Entity.Product;
using ProBix.Model.Master.Dto;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;
public class MasterDataCacheService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IMemoryCache _cache;
    private const string CacheKey = "master_init_v1";
    private const string DashboardCacheKey = "dashboard_v1";
    private readonly MemoryCacheEntryOptions _cacheOptions = new()
    {
        Priority = CacheItemPriority.High
    };

    public MasterDataCacheService(IServiceProvider serviceProvider, IMemoryCache cache)
    {
        _serviceProvider = serviceProvider;
        _cache = cache;
    }

    public async Task<MasterDataDto> GetMasterDataAsync()
    {
        if (_cache.TryGetValue(CacheKey, out MasterDataDto? cached))
            return cached;

        var dto = await BuildMasterInitAsync();
        _cache.Set(CacheKey, dto, _cacheOptions);
        return dto;
    }

    public async Task<DashboardDataDto> GetDashboardDataAsync(UserRole userRole)
    {
        //if (_cache.TryGetValue(DashboardCacheKey, out DashboardDataDto? cached))
        //    return cached;

        var dto = await BuildDashboardDataAsync(userRole);
        //_cache.Set(DashboardCacheKey, dto, _cacheOptions);
        return dto;
    }

    public async Task RefreshCacheAsync()
    {
        var dto = await BuildMasterInitAsync();
        _cache.Set(CacheKey, dto, _cacheOptions);
    }

    public async Task RefreshDashboardCacheAsync(UserRole userRole)
    {
        var dto = await BuildDashboardDataAsync(userRole);
        _cache.Set(DashboardCacheKey, dto, _cacheOptions);
    }

    private async Task<MasterDataDto> BuildMasterInitAsync()
    {
        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        try
        {
            // Sequential queries to avoid threading issues
            var areas = await db.Areas.AsNoTracking()
                .Select(a => new AreaDto
                {
                    Id = a.Id,
                    Name = a.Name,
                    NameBn = a.NameBn,
                    ContentKey = a.ContentKey,
                    SerialNo = a.SerialNo,
                    ImageUrl = a.ImageUrl,
                    CityId = a.CityId
                }).ToListAsync();

            var branches = await db.Branches.AsNoTracking()
                .Select(b => new BranchDto
                {
                    Id = b.Id,
                    Name = b.Name,
                    Address = b.Address
                }).OrderByDescending(b=> b.Id).ToListAsync();

            var cities = await db.Cities.AsNoTracking()
                .Select(c => new CityDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    NameBn = c.NameBn,
                    ContentKey = c.ContentKey,
                    ImageUrl = c.ImageUrl,
                    DistrictId = c.DistrictId
                }).ToListAsync();

            var departments = await db.Departments.AsNoTracking()
                .Select(d => new DepartmentDto
                {
                    Id = d.Id,
                    Name = d.Name
                }).ToListAsync();

            var developerCompanies = await db.DeveloperCompanies.AsNoTracking()
                .Select(c => new DeveloperCompanyDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    NameBn = c.NameBn,
                    SerialNo = c.SerialNo
                }).ToListAsync();

            var measurementUnits = await db.MeasurementUnits.AsNoTracking()
                .Select(c => new MeasurementUnitDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    ShortName = c.ShortName,
                    NameBn = c.NameBn,
                    ShortNameBn = c.ShortNameBn,
                    ForLand = c.ForLand,
                    IsDefault = c.IsDefault
                }).ToListAsync();

            var zones = await db.Zones.AsNoTracking()
                .Select(c => new ZoneDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    NameBn = c.NameBn,
                    SerialNo = c.SerialNo,
                    ImageUrl = c.ImageUrl,
                    AreaId = c.AreaId
                }).ToListAsync();

            var propertyTypes = await db.PropertyType.AsNoTracking()
               .Select(p => new PropertyTypeDto
               {
                   Id = p.Id,
                   Name = p.Name,
                   PropertyCategory = p.PropertyCategory,
                   IsLand = p.IsLand
               }).ToListAsync();

            return new MasterDataDto
            {
                Areas = areas,
                Branches = branches,
                Cities = cities,
                Departments = departments,
                DeveloperCompanies = developerCompanies,
                MeasurementUnits = measurementUnits,
                Zones = zones,
                PropertyTypes = propertyTypes,
                RetrievedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                Version = Guid.NewGuid().ToString("N")
            };
        }
        catch (Exception ex)
        {
            // Log error if needed
            throw new InvalidOperationException("Failed to build master data", ex);
        }
    }

    private async Task<DashboardDataDto> BuildDashboardDataAsync(UserRole userRole)
    {
        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        try
        {
            // Sequential queries to avoid threading issues

            IQueryable<LeadFollowUp>? leadFollowUpsQuery = null;
            IQueryable<LeadQueryDto>? leadQuery = null;

            //if (userRole.Role.DepartmentId != 3)
            //{
                leadFollowUpsQuery = db.LeadFollowUp.Include(f => f.Lead).ThenInclude(l=> l.ClientInformation).Include(x=> x.Lead.ClientRequirment).AsNoTracking().Where(l => l.IsCompleted == false);

                if (userRole?.Role?.AccessLevel == 1 && userRole.Role.DepartmentId == 2)
                    leadFollowUpsQuery = leadFollowUpsQuery.Where(l => l.CreatedBy == userRole.UserId);

                leadQuery = db.Leads
               .AsNoTracking()
               .Select(l => new LeadQueryDto
               {
                   Lead = l,
                   LeadActivities = l.leadActivities,
                   LatestActivity = l.leadActivities
                       .OrderByDescending(a => a.CreatedAt)
                       .FirstOrDefault(),
                   Assign = l.leadActivities
                       .Where(a => a.AssignTo != null && (a.Status == LeadActivityStatus.Assign || a.Status == LeadActivityStatus.Transfer))
                       .OrderByDescending(a => a.CreatedAt)
                       .FirstOrDefault(),
               });
                // 🔐 Role based filtering
                if (userRole?.Role.AccessLevel == 1 && userRole.Role.DepartmentId == 4)
                    leadQuery = leadQuery.Where(x => x.Lead.CreatedBy == userRole.UserId);

                if (userRole?.Role.AccessLevel == 1 && userRole.Role.DepartmentId == 2)
                    // A lead whose follow-up deadline was missed is taken off the seller's panel.
                    leadQuery = leadQuery.Where(x => x.Assign != null && x.Assign.AssignTo == userRole.UserId
                        && !db.LeadFollowUpSla
                            .Where(s => s.LeadId == x.Lead.Id)
                            .OrderByDescending(s => s.AssignedAt)
                            .Select(s => s.Status == ELeadFollowUpSlaStatus.Missed)
                            .FirstOrDefault());
            //}

            IQueryable<ProductFollowUp>? productFollowUpsQuery = null;

            productFollowUpsQuery = db.ProductFollowUp
                .Include(f => f.Product)
                    .ThenInclude(p => p!.ProductOnboardActivities)
                .AsNoTracking()
                .Where(p => p.isCompleted == false);

            var productQuery = db.ProductBasicInfo
                .Include(p => p.ProductOnboardActivities)
                .AsQueryable();

            if (userRole?.Role.AccessLevel == 1 && userRole?.Role?.DepartmentId == 3)
            {
                productQuery = productQuery.Where(p => p.DcId == userRole.UserId);
            }
            else if (userRole?.Role.AccessLevel == 2 && userRole?.Role?.DepartmentId == 3)
            {
                productFollowUpsQuery = productFollowUpsQuery.Where(l => l.CreatedBy == userRole.UserId);
                productQuery = productQuery.Where(p => p.ProductPersonId == userRole.UserId);
            }
            else if (userRole?.Role.AccessLevel == 3 && userRole?.Role?.DepartmentId == 3)
            {
                productQuery = productQuery.Where(p => p.BranchId == userRole.BranchId);
            }

            var totalProduct = productQuery.Where(p =>
                        p.ProductOnboardActivities
                            .OrderByDescending(a => a.CreatedAt)
                            .FirstOrDefault() != null &&
                        p.ProductOnboardActivities
                            .OrderByDescending(a => a.CreatedAt)
                            .FirstOrDefault()!.Status == ProductOnboardStatus.ApproveForListing).Count();

            var onboardProduct = productQuery.Where(p =>
                       p.ProductOnboardActivities
                           .OrderByDescending(a => a.CreatedAt)
                           .FirstOrDefault() != null &&
                       p.ProductOnboardActivities
                           .OrderByDescending(a => a.CreatedAt)
                           .FirstOrDefault()!.Status == ProductOnboardStatus.ApproveOnboard).Count();

            var soldOutProduct = productQuery.Where(p =>
                       p.ProductOnboardActivities
                           .OrderByDescending(a => a.CreatedAt)
                           .FirstOrDefault() != null &&
                       p.ProductOnboardActivities
                           .OrderByDescending(a => a.CreatedAt)
                           .FirstOrDefault()!.Status == ProductOnboardStatus.SoldOut).Count();

            var activLead = leadQuery.Where(x =>
                       x.LatestActivity != null &&
                       (x.LatestActivity.Status == LeadActivityStatus.Transfer ||
                       (((int)x.LatestActivity.Status) >= 3 &&
                        ((int)x.LatestActivity.Status) < 8))).Count();

            var prospectLead = leadQuery.Where(x => x.LatestActivity != null && x.LatestActivity.Status == LeadActivityStatus.Prospect).Count();
            var highProspectLead = leadQuery.Where(x => x.LatestActivity != null && x.LatestActivity.Status == LeadActivityStatus.HighProspect).Count();
            var junkLead = leadQuery.Where(x => x.LatestActivity != null && x.LatestActivity.Status == LeadActivityStatus.Junk).Count();

            var sold = leadQuery.Where(x => x.LatestActivity != null 
            && (x.LatestActivity.Status == LeadActivityStatus.Token 
            || x.LatestActivity.Status == LeadActivityStatus.Registration)).Count();

            var productFollowUps = productFollowUpsQuery?.ToList() ?? new List<ProductFollowUp>();
            foreach (var followUp in productFollowUps)
            {
                var latestActivity = followUp.Product?.ProductOnboardActivities?
                    .OrderByDescending(a => a.CreatedAt)
                    .FirstOrDefault();
                followUp.CurrentStage = latestActivity?.Status;
                followUp.CurrentStageLabel = latestActivity?.Status switch
                {
                    ProductOnboardStatus.DataCollect => "Data collect",
                    ProductOnboardStatus.ApproveForListing => "Listing",
                    ProductOnboardStatus.AddFeatureAndAmenities => "Amenities",
                    ProductOnboardStatus.AddPricingAndCommission => "Price & commission",
                    ProductOnboardStatus.VisualDone => "Pictures / video",
                    ProductOnboardStatus.MouDone => "MOU",
                    ProductOnboardStatus.OnboardRequest => "Onboard request",
                    ProductOnboardStatus.ApproveOnboard => "Onboarded",
                    ProductOnboardStatus.RejectListing => "Listing rejected",
                    ProductOnboardStatus.RejectOnboard => "Onboard rejected",
                    ProductOnboardStatus.SoldOut => "Sold out",
                    _ => null
                };
            }

            return new DashboardDataDto
            {
                LeadFollowUps = leadFollowUpsQuery?.ToList(),
                ProductFollowUps = productFollowUps,
                TotalProduct = totalProduct,
                OnboardProduct = onboardProduct,
                SoldOutProduct = soldOutProduct,
                ActiveLead = activLead,
                ProspectLead = prospectLead,
                HighProspectLead = highProspectLead,
                JunkLead = junkLead,
                Sold = sold,
                RetrievedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                Version = Guid.NewGuid().ToString("N")
            };
        }
        catch (Exception ex)
        {
            // Log error if needed
            throw new InvalidOperationException("Failed to build master data", ex);
        }
    }
}

public class LeadQueryDto
{
    public Lead Lead { get; set; } = null!;
    public ICollection<LeadActivity> LeadActivities { get; set; } = new List<LeadActivity>();
    public LeadActivity? LatestActivity { get; set; }
    public LeadActivity? Assign { get; set; }
}
