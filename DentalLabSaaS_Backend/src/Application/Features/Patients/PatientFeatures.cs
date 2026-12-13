using Application.Common.Exceptions;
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

namespace Application.Features.Patients
{
    public record GetPatientsListQuery(int LabID, string? SearchTerm = null, int? ClinicID = null)
        : IRequest<List<PatientDto>>;

    public class GetPatientsListQueryHandler : IRequestHandler<GetPatientsListQuery, List<PatientDto>>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public GetPatientsListQueryHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<List<PatientDto>> Handle(GetPatientsListQuery request, CancellationToken cancellationToken)
        {
            var patients = (await _unitOfWork.Repository<Patient>()
                .FindAsync(p => p.LabID == request.LabID)).ToList();

            // Clinic/dentist portal users only see patients that belong to their clinic.
            // Portal accounts without a link fail closed (empty result).
            if (Application.Common.Security.PortalScope.IsClinicPortal(_currentUser))
            {
                var clinicId = Application.Common.Security.PortalScope.ClinicId(_currentUser);
                patients = clinicId.HasValue
                    ? patients.Where(p => p.ClinicID == clinicId.Value).ToList()
                    : new List<Patient>();
            }
            else if (Application.Common.Security.PortalScope.IsDentistPortal(_currentUser))
            {
                var dentistId = Application.Common.Security.PortalScope.DentistId(_currentUser);
                var dentist = dentistId.HasValue
                    ? await _unitOfWork.Repository<Dentist>().GetByIdAsync(dentistId.Value)
                    : null;
                patients = dentist?.ClinicID == null
                    ? new List<Patient>()
                    : patients.Where(p => p.ClinicID == dentist!.ClinicID!.Value).ToList();
            }

            if (request.ClinicID.HasValue)
                patients = patients.Where(p => p.ClinicID == request.ClinicID.Value).ToList();

            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                var term = request.SearchTerm.Trim().ToLowerInvariant();
                patients = patients.Where(p =>
                    $"{p.FirstName} {p.LastName}".ToLowerInvariant().Contains(term) ||
                    $"{p.FirstNameAr} {p.LastNameAr}".ToLowerInvariant().Contains(term) ||
                    (p.Phone?.Contains(term) ?? false)).ToList();
            }

            var clinics = (await _unitOfWork.Repository<Clinic>()
                .FindAsync(c => c.LabID == request.LabID && !c.IsDeleted))
                .ToDictionary(c => c.ClinicID, c => c.ClinicName);

            var cases = (await _unitOfWork.Repository<Case>()
                .FindAsync(c => c.LabID == request.LabID && !c.IsDeleted)).ToList();

            return patients
                .OrderBy(p => p.FirstName)
                .ThenBy(p => p.LastName)
                .Select(p => new PatientDto
                {
                    PatientID = p.PatientID,
                    FirstName = p.FirstName,
                    LastName = p.LastName,
                    FirstNameAr = p.FirstNameAr,
                    LastNameAr = p.LastNameAr,
                    DateOfBirth = p.DateOfBirth,
                    Gender = p.Gender?.ToString(),
                    Phone = p.Phone,
                    Notes = p.Notes,
                    ClinicID = p.ClinicID,
                    ClinicName = p.ClinicID.HasValue && clinics.TryGetValue(p.ClinicID.Value, out var name) ? name : null,
                    CaseCount = cases.Count(c => c.PatientID == p.PatientID)
                }).ToList();
        }
    }

    public record CreatePatientCommand(CreatePatientCommandData Data) : IRequest<int>;

    public class CreatePatientCommandData
    {
        public int? ClinicID { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string? FirstNameAr { get; set; }
        public string? LastNameAr { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public Gender? Gender { get; set; }
        public string? Phone { get; set; }
        public string? Notes { get; set; }
    }

    public class CreatePatientCommandHandler : IRequestHandler<CreatePatientCommand, int>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public CreatePatientCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<int> Handle(CreatePatientCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var data = request.Data;
            if (string.IsNullOrWhiteSpace(data.FirstName) || string.IsNullOrWhiteSpace(data.LastName))
                throw new ValidationException(new[] { new FluentValidation.Results.ValidationFailure("FirstName", "First and last name are required.") });

            if (data.ClinicID.HasValue)
            {
                var clinic = await _unitOfWork.Clinics.GetByIdAsync(data.ClinicID.Value);
                if (clinic == null || clinic.IsDeleted || clinic.LabID != labId)
                    throw new NotFoundException(nameof(Clinic), data.ClinicID.Value);
            }

            var patient = new Patient
            {
                LabID = labId,
                ClinicID = data.ClinicID,
                FirstName = data.FirstName.Trim(),
                LastName = data.LastName.Trim(),
                FirstNameAr = data.FirstNameAr,
                LastNameAr = data.LastNameAr,
                DateOfBirth = data.DateOfBirth,
                Gender = data.Gender,
                Phone = data.Phone,
                Notes = data.Notes
            };

            await _unitOfWork.Repository<Patient>().AddAsync(patient);
            await _unitOfWork.SaveChangesAsync();
            return patient.PatientID;
        }
    }

    public record UpdatePatientCommand(UpdatePatientCommandData Data) : IRequest<bool>;

    public class UpdatePatientCommandData : CreatePatientCommandData
    {
        public int PatientID { get; set; }
    }

    public class UpdatePatientCommandHandler : IRequestHandler<UpdatePatientCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public UpdatePatientCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<bool> Handle(UpdatePatientCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var data = request.Data;
            var patient = await _unitOfWork.Repository<Patient>().GetByIdAsync(data.PatientID);
            if (patient == null || patient.LabID != labId)
                throw new NotFoundException(nameof(Patient), data.PatientID);

            if (data.ClinicID.HasValue)
            {
                var clinic = await _unitOfWork.Clinics.GetByIdAsync(data.ClinicID.Value);
                if (clinic == null || clinic.IsDeleted || clinic.LabID != labId)
                    throw new NotFoundException(nameof(Clinic), data.ClinicID.Value);
            }

            if (string.IsNullOrWhiteSpace(data.FirstName) || string.IsNullOrWhiteSpace(data.LastName))
                throw new ValidationException(new[] { new FluentValidation.Results.ValidationFailure("FirstName", "First and last name are required.") });

            patient.ClinicID = data.ClinicID;
            patient.FirstName = data.FirstName.Trim();
            patient.LastName = data.LastName.Trim();
            patient.FirstNameAr = data.FirstNameAr;
            patient.LastNameAr = data.LastNameAr;
            patient.DateOfBirth = data.DateOfBirth;
            patient.Gender = data.Gender;
            patient.Phone = data.Phone;
            patient.Notes = data.Notes;

            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }

    public record DeletePatientCommand(int PatientID) : IRequest<bool>;

    public class DeletePatientCommandHandler : IRequestHandler<DeletePatientCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public DeletePatientCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<bool> Handle(DeletePatientCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var patient = await _unitOfWork.Repository<Patient>().GetByIdAsync(request.PatientID);
            if (patient == null || patient.LabID != labId)
                throw new NotFoundException(nameof(Patient), request.PatientID);

            // Patients are not soft-deletable in the domain model. Prevent deleting
            // patients that are referenced by cases to protect historical records.
            var hasCases = await _unitOfWork.Repository<Case>()
                .ExistsAsync(c => c.PatientID == request.PatientID && !c.IsDeleted);
            if (hasCases)
                throw new ValidationException(new[] { new FluentValidation.Results.ValidationFailure("PatientID", "Cannot delete a patient linked to existing cases.") });

            await _unitOfWork.Repository<Patient>().DeleteAsync(patient);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }
}
