using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Auth;
using ProBix.Entity.Product;
using ProBix.Model.Product.Dto;

namespace ProBix.Repository
{
    public class ProductRepository : IProductRepository
    {
        private readonly AppDbContext _context;

        public ProductRepository(AppDbContext context)
        {
            _context = context;
        }
        /// <summary>
        /// Products the caller may see (department 3 is limited to its own / its branch's products), optionally narrowed
        /// to a purpose and to the latest onboarding status. Status "All" means approved for listing and not rejected
        /// or sold out (statuses 2-8). Shared by the full list and the light picker list so both obey the same rules.
        /// </summary>
        private IQueryable<ProductBasicInfo> ScopedQuery(UserRole userRole, PurposeType? purpose, ProductOnboardStatus? status)
        {
            // Build base query
            var query = _context.ProductBasicInfo
                .AsQueryable();

            if (userRole.Role.AccessLevel == 1 && userRole?.Role?.DepartmentId == 3)
            {
                query = query.Where(p => p.DcId == userRole.UserId);
            }
            else if ((userRole.Role.AccessLevel == 2) && userRole?.Role?.DepartmentId == 3)
            {
                query = query.Where(p => p.ProductPersonId == userRole.UserId);
            }
            else if (userRole.Role.AccessLevel == 3 && userRole?.Role?.DepartmentId == 3)
            {
                query = query.Where(p => p.BranchId == userRole.BranchId);
            }

            if (purpose != null)
            {
                query = query.Where(p => p.Purpose == purpose.Value);
            }

            // Apply status filter using a single grouped subquery to get latest activity status per product
            if (status != null)
            {
                // latest status per product (only products that have activities will be present here)
                var latestStatusPerProduct = _context.Set<ProductOnboardActivity>()
                    .GroupBy(a => a.ProductId)
                    .Select(g => new
                    {
                        ProductId = g.Key,
                        Status = g.OrderByDescending(x => x.CreatedAt).FirstOrDefault().Status
                    });

                if (status == ProductOnboardStatus.All)
                {
                    query = from p in query
                            join ls in latestStatusPerProduct on p.Id equals ls.ProductId
                            where (int)ls.Status >= 2 && (int)ls.Status <= 8
                            select p;
                }
                else
                {
                    var desired = (int)status.Value;
                    query = from p in query
                            join ls in latestStatusPerProduct on p.Id equals ls.ProductId
                            where (int)ls.Status == desired
                            select p;
                }
            }

            return query;
        }

        public async Task<List<ProductPickerOptionDto>> GetProductPickerOptions(UserRole userRole, ProductOnboardStatus? status)
        {
            return await ScopedQuery(userRole, null, status)
                .AsNoTracking()
                .OrderByDescending(p => p.Id)
                .Select(p => new ProductPickerOptionDto
                {
                    Id = p.Id,
                    PropertyId = p.PropertyId,
                    HouseNo = p.HouseNo,
                    Road = p.Road,
                    AreaName = p.Area != null ? p.Area.Name : null,
                    ZoneName = p.Zone != null ? p.Zone.Name : null,
                    Size = p.Size,
                    LandSize = p.LandSize,
                    MeasurementUnitName = p.MeasurementUnit != null ? p.MeasurementUnit.Name : null,
                    Purpose = p.Purpose,
                    BranchName = p.Branch != null ? p.Branch.Name : null,
                })
                .ToListAsync();
        }

