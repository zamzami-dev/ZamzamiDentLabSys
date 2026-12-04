using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Infrastructure.Repositories
{
    public class CaseRequestRepository : Repository<CaseRequest>, ICaseRequestRepository
    {
        public CaseRequestRepository(ApplicationDbContext context) : base(context) { }

        public async Task<CaseRequest?> GetWithDetailsAsync(int caseRequestId)
        {
            return await _dbSet
                .Include(r => r.Clinic)
                .Include(r => r.Dentist)
                .Include(r => r.Patient)
                .Include(r => r.RequestedByUser)
                .Include(r => r.ReviewedByUser)
                .Include(r => r.Case)
                .Include(r => r.Items).ThenInclude(i => i.Product)
                .Include(r => r.Items).ThenInclude(i => i.Shade)
                .Include(r => r.Attachments)
                .FirstOrDefaultAsync(r => r.CaseRequestID == caseRequestId && !r.IsDeleted);
        }

        public async Task<IEnumerable<CaseRequest>> GetByLabAsync(int labId, CaseRequestStatus? status = null)
        {
            var query = _dbSet
                .Include(r => r.Clinic)
                .Include(r => r.Dentist)
                .Include(r => r.Patient)
                .Include(r => r.Case)
                .Include(r => r.Items).ThenInclude(i => i.Product)
                .Include(r => r.Items).ThenInclude(i => i.Shade)
                .Include(r => r.Attachments)
                .Where(r => r.LabID == labId && !r.IsDeleted);

            if (status.HasValue)
                query = query.Where(r => r.Status == status.Value);

            return await query.OrderByDescending(r => r.SubmittedAt).ToListAsync();
        }

        public async Task<int> GetNextRequestSequenceAsync(int labId, int year)
        {
            // Soft-deleted requests still keep their number, so look past the filter.
            var prefix = $"REQ-{labId:D3}-{year}-";
            var numbers = await _dbSet
                .IgnoreQueryFilters()
                .Where(r => r.LabID == labId && r.RequestNumber.StartsWith(prefix))
                .Select(r => r.RequestNumber)
                .ToListAsync();

            return numbers
                .Select(number => int.TryParse(number.Substring(prefix.Length), out var sequence) ? sequence : 0)
                .DefaultIfEmpty(0)
                .Max() + 1;
        }
    }
}
