using Application.Common.Exceptions;
using Application.DTOs;
using Domain.Entities;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Dentists
{
    public record GetDentistsListQuery(int LabID, string? SearchTerm = null, int? ClinicID = null)
        : IRequest<List<DentistDto>>;

    public class GetDentistsListQueryHandler : IRequestHandler<GetDentistsListQuery, List<DentistDto>>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public GetDentistsListQueryHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<List<DentistDto>> Handle(GetDentistsListQuery request, CancellationToken cancellationToken)
        {
            var dentists = (await _unitOfWork.Repository<Dentist>()
                .FindAsync(d => d.LabID == request.LabID && !d.IsDeleted)).ToList();

            // Clinic/dentist portal users only see dentists within their own scope.
            // Portal accounts without a link fail closed (empty result).
            if (Application.Common.Security.PortalScope.IsClinicPortal(_currentUser))
            {
                var clinicId = Application.Common.Security.PortalScope.ClinicId(_currentUser);
                dentists = clinicId.HasValue
                    ? dentists.Where(d => d.ClinicID == clinicId.Value).ToList()
                    : new List<Dentist>();
            }
            else if (Application.Common.Security.PortalScope.IsDentistPortal(_currentUser))
            {
                var dentistId = Application.Common.Security.PortalScope.DentistId(_currentUser);
                dentists = dentistId.HasValue
                    ? dentists.Where(d => d.DentistID == dentistId.Value).ToList()
                    : new List<Dentist>();
            }

            if (request.ClinicID.HasValue)
                dentists = dentists.Where(d => d.ClinicID == request.ClinicID.Value).ToList();

            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                var term = request.SearchTerm.Trim().ToLowerInvariant();
                dentists = dentists.Where(d =>
                    $"{d.FirstName} {d.LastName}".ToLowerInvariant().Contains(term) ||
                    $"{d.FirstNameAr} {d.LastNameAr}".ToLowerInvariant().Contains(term) ||
                    (d.Specialty?.ToLowerInvariant().Contains(term) ?? false) ||
                    (d.Phone?.Contains(term) ?? false) ||
                    (d.Email?.ToLowerInvariant().Contains(term) ?? false)).ToList();
            }

            var clinics = (await _unitOfWork.Repository<Clinic>()
                .FindAsync(c => c.LabID == request.LabID && !c.IsDeleted))
                .ToDictionary(c => c.ClinicID, c => c.ClinicName);

            var cases = (await _unitOfWork.Repository<Case>()
                .FindAsync(c => c.LabID == request.LabID && !c.IsDeleted)).ToList();

            return dentists
                .OrderBy(d => d.FirstName)
                .ThenBy(d => d.LastName)
                .Select(d => new DentistDto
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
                    IsActive = d.IsActive,
                    ClinicID = d.ClinicID,
                    ClinicName = d.ClinicID.HasValue && clinics.TryGetValue(d.ClinicID.Value, out var name) ? name : null,
                    CaseCount = cases.Count(c => c.DentistID == d.DentistID)
                }).ToList();
        }
    }

    public record CreateDentistCommand(CreateDentistCommandData Data) : IRequest<int>;

    public class CreateDentistCommandData
    {
        public int? ClinicID { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string? FirstNameAr { get; set; }
        public string? LastNameAr { get; set; }
        public string? Specialty { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? LicenseNumber { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class CreateDentistCommandHandler : IRequestHandler<CreateDentistCommand, int>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public CreateDentistCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<int> Handle(CreateDentistCommand request, CancellationToken cancellationToken)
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

            var dentist = new Dentist
            {
                LabID = labId,
                ClinicID = data.ClinicID,
                FirstName = data.FirstName.Trim(),
                LastName = data.LastName.Trim(),
                FirstNameAr = data.FirstNameAr,
                LastNameAr = data.LastNameAr,
                Specialty = data.Specialty,
                Phone = data.Phone,
                Email = data.Email,
                LicenseNumber = data.LicenseNumber,
                IsActive = data.IsActive
            };

            await _unitOfWork.Repository<Dentist>().AddAsync(dentist);
            await _unitOfWork.SaveChangesAsync();
            return dentist.DentistID;
        }
    }

    public record UpdateDentistCommand(UpdateDentistCommandData Data) : IRequest<bool>;

    public class UpdateDentistCommandData : CreateDentistCommandData
    {
        public int DentistID { get; set; }
    }

    public class UpdateDentistCommandHandler : IRequestHandler<UpdateDentistCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public UpdateDentistCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<bool> Handle(UpdateDentistCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var data = request.Data;
            var dentist = await _unitOfWork.Repository<Dentist>().GetByIdAsync(data.DentistID);
            if (dentist == null || dentist.IsDeleted || dentist.LabID != labId)
                throw new NotFoundException(nameof(Dentist), data.DentistID);

            if (data.ClinicID.HasValue)
            {
                var clinic = await _unitOfWork.Clinics.GetByIdAsync(data.ClinicID.Value);
                if (clinic == null || clinic.IsDeleted || clinic.LabID != labId)
                    throw new NotFoundException(nameof(Clinic), data.ClinicID.Value);
            }

            if (string.IsNullOrWhiteSpace(data.FirstName) || string.IsNullOrWhiteSpace(data.LastName))
                throw new ValidationException(new[] { new FluentValidation.Results.ValidationFailure("FirstName", "First and last name are required.") });

            dentist.ClinicID = data.ClinicID;
            dentist.FirstName = data.FirstName.Trim();
            dentist.LastName = data.LastName.Trim();
            dentist.FirstNameAr = data.FirstNameAr;
            dentist.LastNameAr = data.LastNameAr;
            dentist.Specialty = data.Specialty;
            dentist.Phone = data.Phone;
            dentist.Email = data.Email;
            dentist.LicenseNumber = data.LicenseNumber;
            dentist.IsActive = data.IsActive;

            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }

    public record DeleteDentistCommand(int DentistID) : IRequest<bool>;

    public class DeleteDentistCommandHandler : IRequestHandler<DeleteDentistCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IDateTimeService _dateTime;

        public DeleteDentistCommandHandler(
            IUnitOfWork unitOfWork, ICurrentUserService currentUser, IDateTimeService dateTime)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _dateTime = dateTime;
        }

        public async Task<bool> Handle(DeleteDentistCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var dentist = await _unitOfWork.Repository<Dentist>().GetByIdAsync(request.DentistID);
            if (dentist == null || dentist.IsDeleted || dentist.LabID != labId)
                throw new NotFoundException(nameof(Dentist), request.DentistID);

            dentist.IsDeleted = true;
            dentist.DeletedAt = _dateTime.Now;
            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }
}
