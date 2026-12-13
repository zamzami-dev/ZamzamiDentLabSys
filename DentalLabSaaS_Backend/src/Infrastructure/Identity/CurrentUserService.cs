using Application.Common.Security;
using Domain.Interfaces.Services;
using Microsoft.AspNetCore.Http;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace Infrastructure.Identity
{
    public class CurrentUserService : ICurrentUserService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public CurrentUserService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public int? UserId => GetClaimValue(ClaimTypes.NameIdentifier);
        public int? LabId => GetClaimValue("LabId");
        public int? LinkedEntityId => GetClaimValue("LinkedEntityID");
        public string? LinkedEntityType => _httpContextAccessor.HttpContext?.User?.FindFirst("LinkedEntityType")?.Value;
        public string? RoleName => _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.Role)?.Value;
        public string? UserName => _httpContextAccessor.HttpContext?.User?.Identity?.Name;
        public bool IsAuthenticated => _httpContextAccessor.HttpContext?.User?.Identity?.IsAuthenticated ?? false;

        public Task<bool> HasPermissionAsync(string permission)
        {
            var claims = _httpContextAccessor.HttpContext?.User?.FindAll(PermissionCatalog.ClaimType);
            if (claims == null)
                return Task.FromResult(false);

            var permissions = claims.Select(c => c.Value).ToList();
            return Task.FromResult(
                permissions.Contains(PermissionCatalog.FullAccess) || permissions.Contains(permission));
        }

        private int? GetClaimValue(string claimType)
        {
            var claim = _httpContextAccessor.HttpContext?.User?.FindFirst(claimType);
            if (claim != null && int.TryParse(claim.Value, out var value))
                return value;
            return null;
        }
    }
}