using Application.DTOs;
using Application.Features.Expenses.Queries;
using Domain.Entities;
using Domain.Interfaces.Repositories;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Expenses.Queries
{
    public record GetExpenseListQuery(
        int LabID,
        int? CategoryID = null,
        string? SearchTerm = null,
        int Page = 1,
        int PageSize = 25)
        : IRequest<IEnumerable<ExpenseDto>>;

    public class GetExpenseListQueryHandler : IRequestHandler<GetExpenseListQuery, IEnumerable<ExpenseDto>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetExpenseListQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<IEnumerable<ExpenseDto>> Handle(GetExpenseListQuery request, CancellationToken cancellationToken)
        {
            var expenses = await _unitOfWork.Repository<Expense>()
                .FindAsync(e => e.LabID == request.LabID && !e.IsDeleted);

            var categories = (await _unitOfWork.Repository<ExpenseCategory>()
                .FindAsync(c => c.LabID == request.LabID))
                .ToDictionary(c => c.ExpenseCategoryID, c => c.Name);
            var suppliers = (await _unitOfWork.Repository<Supplier>()
                .FindAsync(s => s.LabID == request.LabID))
                .ToDictionary(s => s.SupplierID, s => s.SupplierName);
            var accounts = (await _unitOfWork.Repository<CashAccount>()
                .FindAsync(a => a.LabID == request.LabID))
                .ToDictionary(a => a.CashAccountID, a => a.Name);

            var items = expenses
                .Where(e => !request.CategoryID.HasValue || e.ExpenseCategoryID == request.CategoryID.Value)
                .Where(e => string.IsNullOrWhiteSpace(request.SearchTerm) ||
                    (e.Reference ?? string.Empty).ToLowerInvariant().Contains(request.SearchTerm.ToLowerInvariant()) ||
                    (e.ExpenseNumber ?? string.Empty).ToLowerInvariant().Contains(request.SearchTerm.ToLowerInvariant()))
                .OrderByDescending(e => e.ExpenseDate)
                .Select(e => new ExpenseDto
                {
                    ExpenseID = e.ExpenseID,
                    ExpenseNumber = e.ExpenseNumber ?? "",
                    Reference = e.Reference ?? "",
                    Amount = e.Amount,
                    Date = e.ExpenseDate.ToString("yyyy-MM-dd"),
                    ExpenseCategoryID = e.ExpenseCategoryID,
                    CategoryName = categories.TryGetValue(e.ExpenseCategoryID, out var categoryName) ? categoryName : "",
                    Status = e.Status.ToString(),
                    SupplierID = e.SupplierID,
                    SupplierName = e.SupplierID.HasValue &&
                        suppliers.TryGetValue(e.SupplierID.Value, out var supplierName) ? supplierName : "",
                    CashAccountID = e.CashAccountID,
                    CashAccountName = accounts.TryGetValue(e.CashAccountID, out var accountName) ? accountName : "",
                    Notes = e.Notes,
                })
                .Skip((request.Page - 1) * request.PageSize)
                .Take(request.PageSize)
                .ToList();

            return items;
        }
    }
}