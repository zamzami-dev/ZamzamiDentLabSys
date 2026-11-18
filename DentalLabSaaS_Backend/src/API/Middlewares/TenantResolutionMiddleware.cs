using Domain.Interfaces.Services;
using Microsoft.AspNetCore.Http;
using System.Threading.Tasks;

namespace API.Middlewares
{
    public class TenantResolutionMiddleware
    {
        private readonly RequestDelegate _next;

        public TenantResolutionMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // Resolve tenant from JWT token or header
            var labId = context.Request.Headers["X-Lab-ID"].FirstOrDefault();
            if (!string.IsNullOrEmpty(labId))
            {
                context.Items["LabId"] = labId;
            }

            await _next(context);
        }
    }
}