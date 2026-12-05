using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace ProBix.Service.Access
{
    /// <summary>
    /// Startup check of the rule "every endpoint states its permission": each controller action must carry
    /// [RequirePermission] (on itself or its controller), [SelfService], [PermissionCheckedInCode] or [AllowAnonymous].
    /// In Development an unguarded action stops the app (so it is caught before it ships); elsewhere it is logged as an error.
    /// </summary>
    public static class EndpointPermissionValidator
    {
        public static IReadOnlyList<string> FindUnguarded(IServiceProvider services)
        {
            var provider = services.GetRequiredService<IActionDescriptorCollectionProvider>();
            var unguarded = new List<string>();
            foreach (var action in provider.ActionDescriptors.Items.OfType<ControllerActionDescriptor>())
            {
                var meta = action.EndpointMetadata;
                var declared = meta.OfType<RequirePermissionAttribute>().Any()
                               || meta.OfType<SelfServiceAttribute>().Any()
                               || meta.OfType<PermissionCheckedInCodeAttribute>().Any()
                               || meta.OfType<IAllowAnonymous>().Any();
                if (!declared)
                {
                    var verbs = string.Join(",", action.ActionConstraints?.OfType<Microsoft.AspNetCore.Mvc.ActionConstraints.HttpMethodActionConstraint>().SelectMany(c => c.HttpMethods) ?? Array.Empty<string>());
                    unguarded.Add($"{verbs} /{action.AttributeRouteInfo?.Template} ({action.ControllerTypeInfo.Name}.{action.MethodInfo.Name})");
                }
            }
            return unguarded.OrderBy(x => x).ToList();
        }

        public static void Validate(WebApplication app)
        {
            var unguarded = FindUnguarded(app.Services);
            if (unguarded.Count == 0) return;

            var list = string.Join(Environment.NewLine + "  ", unguarded);
            var message = $"{unguarded.Count} endpoint(s) declare no permission ([RequirePermission], [SelfService], [PermissionCheckedInCode] or [AllowAnonymous]):{Environment.NewLine}  {list}";
            if (app.Environment.IsDevelopment()) throw new InvalidOperationException(message);
            app.Logger.LogError("{Message}", message);
        }
    }
}
