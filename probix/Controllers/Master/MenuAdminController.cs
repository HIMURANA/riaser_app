using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Entity.Auth;
using ProBix.Service;
using ProBix.Service.Access;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace ProBix.Controllers.Master
{
    /// <summary>
    /// Sidebar and permission catalogue, edited at run time: menu groups (content key menu_group_management) and menus
    /// (menu_management). A new menu gets a permission row for every role, all off, so it is invisible until it is granted
    /// in Role Permission. Content keys are what code and permissions refer to, so they are fixed once created; keys used by
    /// the code (screens, Access Rules) cannot be deleted.
    /// </summary>
    [Route("api/menu-admin")]
    [ApiController]
    public class MenuAdminController : ControllerBase
    {
        private const string MenuKey = "menu_management";
        private const string GroupKey = "menu_group_management";
        private const string FolderPrefix = "folder_";
        private static readonly Regex KeyFormat = new("^[a-z][a-z0-9_]{1,79}$", RegexOptions.Compiled);

        /// Keys the app cannot work without (admin screens): never deleted, never hidden from the catalogue.
        private static readonly HashSet<string> Protected = new(StringComparer.OrdinalIgnoreCase)
        {
            AccessKeys.RolePermission, AccessKeys.RoleManagement, AccessKeys.UserManagement, MenuKey, GroupKey, "dashboard", "administrator"
        };

        private readonly AppDbContext _db;
        private readonly IMenuPermissionChecker _permissions;

        public MenuAdminController(AppDbContext db, IMenuPermissionChecker permissions)
        {
            _db = db;
            _permissions = permissions;
        }

        public sealed class GroupSaveRequest
        {
            [JsonPropertyName("id")] public int? Id { get; set; }
            [JsonPropertyName("name")] public string? Name { get; set; }
            [JsonPropertyName("icon")] public string? Icon { get; set; }
            [JsonPropertyName("content_key")] public string? ContentKey { get; set; }
            [JsonPropertyName("serial_no")] public int? SerialNo { get; set; }
        }

        public sealed class MenuSaveRequest
        {
            [JsonPropertyName("id")] public int? Id { get; set; }
            [JsonPropertyName("name")] public string? Name { get; set; }
            [JsonPropertyName("icon")] public string? Icon { get; set; }
            [JsonPropertyName("content_key")] public string? ContentKey { get; set; }
            [JsonPropertyName("route")] public string? Route { get; set; }
            [JsonPropertyName("group_id")] public int? GroupId { get; set; }
            [JsonPropertyName("parent_id")] public int? ParentId { get; set; }
            [JsonPropertyName("serial_no")] public int? SerialNo { get; set; }
            /// False = a permission-only key (no sidebar entry), like the Access Rules.
            [JsonPropertyName("is_menu")] public bool? IsMenu { get; set; }
        }

        /// Keys the running code checks (screens with row scope, Access Rules, workflow steps): renaming the menu is fine,
        /// deleting it would silently remove a rule.
        private static bool UsedByCode(string? key) =>
            !string.IsNullOrEmpty(key) && (Protected.Contains(key) || AccessKeys.PermissionOnly.Any(p => string.Equals(p.Key, key, StringComparison.OrdinalIgnoreCase)));

        // ───────────────────────────── groups ─────────────────────────────

        [HttpGet("groups")]
        [RequirePermission(GroupKey, EPermissionType.Read)]
        public async Task<IActionResult> GetGroups()
        {
            var groups = await _db.MenuGroups.AsNoTracking()
                .OrderBy(g => g.SerialNo)
                .Select(g => new { id = g.Id, name = g.Name, icon = g.Icon, content_key = g.ContentKey, serial_no = g.SerialNo, menu_count = _db.Menus.Count(m => m.GroupId == g.Id) })
                .ToListAsync();
            return Ok(new { success = true, data = groups });
        }

        [HttpPut("groups")]
        [RequirePermission(GroupKey, EPermissionType.Write)]
        public async Task<IActionResult> CreateGroup([FromBody] GroupSaveRequest body)
        {
            var name = body.Name?.Trim();
            var key = body.ContentKey?.Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(name)) return Ok(new { success = false, message = "Name is required." });
            if (key == null || !KeyFormat.IsMatch(key)) return Ok(new { success = false, message = "Content key: lower-case letters, digits and _ (2-80 characters), starting with a letter." });
            if (await _db.MenuGroups.AnyAsync(g => g.ContentKey == key) || await _db.Menus.AnyAsync(m => m.ContentKey == key))
                return Ok(new { success = false, message = "This content key is already used." });

            var group = new MenuGroup
            {
                Name = name,
                ContentKey = key,
                Icon = string.IsNullOrWhiteSpace(body.Icon) ? "pi pi-folder" : body.Icon.Trim(),
                SerialNo = body.SerialNo ?? (await _db.MenuGroups.MaxAsync(g => (int?)g.SerialNo) ?? 0) + 1
            };
            _db.MenuGroups.Add(group);
            await _db.SaveChangesAsync();
            _permissions.Invalidate();
            return Ok(new { success = true, data = new { id = group.Id } });
        }

        [HttpPatch("groups")]
        [RequirePermission(GroupKey, EPermissionType.Write)]
        public async Task<IActionResult> UpdateGroup([FromBody] GroupSaveRequest body)
        {
            var group = body.Id == null ? null : await _db.MenuGroups.FirstOrDefaultAsync(g => g.Id == body.Id);
            if (group == null) return Ok(new { success = false, message = "Menu group not found." });
            if (body.ContentKey != null && !string.Equals(body.ContentKey.Trim(), group.ContentKey, StringComparison.OrdinalIgnoreCase))
                return Ok(new { success = false, message = "The content key of a group cannot be changed." });

            if (body.Name != null)
            {
                if (string.IsNullOrWhiteSpace(body.Name)) return Ok(new { success = false, message = "Name is required." });
                group.Name = body.Name.Trim();
            }
            if (body.Icon != null) group.Icon = body.Icon.Trim();
            if (body.SerialNo != null) group.SerialNo = body.SerialNo.Value;
            await _db.SaveChangesAsync();
            _permissions.Invalidate();
            return Ok(new { success = true });
        }

        [HttpDelete("groups/{id:int}")]
        [RequirePermission(GroupKey, EPermissionType.Delete)]
        public async Task<IActionResult> DeleteGroup(int id)
        {
            var group = await _db.MenuGroups.FirstOrDefaultAsync(g => g.Id == id);
            if (group == null) return Ok(new { success = false, message = "Menu group not found." });
            if (await _db.Menus.AnyAsync(m => m.GroupId == id))
                return Ok(new { success = false, message = "Move or delete the menus of this group first." });
            _db.MenuGroups.Remove(group);
            await _db.SaveChangesAsync();
            _permissions.Invalidate();
            return Ok(new { success = true });
        }

        // ───────────────────────────── menus ─────────────────────────────

        [HttpGet("menus")]
        [RequirePermission(MenuKey, EPermissionType.Read)]
        public async Task<IActionResult> GetMenus()
        {
            var menus = await _db.Menus.AsNoTracking()
                .OrderBy(m => m.MenuGroup!.SerialNo).ThenBy(m => m.SerialNo)
                .Select(m => new
                {
                    id = m.Id,
                    name = m.Name,
                    icon = m.Icon,
                    content_key = m.ContentKey,
                    route = m.Route,
                    group_id = m.GroupId,
                    group_name = m.MenuGroup!.Name,
                    parent_id = m.ParentId,
                    serial_no = m.SerialNo,
                    is_menu = m.IsMenu,
                    is_folder = m.ContentKey != null && m.ContentKey.StartsWith(FolderPrefix),
                    granted_roles = _db.MenuPermissions.Count(p => p.MenuId == m.Id && p.IsRead)
                })
                .ToListAsync();
            var result = menus.Select(m => new
            {
                m.id, m.name, m.icon, m.content_key, m.route, m.group_id, m.group_name, m.parent_id, m.serial_no, m.is_menu, m.is_folder, m.granted_roles,
                used_by_code = UsedByCode(m.content_key)
            });
            return Ok(new { success = true, data = result });
        }

        [HttpPut("menus")]
        [RequirePermission(MenuKey, EPermissionType.Write)]
        public async Task<IActionResult> CreateMenu([FromBody] MenuSaveRequest body)
        {
            var name = body.Name?.Trim();
            var key = body.ContentKey?.Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(name)) return Ok(new { success = false, message = "Name is required." });
            if (key == null || !KeyFormat.IsMatch(key)) return Ok(new { success = false, message = "Content key: lower-case letters, digits and _ (2-80 characters), starting with a letter." });
            if (await _db.Menus.AnyAsync(m => m.ContentKey == key) || await _db.MenuGroups.AnyAsync(g => g.ContentKey == key))
                return Ok(new { success = false, message = "This content key is already used." });
            var error = await ValidatePlacementAsync(body.GroupId, body.ParentId, null);
            if (error != null) return Ok(new { success = false, message = error });
            if (!string.IsNullOrWhiteSpace(body.Route) && NormalizeRoute(body.Route) == null && body.Route.Trim().Trim('/').Length > 0)
                return Ok(new { success = false, message = "Route may only contain letters, digits, - _ : and /." });
            var route = NormalizeRoute(body.Route);
            var isFolder = key.StartsWith(FolderPrefix);
            if (isFolder && route != null) return Ok(new { success = false, message = "A folder has no route." });

            await using var tx = await _db.Database.BeginTransactionAsync();
            var parentId = body.ParentId ?? 0;
            var menu = new Menu
            {
                Name = name,
                ContentKey = key,
                Icon = string.IsNullOrWhiteSpace(body.Icon) ? "pi pi-circle" : body.Icon.Trim(),
                Route = route,
                GroupId = body.GroupId!.Value,
                ParentId = parentId,
                IsParent = parentId == 0,
                IsMenu = body.IsMenu ?? true,
                SerialNo = body.SerialNo ?? (await _db.Menus.Where(m => m.GroupId == body.GroupId).MaxAsync(m => (int?)m.SerialNo) ?? 0) + 1
            };
            _db.Menus.Add(menu);
            await _db.SaveChangesAsync();

            // One row per role, all off: nobody sees the new menu until it is granted in Role Permission.
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var roles = await _db.Roles.AsNoTracking().Select(r => new { r.Id, r.Name }).ToListAsync();
            _db.MenuPermissions.AddRange(roles.Select(r => new MenuPermission
            {
                Name = $"{name} - {r.Name}",
                MenuId = menu.Id,
                RoleId = r.Id,
                DataScope = EDataScope.All,
                UpdatedAt = now
            }));
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            _permissions.Invalidate();
            return Ok(new { success = true, data = new { id = menu.Id } });
        }

        [HttpPatch("menus")]
        [RequirePermission(MenuKey, EPermissionType.Write)]
        public async Task<IActionResult> UpdateMenu([FromBody] MenuSaveRequest body)
        {
            var menu = body.Id == null ? null : await _db.Menus.FirstOrDefaultAsync(m => m.Id == body.Id);
            if (menu == null) return Ok(new { success = false, message = "Menu not found." });
            if (body.ContentKey != null && !string.Equals(body.ContentKey.Trim(), menu.ContentKey, StringComparison.OrdinalIgnoreCase))
                return Ok(new { success = false, message = "The content key of a menu cannot be changed (permissions and code refer to it)." });

            if (body.GroupId != null || body.ParentId != null)
            {
                var error = await ValidatePlacementAsync(body.GroupId ?? menu.GroupId, body.ParentId ?? menu.ParentId, menu.Id);
                if (error != null) return Ok(new { success = false, message = error });
                if (body.GroupId != null) menu.GroupId = body.GroupId.Value;
                if (body.ParentId != null) { menu.ParentId = body.ParentId.Value; menu.IsParent = body.ParentId.Value == 0; }
            }
            if (body.Name != null)
            {
                if (string.IsNullOrWhiteSpace(body.Name)) return Ok(new { success = false, message = "Name is required." });
                menu.Name = body.Name.Trim();
            }
            if (body.Icon != null) menu.Icon = body.Icon.Trim();
            if (body.Route != null)
            {
                if (body.Route.Trim().Trim('/').Length > 0 && NormalizeRoute(body.Route) == null)
                    return Ok(new { success = false, message = "Route may only contain letters, digits, - _ : and /." });
                var route = NormalizeRoute(body.Route);
                if (route != null && (menu.ContentKey ?? "").StartsWith(FolderPrefix)) return Ok(new { success = false, message = "A folder has no route." });
                menu.Route = route;
            }
            if (body.SerialNo != null) menu.SerialNo = body.SerialNo.Value;
            if (body.IsMenu != null)
            {
                if (!body.IsMenu.Value && Protected.Contains(menu.ContentKey ?? "")) return Ok(new { success = false, message = "This screen must stay in the sidebar." });
                menu.IsMenu = body.IsMenu.Value;
            }
            await _db.SaveChangesAsync();
            _permissions.Invalidate();
            return Ok(new { success = true });
        }

        [HttpDelete("menus/{id:int}")]
        [RequirePermission(MenuKey, EPermissionType.Delete)]
        public async Task<IActionResult> DeleteMenu(int id)
        {
            var menu = await _db.Menus.FirstOrDefaultAsync(m => m.Id == id);
            if (menu == null) return Ok(new { success = false, message = "Menu not found." });
            if (UsedByCode(menu.ContentKey))
                return Ok(new { success = false, message = "The application checks this key in code; it cannot be deleted. Remove its grants in Role Permission instead." });
            if (await _db.Menus.AnyAsync(m => m.ParentId == id))
                return Ok(new { success = false, message = "Move or delete the menus inside this folder first." });

            await using var tx = await _db.Database.BeginTransactionAsync();
            _db.MenuPermissions.RemoveRange(_db.MenuPermissions.Where(p => p.MenuId == id));
            _db.Menus.Remove(menu);
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            _permissions.Invalidate();
            return Ok(new { success = true });
        }

        /// Group must exist; a parent must be a folder of the same group and not the menu itself.
        private async Task<string?> ValidatePlacementAsync(int? groupId, int? parentId, int? selfId)
        {
            if (groupId == null || !await _db.MenuGroups.AnyAsync(g => g.Id == groupId)) return "Choose an existing menu group.";
            if (parentId is null or 0) return null;
            if (parentId == selfId) return "A menu cannot be its own parent.";
            var parent = await _db.Menus.AsNoTracking().FirstOrDefaultAsync(m => m.Id == parentId);
            if (parent == null || parent.GroupId != groupId) return "The parent must be a folder in the same group.";
            if (!(parent.ContentKey ?? "").StartsWith(FolderPrefix)) return "The parent must be a folder (content key starting with folder_).";
            return null;
        }

        /// Routes are stored without leading / trailing slashes; empty = none. Only path characters are accepted.
        private static string? NormalizeRoute(string? route)
        {
            var r = route?.Trim().Trim('/');
            if (string.IsNullOrEmpty(r)) return null;
            return Regex.IsMatch(r, "^[A-Za-z0-9_\\-/:]+$") ? r : null;
        }
    }
}
