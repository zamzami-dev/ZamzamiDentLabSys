using Application.Common.Exceptions;
using Application.DTOs;
using Domain.Entities;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Clinics.Queries
{
    public record GetClinicByIdQuery(int ClinicID) : IRequest<ClinicDetailDto>;

    public class GetClinicByIdQueryHandler : IRequestHandler<GetClinicByIdQuery, ClinicDetailDto>
    {
        private readonly IClinicRepository _clinicRepository;
        private readonly ICurrentUserService _currentUser;

        public GetClinicByIdQueryHandler(
            IClinicRepository clinicRepository, ICurrentUserService currentUser)
        {
            _clinicRepository = clinicRepository;
            _currentUser = currentUser;
        }

        public async Task<ClinicDetailDto> Handle(GetClinicByIdQuery request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var clinic = await _clinicRepository.GetWithDetailsAsync(request.ClinicID);
            if (clinic == null || clinic.IsDeleted || clinic.LabID != labId)
                throw new NotFoundException(nameof(Clinic), request.ClinicID);

            // Clinic/dentist portal users may only open their own clinic.
            if (Application.Common.Security.PortalScope.IsClinicPortal(_currentUser))
            {
                var clinicId = Application.Common.Security.PortalScope.ClinicId(_currentUser);
                if (!clinicId.HasValue || clinic.ClinicID != clinicId.Value)
                    throw new ForbiddenAccessException();
            }
            else if (Application.Common.Security.PortalScope.IsDentistPortal(_currentUser))
            {
                var dentistId = Application.Common.Security.PortalScope.DentistId(_currentUser);
                if (!dentistId.HasValue ||
                    clinic.Dentists?.Any(d => d.DentistID == dentistId.Value && !d.IsDeleted) != true)
                    throw new ForbiddenAccessException();
            }

            // Financial fields are only shown to roles that handle clinic finances.
            var canSeeFinancials = await _currentUser.HasPermissionAsync("reports.financial");

            return new ClinicDetailDto
            {
                ClinicID = clinic.ClinicID,
                ClinicName = clinic.ClinicName,
                ClinicNameAr = clinic.ClinicNameAr,
                ContactPerson = clinic.ContactPerson,
                Phone = clinic.Phone,
                Email = clinic.Email,
                Address = clinic.Address,
                TaxNumber = clinic.TaxNumber,
                PaymentTerms = clinic.PaymentTerms.ToString(),
                CreditLimit = canSeeFinancials ? clinic.CreditLimit : 0,
                BalanceDue = canSeeFinancials ? clinic.BalanceDue : 0,
                PortalEnabled = clinic.PortalEnabled,
                IsActive = clinic.IsActive,
                DentistCount = clinic.Dentists?.Count(d => !d.IsDeleted) ?? 0,
                CaseCount = clinic.Cases?.Count(c => !c.IsDeleted) ?? 0,
                Dentists = clinic.Dentists?.Where(d => !d.IsDeleted).Select(d => new DentistDto
                {
                    DentistID = d.DentistID,
                    FirstName = d.FirstName,
                    LastName = d.LastName,
                    FirstNameAr = d.FirstNameAr,
                    LastNameAr = d.LastNameAr,
                    Specialty = d.Specialty,
                    Phone = d.Phone,
                    Email = d.Email,
                    LicenseNumber = d.LicenseNumber,
                    IsActive = d.IsActive
                }).ToList() ?? new(),
                Patients = clinic.Patients?.Select(p => new PatientDto
                {
                    PatientID = p.PatientID,
                    FirstName = p.FirstName,
                    LastName = p.LastName,
                    FirstNameAr = p.FirstNameAr,
                    LastNameAr = p.LastNameAr,
                    DateOfBirth = p.DateOfBirth,
                    Gender = p.Gender?.ToString(),
                    Phone = p.Phone,
                    Notes = p.Notes
                }).ToList() ?? new()
            };
        }
    }
}