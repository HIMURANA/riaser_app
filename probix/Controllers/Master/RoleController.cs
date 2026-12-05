using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Auth;
using ProBix.Repository;
using ProBix.Service;
using ProBix.Service.Access;
using System.Text.Json.Serialization;

namespace ProBix.Controllers.Master
{
    /// Roles are data: create, rename, re-department and delete them here (content key role_management), then set what they may
    /// do in the Role Permission screen. Access level and department are descriptive (lists, reports); no access decision reads them.
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class RoleController : ControllerBase
    {
        private readonly IMapper _mapper;
        private readonly IRepository<Role> _roleRepository;
        private readonly MasterDataCacheService _cacheService;
        private readonly AppDbContext _db;
        private readonly IMenuPermissionChecker _permissions;

        public RoleController(IMapper mapper, IRepository<Role> roleRepository, MasterDataCacheService cacheService, AppDbContext db, IMenuPermissionChecker permissions)
        {
            _mapper = mapper;
            _roleRepository = roleRepository;
            _cacheService = cacheService;
            _db = db;
            _permissions = permissions;
        }

        public class RoleSaveRequest
        {
            [JsonPropertyName("id")] public int? Id { get; set; }
            [JsonPropertyName("name")] public string? Name { get; set; }
            [JsonPropertyName("department_id")] public int? DepartmentId { get; set; }
            [JsonPropertyName("access_level")] public int? AccessLevel { get; set; }
            /// Create only: start with the same permissions (flags and data scope) as this role; otherwise everything is off.
            [JsonPropertyName("copy_from_role_id")] public int? CopyFromRoleId { get; set; }
        }

        [HttpGet()]
        [SelfService("role names / pools / screen routes for pickers and the route guard")]
        public async Task<IActionResult> GetRoles()
        {
            try
            {
                var roles = await _roleRepository.GetAsync();
                return Ok(new { success = true, data = roles });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// GET api/Role/pools — { roleId: ["pool_sales_advisor", ...] }: the user pools each role belongs to. The front end filters
        /// user lists (assignees, team pickers) with this instead of departments / access levels.
        [HttpGet("pools")]
        [SelfService("role names / pools / screen routes for pickers and the route guard")]
        public async Task<IActionResult> GetPools()
        {
            var rows = await _db.MenuPermissions.AsNoTracking()
                .Where(p => p.IsRead && p.Menu!.ContentKey!.StartsWith(AccessKeys.PoolPrefix))
                .Select(p => new { p.RoleId, Key = p.Menu!.ContentKey! })
                .ToListAsync();
            var data = rows.GroupBy(r => r.RoleId).ToDictionary(g => g.Key.ToString(), g => g.Select(r => r.Key).Distinct().ToList());
            return Ok(new { success = true, data });
        }

        /// GET api/Role/screen-routes — every route that belongs to a menu screen. The front-end route guard blocks a URL under one
        /// of these unless the caller's own menus (which list only readable screens) include it.
        [HttpGet("screen-routes")]
        [SelfService("role names / pools / screen routes for pickers and the route guard")]
        public async Task<IActionResult> GetScreenRoutes()
        {
            var data = await _db.Menus.AsNoTracking()
                .Where(m => m.IsMenu && m.Route != null && m.Route != "")
                .Select(m => m.Route!).Distinct().ToListAsync();
            return Ok(new { success = true, data });
        }

        [HttpPut()]
        [RequirePermission(AccessKeys.RoleManagement, EPermissionType.Write)]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Create([FromBody] RoleSaveRequest request)
        {
            var name = request.Name?.Trim();
            if (string.IsNullOrEmpty(name) || name.Length > 500) return Ok(new { success = false, message = "Role name is required (max 500 characters)." });
            if (await _db.Roles.AnyAsync(r => r.Name == name)) return Ok(new { success = false, message = $"A role named \"{name}\" already exists." });
            if (request.DepartmentId != null && !await _db.Departments.AnyAsync(d => d.Id == request.DepartmentId))
                return Ok(new { success = false, message = "Department not found." });

            List<MenuPermission> template = new();
            if (request.CopyFromRoleId != null)
            {
                if (!await _db.Roles.AnyAsync(r => r.Id == request.CopyFromRoleId)) return Ok(new { success = false, message = "The role to copy from was not found." });
                template = await _db.MenuPermissions.AsNoTracking().Where(p => p.RoleId == request.CopyFromRoleId).ToListAsync();
            }

            await using var tx = await _db.Database.BeginTransactionAsync();
            var role = new Role { Name = name, DepartmentId = request.DepartmentId, AccessLevel = request.AccessLevel ?? 0 };
            _db.Roles.Add(role);
            await _db.SaveChangesAsync();

            // A row per screen / key so the Role Permission screen and the checker see the role immediately (all off unless copied).
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var byMenu = template.ToDictionary(p => p.MenuId);
            var menus = await _db.Menus.AsNoTracking().Where(m => !(m.ContentKey ?? "").StartsWith("folder_")).Select(m => new { m.Id, m.Name }).ToListAsync();
            foreach (var m in menus)
            {
                byMenu.TryGetValue(m.Id, out var t);
                _db.MenuPermissions.Add(new MenuPermission
                {
                    Name = $"{m.Name} - {role.Name}",
                    MenuId = m.Id,
                    RoleId = role.Id,
                    IsRead = t?.IsRead ?? false,
                    IsWrite = t?.IsWrite ?? false,
                    IsDelete = t?.IsDelete ?? false,
                    IsPrint = t?.IsPrint ?? false,
                    DataScope = t?.DataScope ?? EDataScope.All,
                    UpdatedAt = now
                });
            }
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            _permissions.Invalidate();
            return Ok(new { success = true, data = new { id = role.Id, name = role.Name, department_id = role.DepartmentId, access_level = role.AccessLevel } });
        }

        [HttpPatch()]
        [RequirePermission(AccessKeys.RoleManagement, EPermissionType.Write)]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Update([FromBody] RoleSaveRequest request)
        {
            var role = await _db.Roles.FirstOrDefaultAsync(r => r.Id == request.Id);
            if (role == null) return Ok(new { success = false, message = "Role not found." });

            if (request.Name != null)
            {
                var name = request.Name.Trim();
                if (name.Length == 0 || name.Length > 500) return Ok(new { success = false, message = "Role name is required (max 500 characters)." });
                if (await _db.Roles.AnyAsync(r => r.Name == name && r.Id != role.Id)) return Ok(new { success = false, message = $"A role named \"{name}\" already exists." });
                role.Name = name;
            }
            if (request.DepartmentId != null)
            {
                if (!await _db.Departments.AnyAsync(d => d.Id == request.DepartmentId)) return Ok(new { success = false, message = "Department not found." });
                role.DepartmentId = request.DepartmentId;
            }
            if (request.AccessLevel != null) role.AccessLevel = request.AccessLevel.Value;

            await _db.SaveChangesAsync();
            _permissions.Invalidate();
            return Ok(new { success = true });
        }

        [HttpDelete("{id:int}")]
        [RequirePermission(AccessKeys.RoleManagement, EPermissionType.Delete)]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Delete(int id)
        {
            var role = await _db.Roles.FirstOrDefaultAsync(r => r.Id == id);
            if (role == null) return Ok(new { success = false, message = "Role not found." });

            var holders = await _db.UserRoles.CountAsync(ur => ur.RoleId == id);
            if (holders > 0) return Ok(new { success = false, message = $"\"{role.Name}\" is assigned to {holders} user(s). Move them to another role first." });

            await using var tx = await _db.Database.BeginTransactionAsync();
            await _db.MenuPermissions.Where(p => p.RoleId == id).ExecuteDeleteAsync();
            _db.Roles.Remove(role);
            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // Still referenced elsewhere (e.g. commission rules): keep it, nothing was deleted.
                return Ok(new { success = false, message = $"\"{role.Name}\" is still used (e.g. by commission rules) and can't be deleted." });
            }
            await tx.CommitAsync();
            _permissions.Invalidate();
            return Ok(new { success = true });
        }
    }
}
