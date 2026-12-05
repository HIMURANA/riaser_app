using ProBix.Entity.Lead;
using ProBix.Entity.Master;
using ProBix.Entity.Product;

namespace ProBix.Model.Master.Dto
{
    public class AreaDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string NameBn { get; set; } = string.Empty;
        public string? ContentKey { get; set; }
        public int SerialNo { get; set; }
        public string? ImageUrl { get; set; }
        public int CityId { get; set; }
    }

    public class BranchDto
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public string? Address { get; set; }
    }

    public class CityDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string NameBn { get; set; } = string.Empty;
        public string? ContentKey { get; set; }
        public string? ImageUrl { get; set; }
        public int? DistrictId { get; set; }
    }

    public class DepartmentDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    public class DeveloperCompanyDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string NameBn { get; set; } = string.Empty;
        public int SerialNo { get; set; }
    }

    public class MeasurementUnitDto
    {
        public int Id { get; set; }

        public string? Name { get; set; }

        public string? ShortName { get; set; }

        public string? NameBn { get; set; }

        public string? ShortNameBn { get; set; }

        public bool ForLand { get; set; } = false;

        public bool IsDefault { get; set; } = false;
    }

    public class ZoneDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string NameBn { get; set; } = string.Empty;

        public int SerialNo { get; set; }

        public string? ImageUrl { get; set; }

        public int AreaId { get; set; }
    }

    public class PropertyTypeDto
    {
        public int Id { get; set; }   // assuming BaseEntity has Id

        public string Name { get; set; } = string.Empty;

        public PropertyCategory PropertyCategory { get; set; }

        public bool IsLand { get; set; }
    }

    public class MasterDataDto
    {
        public List<AreaDto> Areas { get; set; } = new();
        public List<BranchDto> Branches { get; set; } = new();
        public List<CityDto> Cities { get; set; } = new();
        public List<DepartmentDto> Departments { get; set; } = new();
        public List<DeveloperCompanyDto> DeveloperCompanies { get; set; } = new();
        public List<MeasurementUnitDto> MeasurementUnits { get; set; } = new();
        public List<ZoneDto> Zones { get; set; } = new();
        public List<PropertyTypeDto> PropertyTypes { get; set; } = new();
        public long RetrievedAt { get; set; } = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        public string? Version { get; set; }
    }


    public class DashboardDataDto
    {
        public List<LeadFollowUp>? LeadFollowUps { get; set; }
        public List<ProductFollowUp>? ProductFollowUps { get; set; }
        public int TotalProduct { get; set; }
        public int OnboardProduct { get; set; }
        public int SoldOutProduct { get; set; }
        public int ActiveLead { get; set; }
        public int ProspectLead { get; set; }
        public int HighProspectLead { get; set; }
        public int JunkLead { get; set; }
        public int Sold { get; set; }

        public long RetrievedAt { get; set; } = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        public string? Version { get; set; }
    }

    public class RoleDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public int AccessLevel { get; set; }
        public int? DepartmentId { get; set; }
        public DepartmentDto Department { get; set; } = null!;
    }

    public class UserRoleDto
    {
        public int UserId { get; set; }
        public int RoleId { get; set; }
        public RoleDto Role { get; set; } = null!;
        public int? BranchId { get; set; }
        public BranchDto Branch { get; set; } = null!;
        public int? AssignBy { get; set; }
        public long? AssignAt { get; set; }
    }

    public class UserDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public bool IsSuper { get; set; }
        public string? EmployeeId { get; set; }
        public string? ImgUrl { get; set; }
        public bool? IsActive { get; set; }
        public long? Dob { get; set; }
        public long? JoiningDate { get; set; }
        public string? AlternativePhone { get; set; }
        public string? Address { get; set; }
        public bool IsProfileVerified { get; set; }
        public int? ProfileVerifiedBy { get; set; }
        public long? ProfileVerifiedAt { get; set; }
    }

    public class UserRoles
    {
        public UserDto User { get; set; } = null!;
        public List<UserRoleDto> Roles { get; set; } = new List<UserRoleDto>();
    }
}
