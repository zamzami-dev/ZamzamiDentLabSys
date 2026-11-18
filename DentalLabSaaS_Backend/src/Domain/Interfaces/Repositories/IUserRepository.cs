using Domain.Entities;
using System.Threading.Tasks;

namespace Domain.Interfaces.Repositories
{
    public interface IUserRepository : IRepository<User>
    {
        Task<User?> GetByUsernameAsync(int labId, string username);
        Task<bool> IsUsernameUniqueAsync(int labId, string username, int? excludeId = null);
    }
}