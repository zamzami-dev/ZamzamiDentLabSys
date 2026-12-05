using Application.Common.Exceptions;
using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Suppliers.Queries
{
    public record GetSupplierStatementQuery(int SupplierID) : IRequest<SupplierStatementDto>;

    public class GetSupplierStatementQueryHandler : IRequestHandler<GetSupplierStatementQuery, SupplierStatementDto>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public GetSupplierStatementQueryHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<SupplierStatementDto> Handle(GetSupplierStatementQuery request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var supplier = await _unitOfWork.Repository<Supplier>().GetByIdAsync(request.SupplierID);
            if (supplier == null || supplier.IsDeleted ||
                (supplier.LabID.HasValue && supplier.LabID != labId))
                throw new NotFoundException(nameof(Supplier), request.SupplierID);

            var purchases = (await _unitOfWork.Repository<Purchase>()
                .FindAsync(p => p.SupplierID == request.SupplierID))
                .Where(p => p.Status != PurchaseStatus.Cancelled)
                .OrderByDescending(p => p.PurchaseDate)
                .ToList();

            var purchaseIds = purchases.Select(p => p.PurchaseID).ToHashSet();
            var payments = (await _unitOfWork.Repository<PurchasePayment>().GetAllAsync())
                .Where(p => purchaseIds.Contains(p.PurchaseID))
                .OrderByDescending(p => p.PaymentDate)
                .ToList();

            var accounts = (await _unitOfWork.Repository<CashAccount>().GetAllAsync())
                .ToDictionary(a => a.CashAccountID, a => a.Name);

            var lines = purchases.Select(p => new SupplierStatementLineDto
            {
                PurchaseID = p.PurchaseID,
                PurchaseNumber = p.PurchaseNumber,
                PurchaseDate = p.PurchaseDate.ToString("yyyy-MM-dd"),
                TotalAmount = p.SubTotal + p.TaxAmount,
                AmountPaid = p.AmountPaid,
                Balance = p.SubTotal + p.TaxAmount - p.AmountPaid,
                Status = p.Status.ToString()
            }).ToList();

            return new SupplierStatementDto
            {
                SupplierID = supplier.SupplierID,
                SupplierName = supplier.SupplierName,
                TotalPurchases = lines.Sum(l => l.TotalAmount),
                TotalPaid = lines.Sum(l => l.AmountPaid),
                Balance = lines.Sum(l => l.Balance),
                Purchases = lines,
                Payments = payments.Select(p => new PurchasePaymentDto
                {
                    PurchasePaymentID = p.PurchasePaymentID,
                    PurchaseID = p.PurchaseID,
                    Amount = p.Amount,
                    Method = p.Method,
                    Reference = p.Reference,
                    CashAccountID = p.CashAccountID,
                    CashAccountName = accounts.TryGetValue(p.CashAccountID, out var name) ? name : "",
                    CashTransactionID = p.CashTransactionID,
                    PaymentDate = p.PaymentDate.ToString("yyyy-MM-dd")
                }).ToList()
            };
        }
    }
}
