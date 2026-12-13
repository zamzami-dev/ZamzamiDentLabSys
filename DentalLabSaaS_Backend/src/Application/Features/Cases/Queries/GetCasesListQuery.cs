using Application.Common.Security;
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
    public record GetCasesListQuery(
        int LabID, 
        CaseStatus? Status = null, 
        int Page = 1, 
        int PageSize = 20,
        string? SearchTerm = null) : IRequest<PaginatedList<CaseListDto>>;

    public class GetCasesListQueryHandler : IRequestHandler<GetCasesListQuery, PaginatedList<CaseListDto>>
    {
        private readonly ICaseRepository _caseRepository;
        private readonly ICurrentUserService _currentUser;

        public GetCasesListQueryHandler(ICaseRepository caseRepository, ICurrentUserService currentUser)
        {
            _caseRepository = caseRepository;
            _currentUser = currentUser;
        }

        public async Task<PaginatedList<CaseListDto>> Handle(GetCasesListQuery request, CancellationToken cancellationToken)
        {
            var cases = await _caseRepository.GetByLabAsync(request.LabID, request.Status);
            var query = cases.Where(c => !c.IsDeleted);

            query = ApplyRowScope(query);

            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                query = query.Where(c => 
                    c.CaseNumber.Contains(request.SearchTerm) ||
                    (c.Clinic != null && c.Clinic.ClinicName.Contains(request.SearchTerm)));
            }

            var canSeePrices = await _currentUser.HasPermissionAsync("pricing.view");

            var filtered = query.ToList();
            var totalCount = filtered.Count;
            var items = filtered
                .Skip((request.Page - 1) * request.PageSize)
                .Take(request.PageSize)
                .Select(c => new CaseListDto
                {
                    CaseID = c.CaseID,
                    CaseNumber = c.CaseNumber,
                    ClinicName = c.Clinic != null ? c.Clinic.ClinicName : "",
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
                }).ToList();

            return new PaginatedList<CaseListDto>(items, totalCount, request.Page, request.PageSize);
        }

        /// <summary>
        /// Row-level scope: technicians only see cases with a step assigned to them, while
        /// clinic and dentist portal users only see their own cases.
        /// </summary>
        private IEnumerable<Case> ApplyRowScope(IEnumerable<Case> cases)
        {
            var clinicId = PortalScope.ClinicId(_currentUser);
            if (PortalScope.IsClinicPortal(_currentUser))
                return clinicId.HasValue
                    ? cases.Where(c => c.ClinicID == clinicId.Value)
                    : Enumerable.Empty<Case>();

            var dentistId = PortalScope.DentistId(_currentUser);
            if (PortalScope.IsDentistPortal(_currentUser))
                return dentistId.HasValue
                    ? cases.Where(c => c.DentistID == dentistId.Value)
                    : Enumerable.Empty<Case>();

            if (PortalScope.IsTechnicianScope(_currentUser))
            {
                var technicianId = PortalScope.TechnicianId(_currentUser);
                return technicianId.HasValue
                    ? cases.Where(c => c.CaseSteps.Any(s => s.TechnicianID == technicianId.Value))
                    : cases;
            }

            return cases;
        }
    }

    public class PaginatedList<T>
    {
        public List<T> Items { get; }
        public int TotalCount { get; }
        public int Page { get; }
        public int PageSize { get; }
        public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
        public bool HasPreviousPage => Page > 1;
        public bool HasNextPage => Page < TotalPages;

        public PaginatedList(List<T> items, int totalCount, int page, int pageSize)
        {
            Items = items;
            TotalCount = totalCount;
            Page = page;
            PageSize = pageSize;
        }
    }
}
