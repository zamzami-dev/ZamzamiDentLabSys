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

            var items = expenses
                .Where(e => !request.CategoryID.HasValue || e.ExpenseCategoryID == request.CategoryID.Value)
                .Where(e => string.IsNullOrWhiteSpace(request.SearchTerm) ||
                    e.Reference!.ToLowerInvariant().Contains(request.SearchTerm.ToLowerInvariant()))
                .OrderByDescending(e => e.ExpenseDate)
                .Select(e => new ExpenseDto
                {
                    ExpenseID = e.ExpenseID,
                    Reference = e.Reference ?? "",
                    Amount = e.Amount,
                    Date = e.ExpenseDate.ToString("yyyy-MM-dd"),
                    CategoryName = e.ExpenseCategory?.Name ?? "",
                    Status = e.Status.ToString(),
                    SupplierName = e.Supplier?.SupplierName ?? "",
                })
                .Skip((request.Page - 1) * request.PageSize)
                .Take(request.PageSize)
                .ToList();

            return items;
        }
    }
}