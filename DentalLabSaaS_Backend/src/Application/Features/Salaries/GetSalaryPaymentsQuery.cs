using Application.DTOs;
using Application.Features.Salaries.Queries;
using Domain.Entities;
using Domain.Interfaces.Repositories;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Salaries.Queries
{
    public record GetSalaryPaymentsQuery(
        int LabID,
        int? EmployeeID = null,
        int? PeriodYear = null,
        int? PeriodMonth = null,
        string? SearchTerm = null,
        int Page = 1,
        int PageSize = 25)
        : IRequest<IEnumerable<SalaryPaymentDto>>;

    public class GetSalaryPaymentsQueryHandler : IRequestHandler<GetSalaryPaymentsQuery, IEnumerable<SalaryPaymentDto>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetSalaryPaymentsQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<IEnumerable<SalaryPaymentDto>> Handle(GetSalaryPaymentsQuery request, CancellationToken cancellationToken)
        {
            var salaries = await _unitOfWork.Repository<SalaryPayment>()
                .FindAsync(e => e.LabID == request.LabID && !e.IsDeleted);

            var query = salaries.AsQueryable();

            if (request.EmployeeID.HasValue)
                query = query.Where(e => e.EmployeeID == request.EmployeeID.Value);

            if (request.PeriodYear.HasValue)
                query = query.Where(e => e.PeriodYear == request.PeriodYear.Value);

            if (request.PeriodMonth.HasValue)
                query = query.Where(e => e.PeriodMonth == request.PeriodMonth.Value);

            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
                query = query.Where(e => e.Notes!.ToLowerInvariant().Contains(request.SearchTerm.ToLowerInvariant()));

            var items = query
                .OrderByDescending(e => e.PaymentDate)
                .Select(e => new SalaryPaymentDto
                {
                    SalaryPaymentID = e.SalaryPaymentID,
                    PaymentType = e.PaymentType.ToString(),
                    PeriodYear = e.PeriodYear,
                    PeriodMonth = e.PeriodMonth,
                    BasicSalary = e.BasicSalary,
                    Allowances = e.Allowances,
                    Deductions = e.Deductions,
                    NetAmount = e.NetAmount,
                    PaymentDate = e.PaymentDate.ToString("yyyy-MM-dd"),
                    Status = e.Status.ToString(),
                    Notes = e.Notes ?? "",
                })
                .ToList();

            return items;
        }
    }
}