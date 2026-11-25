using Application.DTOs;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using MediatR;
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

        public GetCasesListQueryHandler(ICaseRepository caseRepository)
        {
            _caseRepository = caseRepository;
        }

        public async Task<PaginatedList<CaseListDto>> Handle(GetCasesListQuery request, CancellationToken cancellationToken)
        {
            var cases = await _caseRepository.GetByLabAsync(request.LabID, request.Status);
            var query = cases.Where(c => !c.IsDeleted).AsQueryable();

            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                query = query.Where(c => 
                    c.CaseNumber.Contains(request.SearchTerm) ||
                    (c.Clinic != null && c.Clinic.ClinicName.Contains(request.SearchTerm)));
            }

            var totalCount = query.Count();
            var items = query
                .Skip((request.Page - 1) * request.PageSize)
                .Take(request.PageSize)
                .Select(c => new CaseListDto
                {
                    CaseID = c.CaseID,
                    CaseNumber = c.CaseNumber,
                    ClinicName = c.Clinic != null ? c.Clinic.ClinicName : "",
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
                }).ToList();

            return new PaginatedList<CaseListDto>(items, totalCount, request.Page, request.PageSize);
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