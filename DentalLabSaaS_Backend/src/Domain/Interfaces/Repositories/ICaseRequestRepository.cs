using Domain.Entities;
using Domain.Enums;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Domain.Interfaces.Repositories
{
    public interface ICaseRequestRepository : IRepository<CaseRequest>
    {
        Task<CaseRequest?> GetWithDetailsAsync(int caseRequestId);
        Task<IEnumerable<CaseRequest>> GetByLabAsync(int labId, CaseRequestStatus? status = null);
        Task<int> GetNextRequestSequenceAsync(int labId, int year);
    }
}
