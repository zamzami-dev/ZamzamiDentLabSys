using Application.Common.Exceptions;
using Application.Common.Services;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using MediatR;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Salaries.Commands
{
    public record PaySalaryPaymentCommand(
        int SalaryPaymentID,
        int CashAccountID,
        int LabID,
        DateTime? PaymentDate = null,
        int? UserID = null) : IRequest<bool>;

    public class PaySalaryPaymentCommandHandler : IRequestHandler<PaySalaryPaymentCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;

        public PaySalaryPaymentCommandHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<bool> Handle(PaySalaryPaymentCommand request, CancellationToken cancellationToken)
        {
            var salary = await _unitOfWork.Repository<SalaryPayment>().GetByIdAsync(request.SalaryPaymentID);
            if (salary == null || salary.LabID != request.LabID)
                throw new NotFoundException(nameof(SalaryPayment), request.SalaryPaymentID);
            if (salary.Status != SalaryPaymentStatus.Pending)
                throw new ValidationException(new[] { "Only pending salary payments can be paid." });

            var account = await _unitOfWork.Repository<CashAccount>().GetByIdAsync(request.CashAccountID);
            if (account == null || account.LabID != salary.LabID)
                throw new NotFoundException(nameof(CashAccount), request.CashAccountID);

            var paymentDate = request.PaymentDate ?? DateTime.UtcNow;
            var employeeName = await EmployeeNameResolver.ResolveAsync(
                _unitOfWork, salary.LabID, salary.EmployeeType, salary.EmployeeID)
                ?? $"Employee {salary.EmployeeID}";

            var transaction = new CashTransaction
            {
                LabID = salary.LabID,
                CashAccountID = request.CashAccountID,
                TransactionDate = paymentDate,
                Direction = CashDirection.Out,
                Amount = salary.NetAmount,
                Category = CashTransactionCategory.Salary,
                PartyType = PartyType.Employee,
                PartyID = salary.EmployeeID,
                PartyName = employeeName,
                Reference = $"Salary {salary.PeriodYear}/{salary.PeriodMonth:D2}",
                Description = "Salary payment",
                SourceType = "SalaryPayment",
                SourceID = salary.SalaryPaymentID,
                CreatedByUserID = request.UserID
            };

            await _unitOfWork.Repository<CashTransaction>().AddAsync(transaction);
            await _unitOfWork.SaveChangesAsync();

            salary.CashAccountID = request.CashAccountID;
            salary.CashTransactionID = transaction.CashTransactionID;
            salary.PaymentDate = paymentDate;
            salary.Status = SalaryPaymentStatus.Paid;
            salary.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.Repository<SalaryPayment>().UpdateAsync(salary);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }

    public record CancelSalaryPaymentCommand(int SalaryPaymentID, int LabID, int? UserID = null) : IRequest<bool>;

    public class CancelSalaryPaymentCommandHandler : IRequestHandler<CancelSalaryPaymentCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;

        public CancelSalaryPaymentCommandHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<bool> Handle(CancelSalaryPaymentCommand request, CancellationToken cancellationToken)
        {
            var salary = await _unitOfWork.Repository<SalaryPayment>().GetByIdAsync(request.SalaryPaymentID);
            if (salary == null || salary.LabID != request.LabID)
                throw new NotFoundException(nameof(SalaryPayment), request.SalaryPaymentID);
            if (salary.Status == SalaryPaymentStatus.Cancelled) return false;

            if (salary.Status == SalaryPaymentStatus.Paid && salary.CashTransactionID.HasValue)
            {
                var original = await _unitOfWork.Repository<CashTransaction>()
                    .GetByIdAsync(salary.CashTransactionID.Value);

                if (original != null)
                {
                    await _unitOfWork.Repository<CashTransaction>().AddAsync(new CashTransaction
                    {
                        LabID = original.LabID,
                        CashAccountID = original.CashAccountID,
                        TransactionDate = DateTime.UtcNow,
                        Direction = CashDirection.In,
                        Amount = original.Amount,
                        Category = CashTransactionCategory.Adjustment,
                        PartyType = original.PartyType,
                        PartyID = original.PartyID,
                        PartyName = original.PartyName,
                        Reference = original.Reference,
                        Description = $"Cancellation of salary payment #{salary.SalaryPaymentID}",
                        SourceType = "SalaryCancel",
                        SourceID = salary.SalaryPaymentID,
                        CreatedByUserID = request.UserID
                    });
                }
            }

            salary.Status = SalaryPaymentStatus.Cancelled;
            salary.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.Repository<SalaryPayment>().UpdateAsync(salary);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }

    public record UpdateSalaryPaymentCommand(
        int SalaryPaymentID,
        decimal Allowances,
        decimal Deductions,
        int LabID,
        int? UserID = null) : IRequest<bool>;

    public class UpdateSalaryPaymentCommandHandler : IRequestHandler<UpdateSalaryPaymentCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;

        public UpdateSalaryPaymentCommandHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<bool> Handle(UpdateSalaryPaymentCommand request, CancellationToken cancellationToken)
        {
            var salary = await _unitOfWork.Repository<SalaryPayment>().GetByIdAsync(request.SalaryPaymentID);
            if (salary == null || salary.LabID != request.LabID)
                throw new NotFoundException(nameof(SalaryPayment), request.SalaryPaymentID);
            if (salary.Status != SalaryPaymentStatus.Pending)
                throw new ValidationException(new[] { "Only pending salary payments can be edited." });
            if (request.Allowances < 0 || request.Deductions < 0)
                throw new ValidationException(new[] { "Allowances and deductions cannot be negative." });

            var net = salary.BasicSalary + request.Allowances - request.Deductions;
            if (net <= 0)
                throw new ValidationException(new[] { "Net salary amount must be greater than zero." });

            salary.Allowances = request.Allowances;
            salary.Deductions = request.Deductions;
            salary.NetAmount = net;
            salary.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.Repository<SalaryPayment>().UpdateAsync(salary);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }
}