        public async Task<List<ProductBasicInfoDto>> GetProductBasicInfo(UserRole userRole, PurposeType? purpose, ProductOnboardStatus? status, string? dcId, string? branch, string? productPerson)
        {
            var query = ScopedQuery(userRole, purpose, status);

            if (!string.IsNullOrWhiteSpace(dcId))
            {
                query = query.Where(p => p.DcId.ToString() == dcId);
            }

            if (!string.IsNullOrWhiteSpace(branch) && string.IsNullOrWhiteSpace(productPerson))
            {
                query = query.Where(p => p.BranchId.ToString() == branch);
            }

            if (!string.IsNullOrWhiteSpace(productPerson))
            {
                query = query.Where(p => p.ProductPersonId.ToString() == productPerson);
            }

            // Final projection: compute lastStatus once here and include activities if needed
            var products = await query
                .Select(p => new ProductBasicInfoDto
                {
                    Id = p.Id,
                    PropertyId = p.PropertyId,
                    Referrer = p.Referrer,
                    ReferrerName = p.ReferrerName,
                    ReferrerPhone = p.ReferrerPhone,
                    SellerName = p.SellerName,
                    SellerPhone = p.SellerPhone,
                    Purpose = p.Purpose,
                    ProductType = p.ProductType,
                    PropertyTypeId = p.PropertyTypeId,
                    PropertyTypeName = p.PropertyType != null
                        ? (p.PropertyType.PropertyCategory + " " + p.PropertyType.Name)
                        : null,
                    CityId = p.CityId,
                    CityName = p.City != null ? p.City.Name : null,
                    AreaId = p.AreaId,
                    AreaName = p.Area != null ? p.Area.Name : null,
                    ZoneId = p.ZoneId,
                    ZoneName = p.Zone != null ? p.Zone.Name : null,
                    Road = p.Road,
                    HouseNo = p.HouseNo,
                    Size = p.Size,
                    AskingPrice = p.AskingPrice,
                    ServiceCharge = p.ServiceCharge,
                    MeasurementUnitId = p.MeasurementUnitId,
                    MeasurementUnitName = p.MeasurementUnit != null
                        ? p.MeasurementUnit.Name
                        : null,
                    LandSize = p.LandSize,
                    landMouUnitId = p.landMouUnitId,
                    Facing = p.Facing,
                    RoadSize = p.RoadSize,
                    BedRoom = p.BedRoom,
                    BathRoom = p.BathRoom,
                    ServantRoom = p.ServantRoom,
                    ServantBath = p.ServantBath,
                    Balcony = p.Balcony,
                    Parking = p.Parking,
                    TitasGas = p.TitasGas,
                    NoOfElevator = p.NoOfElevator,
                    ElectricityBackup = p.ElectricityBackup,
                    BuildingStoried = p.BuildingStoried,
                    UnitPerFloor = p.UnitPerFloor,
                    AvailableFloor = p.AvailableFloor,
                    AvailableUnit = p.AvailableUnit,
                    OwnershipType = p.OwnershipType,
                    HandoverYear = p.HandoverYear,
                    DeveloperId = p.DeveloperId,
                    DeveloperName = p.DeveloperCompany != null
                        ? p.DeveloperCompany.Name
                        : null,
                    ConstructionStatus = p.ConstructionStatus,
                    IsOccupied = p.IsOccupied,
                    RegistrationStatus = p.RegistrationStatus,
                    Remarks = p.Remarks,
                    CreatedAt = p.CreatedAt,
                    DcId = p.DcId,
                    DcName = p.Dc != null ? p.Dc.Name : null,
                    BranchId = p.BranchId,
                    BranchName = p.Branch != null ? p.Branch.Name : null,
                    // compute lastStatus once using the navigation collection
                    lastStatus = p.ProductOnboardActivities.OrderByDescending(a => a.CreatedAt).FirstOrDefault(),
                    Activities = p.ProductOnboardActivities
                })
                .OrderByDescending(p => p.Id)
                .ToListAsync();

            return products;
        }

        public async Task<ProductBasicInfoDto?> GetProductBasicInfoById(int id)
        {
            return await _context.ProductBasicInfo
                .Where(p => p.Id == id)
                .Select(p => new ProductBasicInfoDto
                {
                    Id = p.Id,
                    PropertyId = p.PropertyId,
                    Referrer = p.Referrer,
                    ReferrerName = p.ReferrerName,
                    ReferrerPhone = p.ReferrerPhone,
                    SellerName = p.SellerName,
                    SellerPhone = p.SellerPhone,
                    Purpose = p.Purpose,
                    ProductType = p.ProductType,
                    PropertyTypeId = p.PropertyTypeId,
                    PropertyTypeName = p.PropertyType != null
                        ? (p.PropertyType.PropertyCategory + " " + p.PropertyType.Name)
                        : null,
                    CityId = p.CityId,
                    CityName = p.City != null ? p.City.Name : null,
                    AreaId = p.AreaId,
                    AreaName = p.Area != null ? p.Area.Name : null,
                    ZoneId = p.ZoneId,
                    ZoneName = p.Zone != null ? p.Zone.Name : null,
                    Road = p.Road,
                    HouseNo = p.HouseNo,
                    Size = p.Size,
                    AskingPrice = p.AskingPrice,
                    ServiceCharge = p.ServiceCharge,
                    MeasurementUnitId = p.MeasurementUnitId,
                    MeasurementUnitName = p.MeasurementUnit != null
                        ? p.MeasurementUnit.Name
                        : null,
                    LandSize = p.LandSize,
                    landMouUnitId = p.landMouUnitId,
                    Facing = p.Facing,
                    RoadSize = p.RoadSize,
                    BedRoom = p.BedRoom,
                    BathRoom = p.BathRoom,
                    ServantRoom = p.ServantRoom,
                    ServantBath = p.ServantBath,
                    Balcony = p.Balcony,
                    Parking = p.Parking,
                    TitasGas = p.TitasGas,
                    NoOfElevator = p.NoOfElevator,
                    ElectricityBackup = p.ElectricityBackup,
                    BuildingStoried = p.BuildingStoried,
                    UnitPerFloor = p.UnitPerFloor,
                    AvailableFloor = p.AvailableFloor,
                    AvailableUnit = p.AvailableUnit,
                    OwnershipType = p.OwnershipType,
                    HandoverYear = p.HandoverYear,
                    DeveloperId = p.DeveloperId,
                    DeveloperName = p.DeveloperCompany != null
                        ? p.DeveloperCompany.Name
                        : null,
                    ConstructionStatus = p.ConstructionStatus,
                    IsOccupied = p.IsOccupied,
                    RegistrationStatus = p.RegistrationStatus,
                    Remarks = p.Remarks,
                    CreatedAt = p.CreatedAt,
                    DcId = p.DcId,
                    DcName = p.Dc != null ? p.Dc.Name : null,
                    lastStatus = p.ProductOnboardActivities.OrderByDescending(a => a.CreatedAt).FirstOrDefault(),
                    Activities = p.ProductOnboardActivities
                })
                .FirstOrDefaultAsync();
        }
    }
}
