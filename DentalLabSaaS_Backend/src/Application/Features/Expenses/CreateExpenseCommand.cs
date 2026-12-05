using Application.Common.Exceptions;
using Application.Common.Services;
using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using MediatR;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Expenses.Commands
{
    public record CreateExpenseCommandData
    {
        public string Reference { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public int ExpenseCategoryID { get; set; }
        public int? SupplierID { get; set; }
        public int LabID { get; set; }
        public int CashAccountID { get; set; }
        public string? Notes { get; set; }
        public DateTime ExpenseDate { get; set; } = DateTime.UtcNow;
        public int? UserID { get; set; }
    }

    public record CreateExpenseCommand(CreateExpenseCommandData Data) : IRequest<int>;

    public class CreateExpenseCommandHandler : IRequestHandler<CreateExpenseCommand, int>
    {
        private readonly IUnitOfWork _unitOfWork;

        public CreateExpenseCommandHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<int> Handle(CreateExpenseCommand request, CancellationToken cancellationToken)
        {
            var data = request.Data;

            if (data.Amount <= 0)
                throw new ValidationException(new[] { "Expense amount must be greater than zero." });

            var category = await _unitOfWork.Repository<ExpenseCategory>().GetByIdAsync(data.ExpenseCategoryID);
            if (category == null || category.IsDeleted || category.LabID != data.LabID)
                throw new NotFoundException(nameof(ExpenseCategory), data.ExpenseCategoryID);

            var lab = await _unitOfWork.Repository<Lab>().GetByIdAsync(data.LabID);
            if (lab == null) throw new NotFoundException(nameof(Lab), data.LabID);

            var cashAccount = await _unitOfWork.Repository<CashAccount>().GetByIdAsync(data.CashAccountID);
            if (cashAccount == null || cashAccount.IsDeleted || cashAccount.LabID != data.LabID)
                throw new NotFoundException(nameof(CashAccount), data.CashAccountID);

            if (data.SupplierID.HasValue)
            {
                var supplier = await _unitOfWork.Repository<Supplier>().GetByIdAsync(data.SupplierID.Value);
                if (supplier == null || supplier.IsDeleted ||
                    (supplier.LabID.HasValue && supplier.LabID != data.LabID))
                    throw new NotFoundException(nameof(Supplier), data.SupplierID.Value);
            }

            var year = data.ExpenseDate.Year;
            var expenseNumber = await DocumentNumberGenerator.NextAsync(
                _unitOfWork, data.LabID, "EXP", $"EXP-{year}", year);

            var expense = new Expense
            {
                LabID = data.LabID,
                ExpenseNumber = expenseNumber,
                ExpenseCategoryID = data.ExpenseCategoryID,
                Amount = data.Amount,
                Reference = data.Reference,
                ExpenseDate = data.ExpenseDate,
                Status = ExpenseStatus.Paid,
                SupplierID = data.SupplierID,
                CashAccountID = data.CashAccountID,
                Notes = data.Notes
            };

            await _unitOfWork.Repository<Expense>().AddAsync(expense);
            await _unitOfWork.SaveChangesAsync();

            // Create corresponding cash transaction
            var transaction = new CashTransaction
            {
                LabID = data.LabID,
                CashAccountID = data.CashAccountID,
                TransactionDate = data.ExpenseDate,
                Direction = CashDirection.Out,
                Amount = data.Amount,
                Category = CashTransactionCategory.Expense,
                PartyType = data.SupplierID.HasValue ? PartyType.Supplier : PartyType.Other,
                PartyID = data.SupplierID,
                PartyName = data.SupplierID.HasValue
                    ? (await _unitOfWork.Repository<Supplier>().GetByIdAsync(data.SupplierID.Value))?.SupplierName ?? ""
                    : "",
                Reference = data.Reference,
                Description = "Expense payment",
                SourceType = "Expense",
                SourceID = expense.ExpenseID,
                CreatedByUserID = data.UserID
            };

            await _unitOfWork.Repository<CashTransaction>().AddAsync(transaction);
            await _unitOfWork.SaveChangesAsync();

            return expense.ExpenseID;
        }
    }
}