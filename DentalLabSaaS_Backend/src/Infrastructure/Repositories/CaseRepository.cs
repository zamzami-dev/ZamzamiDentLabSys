using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Infrastructure.Repositories
{
    public class CaseRepository : Repository<Case>, ICaseRepository
    {
        public CaseRepository(ApplicationDbContext context) : base(context) { }

        public async Task<int> GetNextCaseSequenceAsync(int labId, int year)
        {
            // Soft-deleted rows still occupy their unique CaseNumber, so ignore the
            // global soft-delete filter and continue from the highest existing suffix.
            var prefix = $"LAB{labId:D3}-{year}-";
            var numbers = await _dbSet
                .IgnoreQueryFilters()
                .Where(c => c.LabID == labId && c.CaseNumber.StartsWith(prefix))
                .Select(c => c.CaseNumber)
                .ToListAsync();

            return numbers
                .Select(number => int.TryParse(number.Substring(prefix.Length), out var sequence) ? sequence : 0)
                .DefaultIfEmpty(0)
                .Max() + 1;
        }

        public async Task<Case?> GetByCaseNumberAsync(int labId, string caseNumber)
        {
            return await _dbSet
                .Include(c => c.Clinic)
                .Include(c => c.Dentist)
                .Include(c => c.Patient)
                .Include(c => c.CaseItems).ThenInclude(i => i.Product)
                .Include(c => c.CaseSteps).ThenInclude(s => s.StageType)
                .Include(c => c.CaseSteps).ThenInclude(s => s.Technician)
                .FirstOrDefaultAsync(c => c.LabID == labId && c.CaseNumber == caseNumber && !c.IsDeleted);
        }

        public async Task<Case?> GetWithDetailsAsync(int caseId)
        {
            return await _dbSet
                .Include(c => c.Clinic)
                .Include(c => c.Dentist)
                .Include(c => c.Patient)
                .Include(c => c.CaseType)
                .Include(c => c.CaseItems).ThenInclude(i => i.Product).ThenInclude(p => p.Category)
                .Include(c => c.CaseItems).ThenInclude(i => i.Shade)
                .Include(c => c.CaseSteps).ThenInclude(s => s.StageType)
                .Include(c => c.CaseSteps).ThenInclude(s => s.Technician)
                .Include(c => c.CaseSteps).ThenInclude(s => s.AssignedByUser)
                .Include(c => c.CaseSteps).ThenInclude(s => s.CaseItem).ThenInclude(i => i.Product)
                .Include(c => c.StageLogs).ThenInclude(l => l.StageType)
                .Include(c => c.StageLogs).ThenInclude(l => l.Technician)
                .Include(c => c.StageLogs).ThenInclude(l => l.CaseItem).ThenInclude(i => i.Product)
                .Include(c => c.CaseTrials).ThenInclude(t => t.SentByUser)
                .Include(c => c.CaseTrials).ThenInclude(t => t.DecisionByUser)
                .Include(c => c.CaseEvents).ThenInclude(e => e.PerformedByUser)
                .Include(c => c.CaseEvents).ThenInclude(e => e.CaseStep).ThenInclude(s => s.StageType)
                .FirstOrDefaultAsync(c => c.CaseID == caseId && !c.IsDeleted);
        }

        public async Task<IEnumerable<Case>> GetByLabAsync(int labId, CaseStatus? status = null)
        {
            var query = _dbSet
                .Include(c => c.Clinic)
                .Include(c => c.Dentist)
                .Include(c => c.Patient)
                .Include(c => c.CaseItems).ThenInclude(i => i.Product)
                .Where(c => c.LabID == labId && !c.IsDeleted);

            if (status.HasValue)
                query = query.Where(c => c.Status == status.Value);

            return await query.OrderByDescending(c => c.CreatedAt).ToListAsync();
        }

        public async Task<IEnumerable<Case>> GetByClinicAsync(int clinicId)
        {
            return await _dbSet
                .Include(c => c.Dentist)
                .Include(c => c.CaseItems)
                .Where(c => c.ClinicID == clinicId && !c.IsDeleted)
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();
        }

        public async Task<IEnumerable<Case>> GetOverdueCasesAsync(int labId)
        {
            var today = DateTime.Now.Date;
            return await _dbSet
                .Include(c => c.Clinic)
                .Where(c => c.LabID == labId && c.DueDate < today 
                    && c.Status != CaseStatus.Delivered 
                    && c.Status != CaseStatus.Cancelled 
                    && !c.IsDeleted)
                .OrderBy(c => c.DueDate)
                .ToListAsync();
        }

        public async Task<IEnumerable<Case>> GetCasesByDateRangeAsync(int labId, DateTime from, DateTime to)
        {
            return await _dbSet
                .Where(c => c.LabID == labId 
                    && c.ReceivedDate >= from 
                    && c.ReceivedDate <= to 
                    && !c.IsDeleted)
                .ToListAsync();
        }

        public async Task<decimal> GetTotalRevenueAsync(int labId, DateTime from, DateTime to)
        {
            return await _dbSet
                .Where(c => c.LabID == labId 
                    && c.DeliveredDate >= from 
                    && c.DeliveredDate <= to 
                    && !c.IsDeleted)
                .SumAsync(c => c.TotalPrice);
        }
    }
}