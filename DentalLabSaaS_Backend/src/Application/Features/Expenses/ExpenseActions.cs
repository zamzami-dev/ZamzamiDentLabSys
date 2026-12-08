using Application.Common.Exceptions;
using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Expenses.Commands
{
    // ============================ Expense queries ============================

    public record GetExpenseByIdQuery(int ExpenseID, int LabID) : IRequest<ExpenseDto?>;

    public class GetExpenseByIdQueryHandler : IRequestHandler<GetExpenseByIdQuery, ExpenseDto?>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetExpenseByIdQueryHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<ExpenseDto?> Handle(GetExpenseByIdQuery request, CancellationToken cancellationToken)
        {
            var expense = await _unitOfWork.Repository<Expense>().GetByIdAsync(request.ExpenseID);
            if (expense == null || expense.IsDeleted || expense.LabID != request.LabID) return null;

            var category = await _unitOfWork.Repository<ExpenseCategory>().GetByIdAsync(expense.ExpenseCategoryID);
            var supplier = expense.SupplierID.HasValue
                ? await _unitOfWork.Repository<Supplier>().GetByIdAsync(expense.SupplierID.Value)
                : null;
            var account = await _unitOfWork.Repository<CashAccount>().GetByIdAsync(expense.CashAccountID);

            return new ExpenseDto
            {
                ExpenseID = expense.ExpenseID,
                ExpenseNumber = expense.ExpenseNumber ?? string.Empty,
                Reference = expense.Reference ?? string.Empty,
                Amount = expense.Amount,
                Date = expense.ExpenseDate.ToString("yyyy-MM-dd"),
                ExpenseCategoryID = expense.ExpenseCategoryID,
                CategoryName = category?.Name ?? string.Empty,
                Status = expense.Status.ToString(),
                SupplierID = expense.SupplierID,
                SupplierName = supplier?.SupplierName ?? string.Empty,
                CashAccountID = expense.CashAccountID,
                CashAccountName = account?.Name ?? string.Empty,
                Notes = expense.Notes
            };
        }
    }

    // ============================ Expense update/delete ============================

    public record UpdateExpenseCommand(UpdateExpenseCommandData Data) : IRequest<bool>;

    public class UpdateExpenseCommandHandler : IRequestHandler<UpdateExpenseCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;

        public UpdateExpenseCommandHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<bool> Handle(UpdateExpenseCommand request, CancellationToken cancellationToken)
        {
            var data = request.Data;
            var expense = await _unitOfWork.Repository<Expense>().GetByIdAsync(data.ExpenseID);
            if (expense == null || expense.IsDeleted || expense.LabID != data.LabID)
                throw new NotFoundException(nameof(Expense), data.ExpenseID);
            if (expense.Status == ExpenseStatus.Cancelled)
                throw new ValidationException(new[] { "A cancelled expense cannot be edited." });
            if (data.Amount <= 0)
                throw new ValidationException(new[] { "Expense amount must be greater than zero." });

            // A posted expense already produced a cash movement. Only descriptive
            // fields may change; amount/account/category changes require cancelling
            // the expense and creating a new one (cash ledger is append-only).
            var changesMoney = data.Amount != expense.Amount ||
                               data.ExpenseCategoryID != expense.ExpenseCategoryID ||
                               data.CashAccountID != expense.CashAccountID ||
                               data.ExpenseDate.Date != expense.ExpenseDate.Date;
            if (changesMoney)
                throw new ValidationException(new[]
                {
                    "Amount, category, account and date cannot be changed after posting. Cancel the expense and create a new one."
                });

            if (data.SupplierID.HasValue)
            {
                var supplier = await _unitOfWork.Repository<Supplier>().GetByIdAsync(data.SupplierID.Value);
                if (supplier == null || supplier.IsDeleted ||
                    (supplier.LabID.HasValue && supplier.LabID != expense.LabID))
                    throw new NotFoundException(nameof(Supplier), data.SupplierID.Value);
            }

            expense.Reference = data.Reference;
            expense.SupplierID = data.SupplierID;
            expense.Notes = data.Notes;
            expense.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.Repository<Expense>().UpdateAsync(expense);

            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }

    public record DeleteExpenseCommand(int ExpenseID, int LabID, int? UserID = null) : IRequest<bool>;

    public class DeleteExpenseCommandHandler : IRequestHandler<DeleteExpenseCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;

        public DeleteExpenseCommandHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<bool> Handle(DeleteExpenseCommand request, CancellationToken cancellationToken)
        {
            var expense = await _unitOfWork.Repository<Expense>().GetByIdAsync(request.ExpenseID);
            if (expense == null || expense.IsDeleted || expense.LabID != request.LabID)
                throw new NotFoundException(nameof(Expense), request.ExpenseID);

            // Reverse the cash movement before removing the document so the ledger stays correct.
            if (expense.Status != ExpenseStatus.Cancelled)
            {
                var original = (await _unitOfWork.Repository<CashTransaction>().FindAsync(
                    t => t.SourceType == "Expense" && t.SourceID == expense.ExpenseID &&
                         t.Direction == CashDirection.Out)).FirstOrDefault();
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
                        Description = $"Deletion of expense {expense.ExpenseNumber}",
                        SourceType = "ExpenseDelete",
                        SourceID = expense.ExpenseID,
                        CreatedByUserID = request.UserID
                    });
                }
            }

            expense.Status = ExpenseStatus.Cancelled;
            expense.IsDeleted = true;
            expense.DeletedAt = DateTime.UtcNow;
            expense.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.Repository<Expense>().UpdateAsync(expense);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }

    // ============================ Expense category CRUD ============================

    public record CreateExpenseCategoryCommand(
        int LabID, CreateExpenseCategoryCommandData Data) : IRequest<int>;

    public class CreateExpenseCategoryCommandHandler
        : IRequestHandler<CreateExpenseCategoryCommand, int>
    {
        private readonly IUnitOfWork _unitOfWork;

        public CreateExpenseCategoryCommandHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<int> Handle(CreateExpenseCategoryCommand request, CancellationToken cancellationToken)
        {
            var data = request.Data;
            var name = (data.Name ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(name))
                throw new ValidationException(new[] { "Expense category name is required." });
            if (data.DefaultAmount < 0)
                throw new ValidationException(new[] { "Default amount cannot be negative." });

            var exists = await _unitOfWork.Repository<ExpenseCategory>()
                .ExistsAsync(c => c.LabID == request.LabID && !c.IsDeleted &&
                                  c.Name.ToLower() == name.ToLower());
            if (exists)
                throw new ValidationException(new[] { "An expense category with this name already exists." });

            var category = new ExpenseCategory
            {
                LabID = request.LabID,
                Name = name,
                NameAr = data.NameAr,
                Type = data.Type,
                DefaultAmount = data.DefaultAmount,
                IsActive = data.IsActive
            };

            await _unitOfWork.Repository<ExpenseCategory>().AddAsync(category);
            await _unitOfWork.SaveChangesAsync();
            return category.ExpenseCategoryID;
        }
    }

    public record UpdateExpenseCategoryCommand(UpdateExpenseCategoryCommandData Data, int LabID) : IRequest<bool>;

    public class UpdateExpenseCategoryCommandHandler : IRequestHandler<UpdateExpenseCategoryCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;

        public UpdateExpenseCategoryCommandHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<bool> Handle(UpdateExpenseCategoryCommand request, CancellationToken cancellationToken)
        {
            var data = request.Data;
            var category = await _unitOfWork.Repository<ExpenseCategory>().GetByIdAsync(data.ExpenseCategoryID);
            if (category == null || category.IsDeleted || category.LabID != request.LabID)
                throw new NotFoundException(nameof(ExpenseCategory), data.ExpenseCategoryID);

            var name = (data.Name ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(name))
                throw new ValidationException(new[] { "Expense category name is required." });
            if (data.DefaultAmount < 0)
                throw new ValidationException(new[] { "Default amount cannot be negative." });

            var exists = await _unitOfWork.Repository<ExpenseCategory>()
                .ExistsAsync(c => c.ExpenseCategoryID != data.ExpenseCategoryID &&
                                  c.LabID == request.LabID && !c.IsDeleted &&
                                  c.Name.ToLower() == name.ToLower());
            if (exists)
                throw new ValidationException(new[] { "An expense category with this name already exists." });

            category.Name = name;
            category.NameAr = data.NameAr;
            category.Type = data.Type;
            category.DefaultAmount = data.DefaultAmount;
            category.IsActive = data.IsActive;
            category.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.Repository<ExpenseCategory>().UpdateAsync(category);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }

    public record DeleteExpenseCategoryCommand(int ExpenseCategoryID, int LabID) : IRequest<bool>;

    public class DeleteExpenseCategoryCommandHandler : IRequestHandler<DeleteExpenseCategoryCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;

        public DeleteExpenseCategoryCommandHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<bool> Handle(DeleteExpenseCategoryCommand request, CancellationToken cancellationToken)
        {
            var category = await _unitOfWork.Repository<ExpenseCategory>().GetByIdAsync(request.ExpenseCategoryID);
            if (category == null || category.IsDeleted || category.LabID != request.LabID)
                throw new NotFoundException(nameof(ExpenseCategory), request.ExpenseCategoryID);

            var used = await _unitOfWork.Repository<Expense>()
                .ExistsAsync(e => e.ExpenseCategoryID == request.ExpenseCategoryID && !e.IsDeleted);
            if (used)
                throw new ValidationException(new[]
                {
                    "This category is used by expenses. Deactivate it instead of deleting."
                });

            category.IsDeleted = true;
            category.DeletedAt = DateTime.UtcNow;
            category.IsActive = false;
            category.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.Repository<ExpenseCategory>().UpdateAsync(category);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }
}
