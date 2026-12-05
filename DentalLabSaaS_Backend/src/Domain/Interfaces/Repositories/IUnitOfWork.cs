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

        /// <summary>
        /// Atomically reserves <paramref name="count"/> consecutive document numbers
        /// for a lab/document type/year and returns the first reserved number. Safe to
        /// call concurrently from multiple requests.
        /// </summary>
        Task<int> ReserveDocumentNumberAsync(int labId, string documentType, int year, int count);
    }
}