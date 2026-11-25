using Application.DTOs;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Cases.Queries
{
    public record GetDashboardDataQuery(int LabID) : IRequest<CaseDashboardDto>;

    public class GetDashboardDataQueryHandler : IRequestHandler<GetDashboardDataQuery, CaseDashboardDto>
    {
        private readonly ICaseRepository _caseRepository;
        private readonly IDateTimeService _dateTime;

        public GetDashboardDataQueryHandler(ICaseRepository caseRepository, IDateTimeService dateTime)
        {
            _caseRepository = caseRepository;
            _dateTime = dateTime;
        }

        public async Task<CaseDashboardDto> Handle(GetDashboardDataQuery request, CancellationToken cancellationToken)
        {
            var today = _dateTime.Now.Date;
            var cases = (await _caseRepository.GetByLabAsync(request.LabID)).Where(c => !c.IsDeleted).ToList();

            return new CaseDashboardDto
            {
                TotalCases = cases.Count,
                PendingCases = cases.Count(c => c.Status == CaseStatus.Received),
                InProgressCases = cases.Count(c => c.Status == CaseStatus.InProgress || c.Status == CaseStatus.QC),
                ReadyCases = cases.Count(c => c.Status == CaseStatus.Ready),
                OverdueCases = cases.Count(c => c.DueDate < today && c.Status != CaseStatus.Delivered && c.Status != CaseStatus.Cancelled),
                TodayRevenue = cases.Where(c => c.DeliveredDate?.Date == today).Sum(c => c.TotalPrice),
                RecentCases = cases.OrderByDescending(c => c.CreatedAt).Take(10)
                    .Select(c => new CaseListDto
                    {
                        CaseID = c.CaseID,
                        CaseNumber = c.CaseNumber,
                        ClinicName = c.Clinic?.ClinicName ?? "",
                        DentistName = c.Dentist != null ? $"{c.Dentist.FirstName} {c.Dentist.LastName}".Trim() : "",
                        PatientName = c.Patient != null
                            ? $"{c.Patient.FirstName} {c.Patient.LastName}".Trim()
                            : c.PatientNameFree,
                        ProductName = c.CaseItems.Select(i => i.Product.ProductName).FirstOrDefault(),
                        Status = c.Status.ToString(),
                        Priority = c.Priority.ToString(),
                        DueDate = c.DueDate,
                        ItemCount = c.CaseItems.Count,
                        TotalPrice = c.TotalPrice
                    }).ToList()
            };
        }
    }
}