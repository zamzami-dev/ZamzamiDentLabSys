using Domain.Interfaces.Repositories;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Storage;
using System;
using System.Threading.Tasks;

namespace Infrastructure.Repositories
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly ApplicationDbContext _context;
        private IDbContextTransaction? _transaction;
        private bool _disposed;

        public ILabRepository Labs { get; }
        public IUserRepository Users { get; }
        public ICaseRepository Cases { get; }
        public ICaseRequestRepository CaseRequests { get; }
        public IClinicRepository Clinics { get; }
        public IInvoiceRepository Invoices { get; }
        public IMaterialRepository Materials { get; }
        public ITechnicianRepository Technicians { get; }

        public UnitOfWork(ApplicationDbContext context)
        {
            _context = context;
            Labs = new LabRepository(context);
            Users = new UserRepository(context);
            Cases = new CaseRepository(context);
            CaseRequests = new CaseRequestRepository(context);
            Clinics = new ClinicRepository(context);
            Invoices = new InvoiceRepository(context);
            Materials = new MaterialRepository(context);
            Technicians = new TechnicianRepository(context);
        }

        public IRepository<T> Repository<T>() where T : class
        {
            return new Repository<T>(_context);
        }

        public async Task<int> SaveChangesAsync()
        {
            return await _context.SaveChangesAsync();
        }

        public async Task BeginTransactionAsync()
        {
            _transaction = await _context.Database.BeginTransactionAsync();
        }

        public async Task CommitTransactionAsync()
        {
            if (_transaction != null)
            {
                await _transaction.CommitAsync();
                await _transaction.DisposeAsync();
                _transaction = null;
            }
        }

        public async Task RollbackTransactionAsync()
        {
            if (_transaction != null)
            {
                await _transaction.RollbackAsync();
                await _transaction.DisposeAsync();
                _transaction = null;
            }
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed && disposing)
            {
                _context.Dispose();
                _transaction?.Dispose();
            }
            _disposed = true;
        }
    }
}