using Domain.Entities;
using Domain.Enums;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Domain.Interfaces.Repositories
{
    public interface ICaseRepository : IRepository<Case>
    {
        Task<Case?> GetByCaseNumberAsync(int labId, string caseNumber);
        Task<int> GetNextCaseSequenceAsync(int labId, int year);
        Task<Case?> GetWithDetailsAsync(int caseId);
        Task<IEnumerable<Case>> GetByLabAsync(int labId, CaseStatus? status = null);
        Task<IEnumerable<Case>> GetByClinicAsync(int clinicId);
        Task<IEnumerable<Case>> GetOverdueCasesAsync(int labId);
        Task<IEnumerable<Case>> GetCasesByDateRangeAsync(int labId, DateTime from, DateTime to);
        Task<decimal> GetTotalRevenueAsync(int labId, DateTime from, DateTime to);
    }
}