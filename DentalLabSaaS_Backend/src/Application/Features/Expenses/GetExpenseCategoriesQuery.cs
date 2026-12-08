using Application.DTOs;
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
    public record GetExpenseCategoriesQuery(int LabID = 0) : IRequest<IEnumerable<ExpenseCategoryDto>>;

    public class GetExpenseCategoriesQueryHandler : IRequestHandler<GetExpenseCategoriesQuery, IEnumerable<ExpenseCategoryDto>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetExpenseCategoriesQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<IEnumerable<ExpenseCategoryDto>> Handle(GetExpenseCategoriesQuery request, CancellationToken cancellationToken)
        {
            var categories = await _unitOfWork.Repository<ExpenseCategory>()
                .FindAsync(e => e.LabID == request.LabID && !e.IsDeleted);

            return categories
                .OrderBy(c => c.Type)
                .ThenBy(c => c.Name)
                .Select(c => new ExpenseCategoryDto
                {
                    ExpenseCategoryID = c.ExpenseCategoryID,
                    Name = c.Name,
                    NameAr = c.NameAr,
                    Type = c.Type.ToString(),
                    DefaultAmount = c.DefaultAmount,
                    IsActive = c.IsActive
                })
                .ToList();
        }
    }
}