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
    public class InvoiceRepository : Repository<Invoice>, IInvoiceRepository
    {
        public InvoiceRepository(ApplicationDbContext context) : base(context) { }

        public async Task<IEnumerable<Invoice>> GetByLabAsync(int labId, InvoiceStatus? status = null)
        {
            var query = _dbSet
                .Include(i => i.Clinic)
                .Include(i => i.InvoiceLines)
                .Where(i => i.LabID == labId && !i.IsDeleted);

            if (status.HasValue)
                query = query.Where(i => i.Status == status.Value);

            return await query.OrderByDescending(i => i.CreatedAt).ToListAsync();
        }

        public async Task<Invoice?> GetWithDetailsAsync(int invoiceId)
        {
            return await _dbSet
                .Include(i => i.Clinic)
                .Include(i => i.InvoiceLines)
                .Include(i => i.Payments)
                .FirstOrDefaultAsync(i => i.InvoiceID == invoiceId && !i.IsDeleted);
        }

        public async Task<IEnumerable<Invoice>> GetByClinicAsync(int clinicId)
        {
            return await _dbSet
                .Include(i => i.InvoiceLines)
                .Include(i => i.Payments)
                .Where(i => i.ClinicID == clinicId && !i.IsDeleted)
                .OrderByDescending(i => i.CreatedAt)
                .ToListAsync();
        }

        public async Task<IEnumerable<Invoice>> GetOverdueAsync(int labId)
        {
            var today = DateTime.Now.Date;
            return await _dbSet
                .Include(i => i.Clinic)
                .Where(i => i.LabID == labId 
                    && i.DueDate < today 
                    && i.Status != InvoiceStatus.Paid 
                    && i.Status != InvoiceStatus.Cancelled 
                    && !i.IsDeleted)
                .OrderBy(i => i.DueDate)
                .ToListAsync();
        }

        public async Task<decimal> GetOutstandingBalanceAsync(int clinicId)
        {
            return await _dbSet
                .Where(i => i.ClinicID == clinicId 
                    && i.Status != InvoiceStatus.Paid 
                    && i.Status != InvoiceStatus.Cancelled 
                    && !i.IsDeleted)
                .SumAsync(i => i.Balance);
        }
    }
}