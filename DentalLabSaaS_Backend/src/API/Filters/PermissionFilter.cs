using Domain.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace API.Filters
{
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = true)]
    public class PermissionAttribute : Attribute, IAsyncAuthorizationFilter
    {
        private readonly string _permission;

        public PermissionAttribute(string permission)
        {
            _permission = permission;
        }

        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            var currentUserService = context.HttpContext.RequestServices.GetRequiredService<ICurrentUserService>();

            if (!currentUserService.IsAuthenticated)
            {
                context.Result = new UnauthorizedResult();
                return;
            }

            var hasPermission = await currentUserService.HasPermissionAsync(_permission);
            if (!hasPermission)
            {
                context.Result = new ForbidResult();
            }
        }
    }

    /// <summary>
    /// Succeeds when the current user holds at least one of the supplied permissions.
    /// Useful for endpoints shared by different job functions, such as a delivery
    /// driver confirming delivery or an operator changing a case status.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = true)]
    public class PermissionAnyAttribute : Attribute, IAsyncAuthorizationFilter
    {
        private readonly string[] _permissions;

        public PermissionAnyAttribute(params string[] permissions)
        {
            _permissions = permissions ?? Array.Empty<string>();
        }

        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            var currentUserService = context.HttpContext.RequestServices.GetRequiredService<ICurrentUserService>();

            if (!currentUserService.IsAuthenticated)
            {
                context.Result = new UnauthorizedResult();
                return;
            }

            if (_permissions.Length == 0)
            {
                context.Result = new ForbidResult();
                return;
            }

            foreach (var permission in _permissions)
            {
                if (await currentUserService.HasPermissionAsync(permission))
                    return;
            }

            context.Result = new ForbidResult();
        }
    }
}
