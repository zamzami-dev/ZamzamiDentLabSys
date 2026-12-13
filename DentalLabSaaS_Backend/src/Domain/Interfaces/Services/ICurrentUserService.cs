using System.Threading.Tasks;

namespace Domain.Interfaces.Services
{
    public interface ICurrentUserService
    {
        int? UserId { get; }
        int? LabId { get; }
        int? LinkedEntityId { get; }
        string? LinkedEntityType { get; }
        string? RoleName { get; }
        string? UserName { get; }
        bool IsAuthenticated { get; }
        Task<bool> HasPermissionAsync(string permission);
    }
}