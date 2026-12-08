using Application.DTOs;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using System;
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
        private readonly ICurrentUserService _currentUser;

        public GetClinicsListQueryHandler(
            IClinicRepository clinicRepository, ICurrentUserService currentUser)
        {
            _clinicRepository = clinicRepository;
            _currentUser = currentUser;
        }

        public async Task<List<ClinicDto>> Handle(GetClinicsListQuery request, CancellationToken cancellationToken)
        {
            var clinics = await _clinicRepository.GetByLabAsync(request.LabID);
            var query = clinics.Where(c => !c.IsDeleted).AsQueryable();

            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                query = query.Where(c => 
                    c.ClinicName.Contains(request.SearchTerm) ||
                    (c.ClinicNameAr != null && c.ClinicNameAr.Contains(request.SearchTerm)) ||
                    (c.ContactPerson != null && c.ContactPerson.Contains(request.SearchTerm)));
            }

            // Linked clinic/dentist users only see their own clinic.
            var linkedType = _currentUser.LinkedEntityType;
            var linkedId = _currentUser.LinkedEntityId;
            if (linkedId.HasValue)
            {
                if (string.Equals(linkedType, "Clinic", StringComparison.OrdinalIgnoreCase))
                    query = query.Where(c => c.ClinicID == linkedId.Value);
                else if (string.Equals(linkedType, "Dentist", StringComparison.OrdinalIgnoreCase))
                    query = query.Where(c => c.Dentists.Any(d => d.DentistID == linkedId.Value));
            }

            // Credit limit and balance are financial data; hide them from roles such as
            // reception that only need the clinic's contact details.
            var canSeeFinancials = await _currentUser.HasPermissionAsync("reports.financial");

            return query.Select(c => new ClinicDto
            {
                ClinicID = c.ClinicID,
                ClinicName = c.ClinicName,
                ClinicNameAr = c.ClinicNameAr,
                ContactPerson = c.ContactPerson,
                Phone = c.Phone,
                Email = c.Email,
                Address = c.Address,
                TaxNumber = c.TaxNumber,
                PaymentTerms = c.PaymentTerms.ToString(),
                CreditLimit = canSeeFinancials ? c.CreditLimit : 0,
                BalanceDue = canSeeFinancials ? c.BalanceDue : 0,
                PortalEnabled = c.PortalEnabled,
                IsActive = c.IsActive,
                DentistCount = c.Dentists.Count(d => !d.IsDeleted),
                CaseCount = c.Cases.Count(ca => !ca.IsDeleted)
            }).ToList();
        }
    }
}