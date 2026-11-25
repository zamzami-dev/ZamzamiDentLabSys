using Domain.Entities;
using Domain.Enums;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Domain.Interfaces.Repositories
{
    public interface IInvoiceRepository : IRepository<Invoice>
    {
        Task<Invoice?> GetWithDetailsAsync(int invoiceId);
        Task<IEnumerable<Invoice>> GetByLabAsync(int labId, InvoiceStatus? status = null);
        Task<IEnumerable<Invoice>> GetByClinicAsync(int clinicId);
        Task<IEnumerable<Invoice>> GetOverdueAsync(int labId);
        Task<decimal> GetOutstandingBalanceAsync(int clinicId);
    }
}