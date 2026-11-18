using Application.DTOs;
using Domain.Interfaces.Repositories;
using MediatR;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Clinics.Queries
{
    public record GetClinicsListQuery(int LabID, string? SearchTerm = null) : IRequest<List<ClinicDto>>;

    public class GetClinicsListQueryHandler : IRequestHandler<GetClinicsListQuery, List<ClinicDto>>
    {
        private readonly IClinicRepository _clinicRepository;

        public GetClinicsListQueryHandler(IClinicRepository clinicRepository)
        {
            _clinicRepository = clinicRepository;
        }

        public async Task<List<ClinicDto>> Handle(GetClinicsListQuery request, CancellationToken cancellationToken)
        {
            var clinics = await _clinicRepository.GetByLabAsync(request.LabID);
            var query = clinics.Where(c => !c.IsDeleted).AsQueryable();

            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                query = query.Where(c => 
                    c.ClinicName.Contains(request.SearchTerm) ||
                    (c.ContactPerson != null && c.ContactPerson.Contains(request.SearchTerm)));
            }

            return query.Select(c => new ClinicDto
            {
                ClinicID = c.ClinicID,
                ClinicName = c.ClinicName,
                ContactPerson = c.ContactPerson,
                Phone = c.Phone,
                Email = c.Email,
                Address = c.Address,
                TaxNumber = c.TaxNumber,
                PaymentTerms = c.PaymentTerms.ToString(),
                CreditLimit = c.CreditLimit,
                BalanceDue = c.BalanceDue,
                PortalEnabled = c.PortalEnabled,
                IsActive = c.IsActive,
                DentistCount = c.Dentists.Count(d => !d.IsDeleted),
                CaseCount = c.Cases.Count(ca => !ca.IsDeleted)
            }).ToList();
        }
    }
}