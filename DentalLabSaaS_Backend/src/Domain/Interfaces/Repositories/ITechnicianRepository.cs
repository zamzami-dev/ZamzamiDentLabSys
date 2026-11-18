using Domain.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Domain.Interfaces.Repositories
{
    public interface ITechnicianRepository : IRepository<Technician>
    {
        Task<IEnumerable<Technician>> GetByLabAsync(int labId);
        Task<IEnumerable<Technician>> GetActiveAsync(int labId);
    }
}