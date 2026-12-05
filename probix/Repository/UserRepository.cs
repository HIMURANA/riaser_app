using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Auth;
using ProBix.Model.Auth;
using ProBix.Model.Master.Dto;

namespace ProBix.Repository
{
    public class UserRepository : IUserRepository
    {
        private readonly AppDbContext _db;
        private readonly IMapper _mapper;

        public UserRepository(AppDbContext db, IMapper mapper)
        {
            _db = db;
            _mapper = mapper;
        }

        public async Task<List<UserRoles>> GetAllUserRolesAsync()
        {
            // 1. Load all users
            var users = await _db.Users
                .AsNoTracking()
                .Where(u => u.IsSuper != true)
                .ToListAsync();

            var userDtos = users
                .Select(u => _mapper.Map<UserDto>(u))
                .ToList();

            // 2. Load all user roles with navigation properties
            var roles = await _db.UserRoles
                .AsNoTracking()
                .Include(r => r.Role)!.ThenInclude(x => x.Department)
                .Include(r => r.Branch)
                .ToListAsync();

            // 3. Group roles by user
            var grouped = roles
                .GroupBy(r => r.UserId)
                .ToDictionary(g => g.Key, g => g.ToList());

            // 4. Build final response
            var result = new List<UserRoles>();

            foreach (var user in userDtos)
            {
                grouped.TryGetValue(user.Id, out var userRoles);

                var roleDtos = userRoles?
                    .Select(r => new UserRoleDto
                    {
                        UserId = r.UserId,
                        RoleId = r.RoleId,
                        BranchId = r.BranchId,

                        Role = r.Role == null ? null : new RoleDto
                        {
                            Id = r.Role.Id,
                            Name = r.Role.Name!,
                            AccessLevel = r.Role.AccessLevel,
                            DepartmentId = r.Role.DepartmentId,

                            Department = r.Role.Department == null ? null : new DepartmentDto
                            {
                                Id = r.Role.Department.Id,
                                Name = r.Role.Department.Name!
                            }
                        },

                        Branch = r.Branch == null ? null : new BranchDto
                        {
                            Id = r.Branch.Id,
                            Name = r.Branch.Name!,
                            Address = r.Branch.Address
                        },

                        AssignBy = r.AssignBy,
                        AssignAt = r.AssignAt

                    }).ToList() ?? new List<UserRoleDto>();

                result.Add(new UserRoles
                {
                    User = user,
                    Roles = roleDtos
                });
            }

            return result;
        }

        public async Task<UserRole?> GetUserRolesByIdAsync(string id)
        {
            return await _db.UserRoles
                 .AsNoTracking()
                 .Where(r => r.Id.ToString() == id)
                 .Include(u => u.User)
                 .Include(r => r.Role)
                     .ThenInclude(role => role.Department)
                 .Include(r => r.Branch)
                 .FirstOrDefaultAsync();
        }

        public async Task<UserRoles?> GetUserRolesByUserIdAsync(int userId)
        {
            // 1. Load User
            var user = await _db.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
                return null;

            var userDto = _mapper.Map<UserDto>(user);

            // 2. Load User Roles With Navigation Properties
            var roles = await _db.UserRoles
                .AsNoTracking()
                .Where(r => r.UserId == userId)
                .Include(r => r.Role)
                    .ThenInclude(role => role.Department)
                .Include(r => r.Branch)
                .ToListAsync();

            if (roles.Count == 0)
            {
                // User exists but no roles
                return new UserRoles
                {
                    User = userDto,
                    Roles = new List<UserRoleDto>()
                };
            }

            // 3. Map to DTOs safely
            var roleDtos = roles.Select(r => new UserRoleDto
            {
                UserId = r.UserId,
                RoleId = r.RoleId,
                BranchId = r.BranchId,

                Role = r.Role == null ? null : new RoleDto
                {
                    Id = r.Role.Id,
                    Name = r.Role.Name ?? "",
                    AccessLevel = r.Role.AccessLevel,
                    DepartmentId = r.Role.DepartmentId,
                    Department = r.Role.Department == null ? null : new DepartmentDto
                    {
                        Id = r.Role.Department.Id,
                        Name = r.Role.Department.Name ?? ""
                    }
                },

                Branch = r.Branch == null ? null : new BranchDto
                {
                    Id = r.Branch.Id,
                    Name = r.Branch.Name ?? "",
                    Address = r.Branch.Address ?? ""
                },

                AssignBy = r.AssignBy,
                AssignAt = r.AssignAt,
            }).ToList();

            // 4. Return user + roles
            return new UserRoles
            {
                User = userDto,
                Roles = roleDtos
            };
        }

