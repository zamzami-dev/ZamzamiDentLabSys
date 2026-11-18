using Domain.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Domain.Interfaces.Repositories
{
    public interface IMaterialRepository : IRepository<Material>
    {
        Task<IEnumerable<Material>> GetLowStockAsync(int labId);
        Task<IEnumerable<Material>> GetByLabAsync(int labId);
        Task<Material?> GetByNameAsync(int labId, string name);
    }
}