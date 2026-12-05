using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using ProBix.Data;
using ProBix.Entity.Auth;
using System.Security.Claims;

namespace ProBix.Service
{
    public enum EPermissionType { Read, Write, Delete, Print }

    /// The caller of the current request: user, the role they selected (user_role_id claim) and that role's branch.
    public sealed record CallerAccess(int UserId, bool IsSuper, int? UserRoleId, int? RoleId, int? BranchId);

    /// <summary>
    /// Single source of truth for authorization. Everything is driven by menu_permission rows (content key ×
    /// read / write / delete / print × data scope, per role), edited in the Role Permission screen; code never
    /// checks role ids, departments or access levels. Super users always pass and always see everything.
    /// </summary>
    public interface IMenuPermissionChecker
    {
        Task<bool> HasAsync(ClaimsPrincipal user, string contentKey, EPermissionType type);

        /// Caller identity, or null when the token has no valid user.
        Task<CallerAccess?> GetCallerAsync(ClaimsPrincipal user);

        /// Data scope of the caller for a key. With requireRead (default) null when the caller has no read access to it;
        /// without, the stored scope is returned whatever the flags (All when the role has no row), for features gated by another key.
        Task<EDataScope?> GetScopeAsync(ClaimsPrincipal user, string contentKey, bool requireRead = true);

        /// Active users whose role holds <paramref name="contentKey"/> with the given flag (optionally only roles in one branch).
        Task<List<int>> GetUserIdsWithAsync(string contentKey, EPermissionType type = EPermissionType.Read, int? branchId = null, bool includeSuper = false);

        /// Same as <see cref="GetUserIdsWithAsync"/> but as a query, to use inside other EF queries.
        IQueryable<int> UserIdsWith(string contentKey, EPermissionType type = EPermissionType.Read, int? branchId = null, bool includeSuper = false);

        /// Users holding any role in a branch (for EDataScope.Branch filters).
        IQueryable<int> UserIdsInBranch(int branchId);

        /// Whether the caller's selected role belongs to a user pool (holds the pool key with read). Unlike HasAsync, super users
        /// are NOT automatically members: a pool says what someone IS (e.g. a sales advisor), not what they may do.
        Task<bool> InPoolAsync(ClaimsPrincipal user, string poolKey);

        /// Null when the caller may hand out <paramref name="targetRoleId"/> (super user, or the target role holds no flag / wider
        /// scope the caller's role lacks); otherwise the name of the first key that would be an escalation.
        Task<string?> FindEscalationAsync(ClaimsPrincipal user, int targetRoleId);

        /// Drop cached permissions after roles, menus or permissions change.
        void Invalidate();
    }

    public class MenuPermissionChecker : IMenuPermissionChecker
    {
        private static int _version; // bumped by Invalidate(); part of every cache key
        private static readonly TimeSpan CacheFor = TimeSpan.FromMinutes(10);

        private readonly AppDbContext _db;
        private readonly IMemoryCache _cache;
        private readonly Dictionary<string, CallerAccess?> _callers = new(); // per request (scoped service)

        private sealed record Entry(bool Read, bool Write, bool Delete, bool Print, EDataScope Scope);

        public MenuPermissionChecker(AppDbContext db, IMemoryCache cache)
        {
            _db = db;
            _cache = cache;
        }

        public async Task<bool> HasAsync(ClaimsPrincipal user, string contentKey, EPermissionType type)
        {
            var caller = await GetCallerAsync(user);
            if (caller == null) return false;
            if (caller.IsSuper) return true;
            if (caller.RoleId == null) return false;

            var map = await RolePermissionsAsync(caller.RoleId.Value);
            if (!map.TryGetValue(contentKey, out var e)) return false;
            return type switch
            {
                EPermissionType.Read => e.Read,
                EPermissionType.Write => e.Write,
                EPermissionType.Delete => e.Delete,
                EPermissionType.Print => e.Print,
                _ => false
            };
        }

        public async Task<EDataScope?> GetScopeAsync(ClaimsPrincipal user, string contentKey, bool requireRead = true)
        {
            var caller = await GetCallerAsync(user);
            if (caller == null) return null;
            if (caller.IsSuper) return EDataScope.All;
            if (caller.RoleId == null) return null;

            var map = await RolePermissionsAsync(caller.RoleId.Value);
            if (!map.TryGetValue(contentKey, out var e)) return requireRead ? null : EDataScope.All;
            return !requireRead || e.Read ? e.Scope : null;
        }

        public async Task<CallerAccess?> GetCallerAsync(ClaimsPrincipal user)
        {
            var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdClaim, out var userId)) return null;
            var userRoleClaim = user.FindFirst("user_role_id")?.Value;
            var cacheKey = $"{userId}:{userRoleClaim}";
            if (_callers.TryGetValue(cacheKey, out var known)) return known;

