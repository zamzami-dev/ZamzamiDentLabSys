using Application.Common.Services;
using Application.DTOs;
using Application.Features.Salaries.Queries;
using Domain.Entities;
using Domain.Enums;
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
        int PageSize = 25,
        string? Status = null)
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

            var technicianNames = await EmployeeNameResolver.GetTechnicianNamesAsync(_unitOfWork, request.LabID);
            var userNames = await EmployeeNameResolver.GetUserNamesAsync(_unitOfWork, request.LabID);

            var query = salaries.AsQueryable();

            if (request.EmployeeID.HasValue)
                query = query.Where(e => e.EmployeeID == request.EmployeeID.Value);

            if (request.PeriodYear.HasValue)
                query = query.Where(e => e.PeriodYear == request.PeriodYear.Value);

            if (request.PeriodMonth.HasValue)
                query = query.Where(e => e.PeriodMonth == request.PeriodMonth.Value);

            if (!string.IsNullOrWhiteSpace(request.Status) &&
                Enum.TryParse<SalaryPaymentStatus>(request.Status, true, out var status))
                query = query.Where(e => e.Status == status);

            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
                query = query.Where(e => (e.Notes ?? string.Empty).ToLowerInvariant().Contains(request.SearchTerm.ToLowerInvariant()));

            var page = Math.Max(1, request.Page);
            var pageSize = Math.Clamp(request.PageSize, 1, 200);
            var items = query
                .OrderByDescending(e => e.PaymentDate)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .AsEnumerable()
                .Select(e => new SalaryPaymentDto
                {
                    SalaryPaymentID = e.SalaryPaymentID,
                    SalaryNumber = e.SalaryNumber,
                    EmployeeID = e.EmployeeID,
                    EmployeeType = e.EmployeeType.ToString(),
                    EmployeeName = e.EmployeeType == EmployeeType.Technician
                        ? (technicianNames.TryGetValue(e.EmployeeID, out var technicianName) ? technicianName : string.Empty)
                        : (userNames.TryGetValue(e.EmployeeID, out var userName) ? userName : string.Empty),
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