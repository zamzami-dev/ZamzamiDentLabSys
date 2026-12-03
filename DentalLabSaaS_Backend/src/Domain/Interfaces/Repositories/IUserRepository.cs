using Domain.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Domain.Interfaces.Repositories
{
    public interface IUserRepository : IRepository<User>
    {
        Task<User?> GetByUsernameAsync(int labId, string username);
        Task<User?> GetByIdWithRoleAsync(int id);
        Task<IEnumerable<User>> GetByLabAsync(int labId);
        Task<bool> IsUsernameUniqueAsync(int labId, string username, int? excludeId = null);

        // Role permission claims (stored in AspNetRoleClaims with ClaimType = "permission").
        Task<List<string>> GetRolePermissionsAsync(int roleId);
        Task<Dictionary<int, List<string>>> GetAllRolePermissionsAsync();
        Task ReplaceRolePermissionsAsync(int roleId, IEnumerable<string> permissions);
    }
}