            var account = await _db.Users.AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => new { u.IsSuper, u.IsActive })
                .FirstOrDefaultAsync();

            CallerAccess? caller = null;
            if (account != null && account.IsActive != false)
            {
                int? userRoleId = int.TryParse(userRoleClaim, out var ur) ? ur : null;
                // The role must still belong to this user (a removed role stops working immediately, even with an old token).
                var role = userRoleId == null ? null : await _db.UserRoles.AsNoTracking()
                    .Where(x => x.Id == userRoleId && x.UserId == userId)
                    .Select(x => new { x.RoleId, x.BranchId })
                    .FirstOrDefaultAsync();
                caller = new CallerAccess(userId, account.IsSuper == true, role == null ? null : userRoleId, role?.RoleId, role?.BranchId);
            }
            _callers[cacheKey] = caller;
            return caller;
        }

        public async Task<List<int>> GetUserIdsWithAsync(string contentKey, EPermissionType type = EPermissionType.Read, int? branchId = null, bool includeSuper = false) =>
            await UserIdsWith(contentKey, type, branchId, includeSuper).ToListAsync();

        public IQueryable<int> UserIdsWith(string contentKey, EPermissionType type = EPermissionType.Read, int? branchId = null, bool includeSuper = false)
        {
            var perms = _db.MenuPermissions.Where(p => p.Menu!.ContentKey == contentKey);
            perms = type switch
            {
                EPermissionType.Write => perms.Where(p => p.IsWrite),
                EPermissionType.Delete => perms.Where(p => p.IsDelete),
                EPermissionType.Print => perms.Where(p => p.IsPrint),
                _ => perms.Where(p => p.IsRead)
            };
            var roleIds = perms.Select(p => p.RoleId);

            var userRoles = _db.UserRoles.Where(ur => roleIds.Contains(ur.RoleId) && ur.User!.IsActive != false);
            if (!includeSuper) userRoles = userRoles.Where(ur => ur.User!.IsSuper != true);
            if (branchId != null) userRoles = userRoles.Where(ur => ur.BranchId == branchId);
            return userRoles.Select(ur => ur.UserId).Distinct();
        }

        public IQueryable<int> UserIdsInBranch(int branchId) =>
            _db.UserRoles.Where(ur => ur.BranchId == branchId).Select(ur => ur.UserId).Distinct();

        public async Task<bool> InPoolAsync(ClaimsPrincipal user, string poolKey)
        {
            var caller = await GetCallerAsync(user);
            if (caller?.RoleId == null) return false;
            var map = await RolePermissionsAsync(caller.RoleId.Value);
            return map.TryGetValue(poolKey, out var e) && e.Read;
        }

        public async Task<string?> FindEscalationAsync(ClaimsPrincipal user, int targetRoleId)
        {
            var caller = await GetCallerAsync(user);
            if (caller == null) return "not signed in";
            if (caller.IsSuper) return null;

            var mine = caller.RoleId == null ? new Dictionary<string, Entry>() : await RolePermissionsAsync(caller.RoleId.Value);
            var theirs = await RolePermissionsAsync(targetRoleId);
            foreach (var (key, t) in theirs)
            {
                // Pools say what someone is (e.g. a sales advisor), not what they may do: never an escalation.
                if (Access.AccessKeys.IsPool(key)) continue;
                mine.TryGetValue(key, out var m);
                var exceeds = (t.Read && m?.Read != true) || (t.Write && m?.Write != true) || (t.Delete && m?.Delete != true) || (t.Print && m?.Print != true)
                              || (t.Read && m != null && t.Scope > m.Scope);
                if (exceeds) return key;
            }
            return null;
        }

        public void Invalidate() => Interlocked.Increment(ref _version);

        private async Task<Dictionary<string, Entry>> RolePermissionsAsync(int roleId)
        {
            var key = $"perm:v{Volatile.Read(ref _version)}:role:{roleId}";
            if (_cache.TryGetValue(key, out Dictionary<string, Entry>? cached) && cached != null) return cached;

            var rows = await _db.MenuPermissions.AsNoTracking()
                .Where(p => p.RoleId == roleId && p.Menu!.ContentKey != null)
                .Select(p => new { Key = p.Menu!.ContentKey!, p.IsRead, p.IsWrite, p.IsDelete, p.IsPrint, p.DataScope })
                .ToListAsync();

            // Content keys are unique, but be defensive: merge duplicates (any grant wins, widest scope wins).
            var map = rows
                .GroupBy(r => r.Key, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(
                    g => g.Key,
                    g => new Entry(g.Any(r => r.IsRead), g.Any(r => r.IsWrite), g.Any(r => r.IsDelete), g.Any(r => r.IsPrint), g.Max(r => r.DataScope)),
                    StringComparer.OrdinalIgnoreCase);

            _cache.Set(key, map, CacheFor);
            return map;
        }
    }
}
