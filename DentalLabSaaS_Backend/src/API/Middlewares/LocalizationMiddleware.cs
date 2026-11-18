using Microsoft.AspNetCore.Http;
using System.Globalization;
using System.Threading.Tasks;

namespace API.Middlewares
{
    public class LocalizationMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly string[] _supportedCultures = { "en-US", "ar-SA" };

        public LocalizationMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var culture = context.Request.Headers["Accept-Language"].FirstOrDefault() ?? "en-US";

            if (!_supportedCultures.Contains(culture))
                culture = "en-US";

            var cultureInfo = new CultureInfo(culture);
            CultureInfo.CurrentCulture = cultureInfo;
            CultureInfo.CurrentUICulture = cultureInfo;

            await _next(context);
        }
    }
}