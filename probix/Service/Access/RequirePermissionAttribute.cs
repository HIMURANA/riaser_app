using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ProBix.Service.Access
{
    /// <summary>
    /// Declarative permission check, the way every endpoint states what it needs:
    /// <list type="bullet">
    /// <item><c>[RequirePermission(AccessKeys.LeadManage)]</c> on a controller: every action needs that screen, with the flag taken
    /// from the HTTP method (GET / HEAD = read, DELETE = delete, POST / PUT / PATCH = write).</item>
    /// <item><c>[RequirePermission(AccessKeys.ProductOnboardApprove, EPermissionType.Write)]</c> on an action: replaces the
    /// controller's rule for that action (the closest attribute wins; several on the same action must all pass).</item>
    /// </list>
    /// Answers 401 without a logged-in user and 403 (API's usual { success, message } shape) when the selected role lacks the key.
    /// Every action must carry this, <see cref="SelfServiceAttribute"/> or [AllowAnonymous]; see EndpointPermissionValidator.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true, Inherited = true)]
    public sealed class RequirePermissionAttribute : Attribute, IAsyncAuthorizationFilter
    {
        public string ContentKey { get; }
        /// Null = decided by the HTTP method of the request.
        public EPermissionType? Type { get; }

        public RequirePermissionAttribute(string contentKey)
        {
            ContentKey = contentKey;
            Type = null;
        }

        public RequirePermissionAttribute(string contentKey, EPermissionType type)
        {
            ContentKey = contentKey;
            Type = type;
        }

        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            // Closest wins: when the action declares its own rule ([RequirePermission], [SelfService] or
            // [PermissionCheckedInCode] on the method), a controller-level [RequirePermission] does not apply.
            if (context.ActionDescriptor is Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor cad)
            {
                var method = cad.MethodInfo;
                var actionLevel = method.GetCustomAttributes(typeof(RequirePermissionAttribute), true).Cast<RequirePermissionAttribute>().ToList();
                var isMine = actionLevel.Any(a => a.ContentKey == ContentKey && a.Type == Type);
                var actionDeclares = actionLevel.Count > 0 || method.IsDefined(typeof(SelfServiceAttribute), true) || method.IsDefined(typeof(PermissionCheckedInCodeAttribute), true);
                if (actionDeclares && !isMine) return;
            }

            if (context.HttpContext.User.Identity?.IsAuthenticated != true)
            {
                context.Result = new UnauthorizedObjectResult(new { success = false, message = "Please sign in." });
                return;
            }

            var type = Type ?? ControllerAccessExtensions.FromHttpMethod(context.HttpContext.Request.Method);
            var checker = context.HttpContext.RequestServices.GetRequiredService<IMenuPermissionChecker>();
            if (!await checker.HasAsync(context.HttpContext.User, ContentKey, type))
                context.Result = new ObjectResult(new { success = false, message = "You don't have permission to do this." }) { StatusCode = StatusCodes.Status403Forbidden };
        }
    }

    /// <summary>
    /// The action is something every signed-in employee does for themselves (clock in, own profile, own leave request,
    /// own notifications, menus, lookups for pickers). It needs a login, no menu permission; the action itself must limit
    /// the data to the caller. On an action it overrides a controller-level <see cref="RequirePermissionAttribute"/>.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, Inherited = true)]
    public sealed class SelfServiceAttribute : Attribute
    {
        public string Reason { get; }
        public SelfServiceAttribute(string reason) => Reason = reason;
    }

    /// <summary>
    /// The permission is checked inside the action because the key is only known at run time (e.g. generic CMS controllers
    /// keyed by their ContentKey, or a workflow step chosen by the request body). Use only with a reason.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, Inherited = true)]
    public sealed class PermissionCheckedInCodeAttribute : Attribute
    {
        public string Reason { get; }
        public PermissionCheckedInCodeAttribute(string reason) => Reason = reason;
    }
}
