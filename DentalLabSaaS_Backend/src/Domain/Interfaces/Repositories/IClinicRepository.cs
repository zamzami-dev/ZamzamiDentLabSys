using Domain.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Domain.Interfaces.Repositories
{
    public interface IClinicRepository : IRepository<Clinic>
    {
        Task<IEnumerable<Clinic>> GetByLabAsync(int labId);
        Task<Clinic?> GetWithDetailsAsync(int clinicId);
    }
}