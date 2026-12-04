using System;
using System.Threading.Tasks;

namespace Domain.Interfaces.Repositories
{
    public interface IUnitOfWork : IDisposable
    {
        ILabRepository Labs { get; }
        IUserRepository Users { get; }
        ICaseRepository Cases { get; }
        ICaseRequestRepository CaseRequests { get; }
        IClinicRepository Clinics { get; }
        IInvoiceRepository Invoices { get; }
        IMaterialRepository Materials { get; }
        ITechnicianRepository Technicians { get; }
        IRepository<T> Repository<T>() where T : class;
        Task<int> SaveChangesAsync();
        Task BeginTransactionAsync();
        Task CommitTransactionAsync();
        Task RollbackTransactionAsync();
    }
}