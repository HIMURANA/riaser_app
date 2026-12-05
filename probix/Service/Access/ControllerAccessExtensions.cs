using ProBix.Entity.Auth;
using ProBix.Entity.Product;
using ProBix.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ProBix.Service.Access
{
    /// Business lines a role may see. <see cref="All"/> = every line (super users); otherwise only <see cref="List"/>.
    public sealed record BusinessLines(bool All, List<PurposeType> List)
    {
        public bool Allows(PurposeType purpose) => All || List.Contains(purpose);
    }

    public static class ControllerAccessExtensions
    {
        /// Permission check for the current request. Without an explicit type the HTTP method decides the flag:
        /// GET / HEAD = read, DELETE = delete, anything else (POST / PUT / PATCH) = write.
        public static Task<bool> HasPermissionAsync(this ControllerBase controller, string contentKey, EPermissionType? type = null)
        {
            var checker = controller.HttpContext.RequestServices.GetRequiredService<IMenuPermissionChecker>();
            return checker.HasAsync(controller.User, contentKey, type ?? FromHttpMethod(controller.Request.Method));
        }

        /// Caller's role belongs to a user pool (super users are not implicit members). See IMenuPermissionChecker.InPoolAsync.
        public static Task<bool> InPoolAsync(this ControllerBase controller, string poolKey) =>
            controller.HttpContext.RequestServices.GetRequiredService<IMenuPermissionChecker>().InPoolAsync(controller.User, poolKey);

        /// Data scope of the caller for a key (null = no read access). See IMenuPermissionChecker.GetScopeAsync.
        public static Task<EDataScope?> DataScopeAsync(this ControllerBase controller, string contentKey, bool requireRead = true) =>
            controller.HttpContext.RequestServices.GetRequiredService<IMenuPermissionChecker>().GetScopeAsync(controller.User, contentKey, requireRead);

        /// True when the caller holds at least one of the keys with the given flag.
        public static async Task<bool> HasAnyPermissionAsync(this ControllerBase controller, EPermissionType type, params string[] contentKeys)
        {
            foreach (var key in contentKeys)
                if (await controller.HasPermissionAsync(key, type)) return true;
            return false;
        }

        /// Records of another user (their leaves, attendance, balance...) need the key; one's own records never do.
        public static async Task<bool> IsSelfOrHasAsync(this ControllerBase controller, int userId, EPermissionType type, params string[] contentKeys)
        {
            var me = controller.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (int.TryParse(me, out var myId) && myId == userId) return true;
            return await controller.HasAnyPermissionAsync(type, contentKeys);
        }

        /// Business lines (purpose_sell / rent / land) of the caller's selected role, shaped for EF filters:
        /// <c>.Where(l => lines.All || lines.List.Contains(l.ClientRequirment!.Purpose))</c>. All = super user.
        public static async Task<BusinessLines> BusinessLinesAsync(this ControllerBase controller, AppDbContext db)
        {
            if (!int.TryParse(controller.User.FindFirst("user_role_id")?.Value, out var userRoleId)) return new BusinessLines(false, new());
            var userRole = await db.UserRoles.AsNoTracking().FirstOrDefaultAsync(ur => ur.Id == userRoleId);
            if (userRole == null) return new BusinessLines(false, new());
            var purposes = await RowAccess.PurposesAsync(db, userRole);
            return new BusinessLines(purposes == null, purposes?.ToList() ?? new());
        }

        /// The standard 403 body.
        public static ObjectResult Forbidden(this ControllerBase controller, string? message = null) =>
            controller.StatusCode(StatusCodes.Status403Forbidden, new { success = false, message = message ?? "You don't have permission to do this." });

        public static EPermissionType FromHttpMethod(string method) =>
            HttpMethods.IsGet(method) || HttpMethods.IsHead(method) ? EPermissionType.Read
            : HttpMethods.IsDelete(method) ? EPermissionType.Delete
            : EPermissionType.Write;
    }
}
