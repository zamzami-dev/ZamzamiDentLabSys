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

            // Clinic/dentist portal users only see their own clinic. Portal accounts
            // without a link fail closed (empty result).
            if (Application.Common.Security.PortalScope.IsClinicPortal(_currentUser))
            {
                var clinicId = Application.Common.Security.PortalScope.ClinicId(_currentUser);
                query = clinicId.HasValue
                    ? query.Where(c => c.ClinicID == clinicId.Value)
                    : query.Where(_ => false);
            }
            else if (Application.Common.Security.PortalScope.IsDentistPortal(_currentUser))
            {
                var dentistId = Application.Common.Security.PortalScope.DentistId(_currentUser);
                query = dentistId.HasValue
                    ? query.Where(c => c.Dentists.Any(d => d.DentistID == dentistId.Value))
                    : query.Where(_ => false);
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