using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using System;
using System.Collections.Generic;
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
        private readonly ICurrentUserService _currentUser;

        public GetDashboardDataQueryHandler(
            ICaseRepository caseRepository,
            IDateTimeService dateTime,
            ICurrentUserService currentUser)
        {
            _caseRepository = caseRepository;
            _dateTime = dateTime;
            _currentUser = currentUser;
        }

        public async Task<CaseDashboardDto> Handle(GetDashboardDataQuery request, CancellationToken cancellationToken)
        {
            var today = _dateTime.Now.Date;
            var cases = (await _caseRepository.GetByLabAsync(request.LabID))
                .Where(c => !c.IsDeleted);

            cases = ApplyRowScope(cases);

            var scoped = cases.ToList();
            var canSeePrices = await _currentUser.HasPermissionAsync("pricing.view");

            return new CaseDashboardDto
            {
                TotalCases = scoped.Count,
                PendingCases = scoped.Count(c => c.Status == CaseStatus.Received),
                InProgressCases = scoped.Count(c => c.Status == CaseStatus.InProgress || c.Status == CaseStatus.QC),
                ReadyCases = scoped.Count(c => c.Status == CaseStatus.Ready),
                OverdueCases = scoped.Count(c => c.DueDate < today && c.Status != CaseStatus.Delivered && c.Status != CaseStatus.Cancelled),
                // Revenue is financial data and stays hidden without pricing permission.
                TodayRevenue = canSeePrices
                    ? scoped.Where(c => c.DeliveredDate?.Date == today).Sum(c => c.TotalPrice)
                    : 0,
                RecentCases = scoped.OrderByDescending(c => c.CreatedAt).Take(10)
                    .Select(c => new CaseListDto
                    {
                        CaseID = c.CaseID,
                        CaseNumber = c.CaseNumber,
                        ClinicName = c.Clinic?.ClinicName ?? "",
                        ClinicNameAr = c.Clinic?.ClinicNameAr,
                        DentistName = c.Dentist != null ? $"{c.Dentist.FirstName} {c.Dentist.LastName}".Trim() : "",
                        DentistNameAr = c.Dentist != null ? $"{c.Dentist.FirstNameAr} {c.Dentist.LastNameAr}".Trim() : null,
                        PatientName = c.Patient != null
                            ? $"{c.Patient.FirstName} {c.Patient.LastName}".Trim()
                            : c.PatientNameFree,
                        PatientNameAr = c.Patient != null
                            ? $"{c.Patient.FirstNameAr} {c.Patient.LastNameAr}".Trim()
                            : null,
                        ProductName = c.CaseItems.Select(i => i.Product.ProductName).FirstOrDefault(),
                        ProductNameAr = c.CaseItems.Select(i => i.Product.ProductNameAr).FirstOrDefault(),
                        Status = c.Status.ToString(),
                        Priority = c.Priority.ToString(),
                        ReceivedDate = c.ReceivedDate,
                        TrialDate = c.TrialDate,
                        DueDate = c.DueDate,
                        DeliveredDate = c.DeliveredDate,
                        ItemCount = c.CaseItems.Count,
                        TotalPrice = canSeePrices ? c.TotalPrice : 0
                    }).ToList()
            };
        }

        /// <summary>
        /// Row-level scope matching the case list: technicians see only their own steps,
        /// clinic and dentist portal users see only their own cases.
        /// </summary>
        private IEnumerable<Case> ApplyRowScope(IEnumerable<Case> cases)
        {
            var linkedType = _currentUser.LinkedEntityType;
            var linkedId = _currentUser.LinkedEntityId;
            if (!linkedId.HasValue) return cases;

            if (string.Equals(linkedType, "Technician", StringComparison.OrdinalIgnoreCase))
                return cases.Where(c => c.CaseSteps.Any(s => s.TechnicianID == linkedId.Value));

            if (string.Equals(linkedType, "Clinic", StringComparison.OrdinalIgnoreCase))
                return cases.Where(c => c.ClinicID == linkedId.Value);

            if (string.Equals(linkedType, "Dentist", StringComparison.OrdinalIgnoreCase))
                return cases.Where(c => c.DentistID == linkedId.Value);

            return cases;
        }
    }
}
