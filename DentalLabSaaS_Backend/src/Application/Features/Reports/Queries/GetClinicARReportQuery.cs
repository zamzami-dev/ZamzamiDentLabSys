using Application.DTOs;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using MediatR;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Reports.Queries
{
    public record GetClinicARReportQuery(int LabID) : IRequest<List<ClinicARReportDto>>;

    public class GetClinicARReportQueryHandler : IRequestHandler<GetClinicARReportQuery, List<ClinicARReportDto>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetClinicARReportQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<List<ClinicARReportDto>> Handle(GetClinicARReportQuery request, CancellationToken cancellationToken)
        {
            var invoices = (await _unitOfWork.Invoices.GetByLabAsync(request.LabID))
                .Where(i => !i.IsDeleted).ToList();

            return invoices
                .GroupBy(i => i.ClinicID)
                .Select(g => new ClinicARReportDto
                {
                    ClinicID = g.Key,
                    ClinicName = g.First().Clinic?.ClinicName ?? "",
                    PaymentTerms = g.First().Clinic?.PaymentTerms.ToString() ?? "",
                    TotalInvoices = g.Count(),
                    TotalBilled = g.Sum(i => i.TotalAmount),
                    TotalPaid = g.Sum(i => i.AmountPaid),
                    OutstandingBalance = g.Sum(i => i.Balance),
                    OverdueAmount = g.Where(i => i.Status == InvoiceStatus.Overdue).Sum(i => i.Balance),
                    LatestDueDate = g.Max(i => i.DueDate)
                })
                .OrderByDescending(r => r.OutstandingBalance)
                .ToList();
        }
    }
}