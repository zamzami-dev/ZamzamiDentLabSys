using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System;
using System.Data;
using System.Data.Common;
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

        public UnitOfWork(ApplicationDbContext context, ICurrentUserService currentUser)
        {
            _context = context;
            Labs = new LabRepository(context);
            Users = new UserRepository(context, currentUser);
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

        public async Task<int> ReserveDocumentNumberAsync(
            int labId, string documentType, int year, int count)
        {
            if (count <= 0) count = 1;

            var connection = _context.Database.GetDbConnection();
            var shouldClose = connection.State != ConnectionState.Open;
            if (shouldClose) await connection.OpenAsync();

            try
            {
                await using var command = connection.CreateCommand();
                command.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();
                command.CommandText = @"
DECLARE @result TABLE (Number INT);

UPDATE [DocumentSequences] WITH (UPDLOCK, HOLDLOCK)
SET LastNumber = LastNumber + @count
OUTPUT deleted.LastNumber + 1 INTO @result(Number)
WHERE LabID = @labId AND DocumentType = @documentType AND Year = @year;

IF @@ROWCOUNT = 0
BEGIN
    INSERT INTO [DocumentSequences] (LabID, DocumentType, Year, LastNumber)
    VALUES (@labId, @documentType, @year, @count);
    SELECT 1;
END
ELSE
    SELECT Number FROM @result;";

                AddParameter(command, "@labId", DbType.Int32, labId);
                AddParameter(command, "@documentType", DbType.String, documentType);
                AddParameter(command, "@year", DbType.Int32, year);
                AddParameter(command, "@count", DbType.Int32, count);

                var value = await command.ExecuteScalarAsync();
                return value == null || value == DBNull.Value ? 1 : Convert.ToInt32(value);
            }
            finally
            {
                if (shouldClose) await connection.CloseAsync();
            }
        }

        private static void AddParameter(DbCommand command, string name, DbType type, object value)
        {
            var parameter = command.CreateParameter();
            parameter.ParameterName = name;
            parameter.DbType = type;
            parameter.Value = value ?? DBNull.Value;
            command.Parameters.Add(parameter);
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