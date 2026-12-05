using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using System.Security.Claims;

namespace ProBix.Service
{
    public enum EPermissionType { Read, Write, Delete, Print }

    /// Server-side check of the same content-key permissions the frontend uses to show/hide UI, so
    /// sensitive endpoints (e.g. recruitment) can't be called by any logged-in user just because the
    /// menu is hidden from them. Super users always pass.
    public interface IMenuPermissionChecker
    {
        Task<bool> HasAsync(ClaimsPrincipal user, string contentKey, EPermissionType type);
    }

    public class MenuPermissionChecker : IMenuPermissionChecker
    {
        private readonly AppDbContext _db;

        public MenuPermissionChecker(AppDbContext db)
        {
            _db = db;
        }

        public async Task<bool> HasAsync(ClaimsPrincipal user, string contentKey, EPermissionType type)
        {
            var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdClaim, out var userId)) return false;

            var isSuper = await _db.Users.AnyAsync(u => u.Id == userId && u.IsSuper == true);
            if (isSuper) return true;

            var userRoleClaim = user.Claims.FirstOrDefault(c => c.Type == "user_role_id")?.Value;
            if (!int.TryParse(userRoleClaim, out var userRoleId)) return false;

            var roleId = await _db.UserRoles
                .Where(ur => ur.Id == userRoleId && ur.UserId == userId)
                .Select(ur => (int?)ur.RoleId)
                .FirstOrDefaultAsync();
            if (roleId == null) return false;

            var perms = _db.MenuPermissions.Where(p => p.RoleId == roleId && p.Menu!.ContentKey == contentKey);

            return type switch
            {
                EPermissionType.Read => await perms.AnyAsync(p => p.IsRead),
                EPermissionType.Write => await perms.AnyAsync(p => p.IsWrite),
                EPermissionType.Delete => await perms.AnyAsync(p => p.IsDelete),
                EPermissionType.Print => await perms.AnyAsync(p => p.IsPrint),
                _ => false
            };
        }
    }
}
