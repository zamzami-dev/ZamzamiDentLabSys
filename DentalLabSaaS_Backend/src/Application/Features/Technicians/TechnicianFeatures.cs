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

namespace Application.Features.Technicians
{
    public record GetTechniciansListQuery(int LabID, string? SearchTerm = null) : IRequest<List<TechnicianDto>>;

    public class GetTechniciansListQueryHandler : IRequestHandler<GetTechniciansListQuery, List<TechnicianDto>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetTechniciansListQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<List<TechnicianDto>> Handle(GetTechniciansListQuery request, CancellationToken cancellationToken)
        {
            var technicians = (await _unitOfWork.Repository<Technician>()
                .FindAsync(t => t.LabID == request.LabID && !t.IsDeleted)).ToList();

            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                var term = request.SearchTerm.Trim().ToLowerInvariant();
                technicians = technicians.Where(t =>
                    $"{t.FirstName} {t.LastName}".ToLowerInvariant().Contains(term) ||
                    (t.Specialization?.ToLowerInvariant().Contains(term) ?? false)).ToList();
            }

            var steps = (await _unitOfWork.Repository<CaseStep>()
                .FindAsync(s => s.TechnicianID.HasValue)).ToList();
            var cases = (await _unitOfWork.Repository<Case>()
                .FindAsync(c => c.LabID == request.LabID && !c.IsDeleted))
                .ToDictionary(c => c.CaseID);
            var openStatuses = new[] { CaseStatus.Received, CaseStatus.InProgress, CaseStatus.QC, CaseStatus.Rework, CaseStatus.Ready };

            return technicians
                .OrderBy(t => t.FirstName)
                .ThenBy(t => t.LastName)
                .Select(t =>
                {
                    var techSteps = steps.Where(s => s.TechnicianID == t.TechnicianID).ToList();
                    var caseIds = techSteps
                        .Where(s => s.CaseID.HasValue && cases.ContainsKey(s.CaseID.Value) &&
                                    openStatuses.Contains(cases[s.CaseID.Value].Status))
                        .Select(s => s.CaseID!.Value)
                        .Distinct()
                        .ToList();

                    return new TechnicianDto
                    {
                        TechnicianID = t.TechnicianID,
                        FirstName = t.FirstName,
                        LastName = t.LastName,
                        Specialization = t.Specialization,
                        HourlyRate = t.HourlyRate,
                        MonthlySalary = t.MonthlySalary,
                        Phone = t.Phone,
                        Email = t.Email,
                        IsActive = t.IsActive,
                        HiredAt = t.HiredAt,
                        ActiveCases = caseIds.Count,
                        TotalCases = techSteps.Where(s => s.CaseID.HasValue).Select(s => s.CaseID!.Value).Distinct().Count()
                    };
                }).ToList();
        }
    }

    public record CreateTechnicianCommand(CreateTechnicianCommandData Data) : IRequest<int>;

    public class CreateTechnicianCommandData
    {
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string? Specialization { get; set; }
        public decimal HourlyRate { get; set; }
        public decimal MonthlySalary { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public DateTime? HiredAt { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class CreateTechnicianCommandHandler : IRequestHandler<CreateTechnicianCommand, int>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public CreateTechnicianCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<int> Handle(CreateTechnicianCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var data = request.Data;
            if (string.IsNullOrWhiteSpace(data.FirstName) || string.IsNullOrWhiteSpace(data.LastName))
                throw new ValidationException(new[] { new FluentValidation.Results.ValidationFailure("FirstName", "First and last name are required.") });

            var technician = new Technician
            {
                LabID = labId,
                FirstName = data.FirstName.Trim(),
                LastName = data.LastName.Trim(),
                Specialization = data.Specialization,
                HourlyRate = data.HourlyRate,
                MonthlySalary = data.MonthlySalary,
                Phone = data.Phone,
                Email = data.Email,
                HiredAt = data.HiredAt,
                IsActive = data.IsActive
            };

            await _unitOfWork.Repository<Technician>().AddAsync(technician);
            await _unitOfWork.SaveChangesAsync();
            return technician.TechnicianID;
        }
    }

    public record UpdateTechnicianCommand(UpdateTechnicianCommandData Data) : IRequest<bool>;

    public class UpdateTechnicianCommandData : CreateTechnicianCommandData
    {
        public int TechnicianID { get; set; }
    }

    public class UpdateTechnicianCommandHandler : IRequestHandler<UpdateTechnicianCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public UpdateTechnicianCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<bool> Handle(UpdateTechnicianCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var data = request.Data;
            var technician = await _unitOfWork.Repository<Technician>().GetByIdAsync(data.TechnicianID);
            if (technician == null || technician.IsDeleted || technician.LabID != labId)
                throw new NotFoundException(nameof(Technician), data.TechnicianID);

            if (string.IsNullOrWhiteSpace(data.FirstName) || string.IsNullOrWhiteSpace(data.LastName))
                throw new ValidationException(new[] { new FluentValidation.Results.ValidationFailure("FirstName", "First and last name are required.") });

            technician.FirstName = data.FirstName.Trim();
            technician.LastName = data.LastName.Trim();
            technician.Specialization = data.Specialization;
            technician.HourlyRate = data.HourlyRate;
            technician.MonthlySalary = data.MonthlySalary;
            technician.Phone = data.Phone;
            technician.Email = data.Email;
            technician.HiredAt = data.HiredAt;
            technician.IsActive = data.IsActive;

            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }

    public record DeleteTechnicianCommand(int TechnicianID) : IRequest<bool>;

    public class DeleteTechnicianCommandHandler : IRequestHandler<DeleteTechnicianCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IDateTimeService _dateTime;

        public DeleteTechnicianCommandHandler(
            IUnitOfWork unitOfWork, ICurrentUserService currentUser, IDateTimeService dateTime)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _dateTime = dateTime;
        }

        public async Task<bool> Handle(DeleteTechnicianCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var technician = await _unitOfWork.Repository<Technician>().GetByIdAsync(request.TechnicianID);
            if (technician == null || technician.IsDeleted || technician.LabID != labId)
                throw new NotFoundException(nameof(Technician), request.TechnicianID);

            technician.IsDeleted = true;
            technician.DeletedAt = _dateTime.Now;
            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }
}