        public async Task<List<MenuPermissionDto>> GetMenuByRoleAsync(int roleId)
        {
            var data = await (
                from m in _db.Menus
                join mg in _db.MenuGroups on m.GroupId equals mg.Id
                join mp in _db.MenuPermissions.Where(x => x.RoleId == roleId)
                    on m.Id equals mp.MenuId into perm
                from p in perm.DefaultIfEmpty()
                // folders (sidebar headings) carry no permissions of their own: they are listed and then dropped below when none of their children is visible
                where p == null || p.IsRead == true || (m.ContentKey != null && m.ContentKey.StartsWith("folder_"))
                orderby mg.SerialNo, m.SerialNo
                select new
                {
                    GroupId = mg.Id,
                    GroupSerial = mg.SerialNo,
                    GroupName = mg.Name,
                    GroupIcon = mg.Icon,
                    GroupContentKey = mg.ContentKey,

                    MenuId = m.Id,
                    MenuSerial = m.SerialNo,
                    MenuName = m.Name,
                    MenuIcon = m.Icon,
                    MenuContentKey = m.ContentKey,
                    ParentId = m.ParentId,
                    RouterLink = m.Route,
                    IsMenu = m.IsMenu,

                    IsRead = p != null && p.IsRead,
                    IsWrite = p != null && p.IsWrite,
                    IsDelete = p != null && p.IsDelete,
                    IsPrint = p != null && p.IsPrint,
                    DataScope = p != null ? p.DataScope : EDataScope.All
                }
            ).ToListAsync();


            // Group by menu group
            var result = data
                .GroupBy(g => new { g.GroupId, g.GroupSerial, g.GroupName, g.GroupIcon, g.GroupContentKey })
                .Select(g => new MenuPermissionDto
                {
                    Id = g.Key.GroupId,
                    RoleId = roleId,
                    Serial = g.Key.GroupSerial,
                    Label = g.Key.GroupName ?? "",
                    Icon = g.Key.GroupIcon ?? "",
                    ContentKey = g.Key.GroupContentKey ?? "",
                    Menus = g.Select(m => new MenuItemDto
                    {
                        Id = m.MenuId,
                        Serial = m.MenuSerial,
                        Label = m.MenuName ?? "",
                        ContentKey = m.MenuContentKey ?? "",
                        Icon = m.MenuIcon ?? "",
                        RouterLink = m.RouterLink ?? "",
                        IsMenu = m.IsMenu,
                        IsRead = m.IsRead,
                        ParentId = m.ParentId,
                        IsWrite = m.IsWrite,
                        isDelete = m.IsDelete,
                        isPrint = m.IsPrint,
                        DataScope = m.DataScope.ToString().ToLowerInvariant(),

                    })
                    .OrderBy(x => x.Serial)
                    .ToList()
                })
                .OrderBy(g => g.Serial)
                .ToList();

            // a folder is shown only when something below it is
            foreach (var group in result)
            {
                bool Keep(MenuItemDto m) => !(m.ContentKey ?? "").StartsWith("folder_") || group.Menus.Any(c => c.ParentId == m.Id && Keep(c));
                group.Menus = group.Menus.Where(Keep).ToList();
            }
            result = result.Where(g => g.Menus.Count > 0).ToList();

            return result;
        }
    }
}
