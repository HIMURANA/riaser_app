using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Auth;
using ProBix.Service;
using ProBix.Service.Access;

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
        private readonly ILogger<RolePermissionController> _logger;

        public RolePermissionController(AppDbContext db, IMenuPermissionChecker permissions, ILogger<RolePermissionController> logger)
        {
            _db = db;
            _permissions = permissions;
            _logger = logger;
        }

        private sealed record Row(int MenuId, bool IsRead, bool IsWrite, bool IsDelete, bool IsPrint, EDataScope DataScope);

        private Task<List<Row>> RowsAsync(int roleId) =>
            _db.MenuPermissions.AsNoTracking().Where(p => p.RoleId == roleId).OrderBy(p => p.MenuId)
                .Select(p => new Row(p.MenuId, p.IsRead, p.IsWrite, p.IsDelete, p.IsPrint, p.DataScope)).ToListAsync();

        /// Fingerprint of a role's permission rows. The screen sends it back on save, so a save made on a stale copy
        /// (another administrator changed the role meanwhile) is refused instead of silently overwriting their change.
        private static string Stamp(IEnumerable<Row> rows)
        {
            var text = string.Join(';', rows.OrderBy(r => r.MenuId).Select(r => $"{r.MenuId}:{(r.IsRead ? 1 : 0)}{(r.IsWrite ? 1 : 0)}{(r.IsDelete ? 1 : 0)}{(r.IsPrint ? 1 : 0)}{(int)r.DataScope}"));
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..16];
        }

        /// GET api/role-permissions?roleId=12 — all roles, every sidebar group / folder / screen, and the chosen role's access.
        [HttpGet]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Get([FromQuery] int? roleId)
        {
            if (!await _permissions.HasAsync(User, AccessKeys.RolePermission, EPermissionType.Read)) return StatusCode(403, new { success = false, message = "You don't have permission to view this." });

            var roles = await _db.Roles.AsNoTracking().OrderBy(r => r.Name).Select(r => new { id = r.Id, name = r.Name }).ToListAsync();
            var groups = await _db.MenuGroups.AsNoTracking().OrderBy(g => g.SerialNo).Select(g => new { id = g.Id, name = g.Name, serial_no = g.SerialNo }).ToListAsync();
            var menus = await _db.Menus.AsNoTracking().OrderBy(m => m.SerialNo)
                .Select(m => new { id = m.Id, name = m.Name, group_id = m.GroupId, parent_id = m.ParentId, serial_no = m.SerialNo, content_key = m.ContentKey, route = m.Route, is_menu = m.IsMenu, is_folder = m.ContentKey != null && m.ContentKey.StartsWith("folder_") })
                .ToListAsync();
            var rows = roleId == null ? new List<Row>() : await RowsAsync(roleId.Value);
            var access = rows.Select(p => new { menu_id = p.MenuId, is_read = p.IsRead, is_write = p.IsWrite, is_delete = p.IsDelete, is_print = p.IsPrint, data_scope = p.DataScope.ToString().ToLowerInvariant() }).ToList();
            return Ok(new { success = true, data = new { roles, groups, menus, access, scoped_keys = AccessKeys.ScopedKeys, version = roleId == null ? null : Stamp(rows) } });
        }

        public class AccessItem
        {
            public int MenuId { get; set; }
            public bool IsRead { get; set; }
            public bool IsWrite { get; set; }
            public bool IsDelete { get; set; }
            public bool IsPrint { get; set; }
            /// "own", "branch" or "all"; omitted = leave the current scope.
            public string? DataScope { get; set; }
        }

        public class SaveRequest
        {
            public int RoleId { get; set; }
            /// The `version` the screen loaded; when set and the role changed since, the save is refused.
            public string? Version { get; set; }
            public List<AccessItem> Items { get; set; } = new();
        }

        /// PUT api/role-permissions — replaces the access of one role for the listed screens (others are left alone).
        [HttpPut]
        [PermissionCheckedInCode("checked in the action")]
        public async Task<IActionResult> Save([FromBody] SaveRequest request)
        {
            if (!await _permissions.HasAsync(User, AccessKeys.RolePermission, EPermissionType.Write)) return StatusCode(403, new { success = false, message = "You don't have permission to do this." });
            var role = await _db.Roles.FirstOrDefaultAsync(r => r.Id == request.RoleId);
            if (role == null) return Ok(new { success = false, message = "Role not found." });

            var caller = await _permissions.GetCallerAsync(User);
            if (caller == null) return Unauthorized(new { success = false, message = "Please sign in again." });

            // No self-escalation: only a super user may change the permissions of the role they are using right now.
            if (!caller.IsSuper && caller.RoleId == role.Id)
                return StatusCode(403, new { success = false, message = "You can't change the permissions of your own role. Ask another administrator." });

            if (!string.IsNullOrEmpty(request.Version) && request.Version != Stamp(await RowsAsync(role.Id)))
                return StatusCode(409, new { success = false, message = "Someone else changed this role's permissions after you opened it. Reload the role and make your changes again." });

            var ids = request.Items.Select(i => i.MenuId).Distinct().ToList();
            var menus = await _db.Menus.AsNoTracking().Where(m => ids.Contains(m.Id) && !(m.ContentKey ?? "").StartsWith("folder_")).ToDictionaryAsync(m => m.Id);
            var existing = await _db.MenuPermissions.Where(p => p.RoleId == role.Id && ids.Contains(p.MenuId)).ToDictionaryAsync(p => p.MenuId);
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var changed = new List<string>();

            foreach (var item in request.Items.GroupBy(i => i.MenuId).Select(g => g.Last()))
            {
                if (!menus.TryGetValue(item.MenuId, out var menu)) continue;
                existing.TryGetValue(item.MenuId, out var p);

                // write / delete / print only make sense together with read
                var read = item.IsRead || item.IsWrite || item.IsDelete || item.IsPrint;
                var scope = p?.DataScope ?? EDataScope.All;
                if (!string.IsNullOrWhiteSpace(item.DataScope))
                {
                    if (!Enum.TryParse<EDataScope>(item.DataScope, true, out scope) || !Enum.IsDefined(scope))
                        return Ok(new { success = false, message = $"Unknown data scope '{item.DataScope}'. Use own, branch or all." });
                }

                // No escalation: a non-super administrator may only hand out what their own role holds. Grants the role
                // already had are left alone, so an administrator can still edit a role that holds more than they do.
                var key = menu.ContentKey;
                if (!caller.IsSuper && key != null && !AccessKeys.IsPool(key))
                {
                    var flags = new (bool now, bool before, EPermissionType type)[]
                    {
                        (read, p?.IsRead == true, EPermissionType.Read), (item.IsWrite, p?.IsWrite == true, EPermissionType.Write),
                        (item.IsDelete, p?.IsDelete == true, EPermissionType.Delete), (item.IsPrint, p?.IsPrint == true, EPermissionType.Print)
                    };
                    foreach (var f in flags.Where(f => f.now && !f.before))
                        if (!await _permissions.HasAsync(User, key, f.type))
                            return StatusCode(403, new { success = false, message = $"You can't grant \"{menu.Name}\" ({f.type}): your own role doesn't have it." });
                    if (scope > (p?.DataScope ?? EDataScope.All) && scope > (await _permissions.GetScopeAsync(User, key, requireRead: false) ?? EDataScope.Own))
                        return StatusCode(403, new { success = false, message = $"You can't widen the rows of \"{menu.Name}\" beyond what your own role sees." });
                }

                if (p == null)
                {
                    if (!read && scope == EDataScope.All) continue; // nothing to store: no row already means "off"
                    p = new MenuPermission { MenuId = item.MenuId, RoleId = role.Id, Name = $"{menu.Name} - {role.Name}" };
                    _db.MenuPermissions.Add(p);
                }
                else if (p.IsRead == read && p.IsWrite == item.IsWrite && p.IsDelete == item.IsDelete && p.IsPrint == item.IsPrint && p.DataScope == scope) continue;

                changed.Add($"{key ?? menu.Id.ToString()}={(read ? "r" : "-")}{(item.IsWrite ? "w" : "-")}{(item.IsDelete ? "d" : "-")}{(item.IsPrint ? "p" : "-")}/{scope}");
                p.IsRead = read;
                p.IsWrite = item.IsWrite;
                p.IsDelete = item.IsDelete;
                p.IsPrint = item.IsPrint;
                p.DataScope = scope;
                p.UpdatedBy = caller.UserId;
                p.UpdatedAt = now;
            }

            if (changed.Count > 0)
            {
                await _db.SaveChangesAsync();
                _permissions.Invalidate();
                _logger.LogInformation("Role permissions of {Role} ({RoleId}) changed by user {UserId}: {Changes}", role.Name, role.Id, caller.UserId, string.Join(", ", changed));
            }
            return Ok(new { success = true, data = new { changed = changed.Count, version = Stamp(await RowsAsync(role.Id)) } });
        }
    }
}
