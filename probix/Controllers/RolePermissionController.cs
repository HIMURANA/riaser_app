using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Auth;
using ProBix.Service;

namespace ProBix.Controllers
{
    /// Admin API of the "Role Permission" screen: which sidebar screens each role can open and what it may do there
    /// (read = see, write = add / edit, delete, print). Content key `role_permission` (the menu with that key must be granted to the role that manages permissions).
    [ApiController]
    [Authorize]
    [Route("api/role-permissions")]
    public class RolePermissionController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IMenuPermissionChecker _permissions;

        public RolePermissionController(AppDbContext db, IMenuPermissionChecker permissions)
        {
            _db = db;
            _permissions = permissions;
        }

        /// GET api/role-permissions?roleId=12 — all roles, every sidebar group / folder / screen, and the chosen role's access.
        [HttpGet]
        public async Task<IActionResult> Get([FromQuery] int? roleId)
        {
            if (!await _permissions.HasAsync(User, "role_permission", EPermissionType.Read)) return StatusCode(403, new { success = false, message = "You don't have permission to view this." });

            var roles = await _db.Roles.AsNoTracking().OrderBy(r => r.Name).Select(r => new { id = r.Id, name = r.Name }).ToListAsync();
            var groups = await _db.MenuGroups.AsNoTracking().OrderBy(g => g.SerialNo).Select(g => new { id = g.Id, name = g.Name, serial_no = g.SerialNo }).ToListAsync();
            var menus = await _db.Menus.AsNoTracking().OrderBy(m => m.SerialNo)
                .Select(m => new { id = m.Id, name = m.Name, group_id = m.GroupId, parent_id = m.ParentId, serial_no = m.SerialNo, content_key = m.ContentKey, route = m.Route, is_menu = m.IsMenu, is_folder = m.ContentKey != null && m.ContentKey.StartsWith("folder_") })
                .ToListAsync();
            var access = roleId == null
                ? new List<object>()
                : (await _db.MenuPermissions.AsNoTracking().Where(p => p.RoleId == roleId).Select(p => new { menu_id = p.MenuId, is_read = p.IsRead, is_write = p.IsWrite, is_delete = p.IsDelete, is_print = p.IsPrint }).ToListAsync()).Cast<object>().ToList();
            return Ok(new { success = true, data = new { roles, groups, menus, access } });
        }

        public class AccessItem
        {
            public int MenuId { get; set; }
            public bool IsRead { get; set; }
            public bool IsWrite { get; set; }
            public bool IsDelete { get; set; }
            public bool IsPrint { get; set; }
        }

        public class SaveRequest
        {
            public int RoleId { get; set; }
            public List<AccessItem> Items { get; set; } = new();
        }

        /// PUT api/role-permissions — replaces the access of one role for the listed screens (others are left alone).
        [HttpPut]
        public async Task<IActionResult> Save([FromBody] SaveRequest request)
        {
            if (!await _permissions.HasAsync(User, "role_permission", EPermissionType.Write)) return StatusCode(403, new { success = false, message = "You don't have permission to do this." });
            var role = await _db.Roles.FirstOrDefaultAsync(r => r.Id == request.RoleId);
            if (role == null) return Ok(new { success = false, message = "Role not found." });

            var ids = request.Items.Select(i => i.MenuId).Distinct().ToList();
            var menus = await _db.Menus.AsNoTracking().Where(m => ids.Contains(m.Id) && !(m.ContentKey ?? "").StartsWith("folder_")).ToDictionaryAsync(m => m.Id);
            var existing = await _db.MenuPermissions.Where(p => p.RoleId == role.Id && ids.Contains(p.MenuId)).ToDictionaryAsync(p => p.MenuId);
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            foreach (var item in request.Items.GroupBy(i => i.MenuId).Select(g => g.Last()))
            {
                if (!menus.TryGetValue(item.MenuId, out var menu)) continue;
                if (!existing.TryGetValue(item.MenuId, out var p))
                {
                    p = new MenuPermission { MenuId = item.MenuId, RoleId = role.Id, Name = $"{menu.Name} - {role.Name}" };
                    _db.MenuPermissions.Add(p);
                }
                // write / delete / print only make sense together with read
                p.IsRead = item.IsRead || item.IsWrite || item.IsDelete || item.IsPrint;
                p.IsWrite = item.IsWrite;
                p.IsDelete = item.IsDelete;
                p.IsPrint = item.IsPrint;
                p.UpdatedAt = now;
            }
            await _db.SaveChangesAsync();
            return Ok(new { success = true });
        }
    }
}
