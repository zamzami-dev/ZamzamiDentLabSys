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
                    $"{t.FirstNameAr} {t.LastNameAr}".ToLowerInvariant().Contains(term) ||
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
                        FirstNameAr = t.FirstNameAr,
                        LastNameAr = t.LastNameAr,
                        Specialization = t.Specialization,
                        HourlyRate = t.HourlyRate,
                        MonthlySalary = t.MonthlySalary,
                        DailyCapacity = t.DailyCapacity,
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
        public string? FirstNameAr { get; set; }
        public string? LastNameAr { get; set; }
        public string? Specialization { get; set; }
        public decimal HourlyRate { get; set; }
        public decimal MonthlySalary { get; set; }
        public int DailyCapacity { get; set; } = 8;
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
                FirstNameAr = data.FirstNameAr,
                LastNameAr = data.LastNameAr,
                Specialization = data.Specialization,
                HourlyRate = data.HourlyRate,
                MonthlySalary = data.MonthlySalary,
                DailyCapacity = data.DailyCapacity > 0 ? data.DailyCapacity : 8,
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
            technician.FirstNameAr = data.FirstNameAr;
            technician.LastNameAr = data.LastNameAr;
            technician.Specialization = data.Specialization;
            technician.HourlyRate = data.HourlyRate;
            technician.MonthlySalary = data.MonthlySalary;
            technician.DailyCapacity = data.DailyCapacity > 0 ? data.DailyCapacity : 8;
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

    // ---------------------------------------------------------------------
    // Technician wage balances & statement (أرصدة الفنيين وكشف الحساب)
    // Derived from CaseStageLog; nothing is stored. Reversed logs are excluded
    // from the balance and shown only for transparency.
    // ---------------------------------------------------------------------

    public record GetTechnicianBalancesQuery(int LabID) : IRequest<List<TechnicianBalanceDto>>;

    public class GetTechnicianBalancesQueryHandler : IRequestHandler<GetTechnicianBalancesQuery, List<TechnicianBalanceDto>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetTechnicianBalancesQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<List<TechnicianBalanceDto>> Handle(GetTechnicianBalancesQuery request, CancellationToken cancellationToken)
        {
            var technicians = (await _unitOfWork.Repository<Technician>()
                .FindAsync(t => t.LabID == request.LabID && !t.IsDeleted)).ToList();

            var logs = (await _unitOfWork.Repository<CaseStageLog>()
                .FindAsync(l => l.LabID == request.LabID)).ToList();

            var logsByTechnician = logs
                .GroupBy(l => l.TechnicianID)
                .ToDictionary(g => g.Key, g => g.ToList());

            return technicians
                .OrderBy(t => t.FirstName)
                .ThenBy(t => t.LastName)
                .Select(t =>
                {
                    var techLogs = logsByTechnician.TryGetValue(t.TechnicianID, out var list)
                        ? list
                        : new List<CaseStageLog>();
                    var active = techLogs.Where(l => l.AccrualStatus != WageAccrualStatus.Reversed).ToList();
                    var pending = active.Where(l => l.AccrualStatus == WageAccrualStatus.Pending).ToList();
                    var accrued = active.Where(l => l.AccrualStatus == WageAccrualStatus.Accrued).ToList();

                    return new TechnicianBalanceDto
                    {
                        TechnicianID = t.TechnicianID,
                        TechnicianName = $"{t.FirstName} {t.LastName}".Trim(),
                        Specialization = t.Specialization,
                        IsActive = t.IsActive,
                        PercentageAmount = active.Where(l => l.WageType == WageType.Percentage).Sum(l => l.FinalAmount),
                        FixedAmount = active.Where(l => l.WageType == WageType.FixedAmount).Sum(l => l.FinalAmount),
                        PendingAmount = pending.Sum(l => l.FinalAmount),
                        AccruedAmount = accrued.Sum(l => l.FinalAmount),
                        ReversedAmount = techLogs.Where(l => l.AccrualStatus == WageAccrualStatus.Reversed).Sum(l => l.FinalAmount),
                        TotalAmount = active.Sum(l => l.FinalAmount),
                        StageCount = active.Count,
                        PendingCount = pending.Count,
                        AccruedCount = accrued.Count,
                        LastAccruedAt = techLogs.Where(l => l.AccruedAt.HasValue).Select(l => l.AccruedAt).Max()
                    };
                })
                .ToList();
        }
    }

    public record GetTechnicianStatementQuery(
        int LabID,
        int TechnicianID,
        DateTime? From = null,
        DateTime? To = null) : IRequest<TechnicianStatementDto>;

    public class GetTechnicianStatementQueryHandler : IRequestHandler<GetTechnicianStatementQuery, TechnicianStatementDto>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetTechnicianStatementQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<TechnicianStatementDto> Handle(GetTechnicianStatementQuery request, CancellationToken cancellationToken)
        {
            var technician = await _unitOfWork.Repository<Technician>().GetByIdAsync(request.TechnicianID);
            if (technician == null || technician.IsDeleted || technician.LabID != request.LabID)
                throw new NotFoundException(nameof(Technician), request.TechnicianID);

            var logs = (await _unitOfWork.Repository<CaseStageLog>()
                .FindAsync(l => l.LabID == request.LabID && l.TechnicianID == request.TechnicianID)).ToList();

            if (request.From.HasValue)
            {
                var fromDate = request.From.Value.Date;
                logs = logs.Where(l => l.CreatedAt.Date >= fromDate).ToList();
            }
            if (request.To.HasValue)
            {
                var toDate = request.To.Value.Date;
                logs = logs.Where(l => l.CreatedAt.Date <= toDate).ToList();
            }

            var cases = (await _unitOfWork.Repository<Case>()
                .FindAsync(c => c.LabID == request.LabID)).ToDictionary(c => c.CaseID);
            var clinics = (await _unitOfWork.Repository<Clinic>()
                .FindAsync(c => c.LabID == request.LabID)).ToDictionary(c => c.ClinicID);
            var stageTypes = (await _unitOfWork.Repository<WorkStageType>()
                .FindAsync(s => s.LabID == request.LabID)).ToDictionary(s => s.StageTypeID);
            var items = (await _unitOfWork.Repository<CaseItem>()
                .FindAsync(i => i.CaseID.HasValue)).ToDictionary(i => i.ItemID);
            var products = (await _unitOfWork.Repository<Product>()
                .FindAsync(p => p.LabID == request.LabID)).ToDictionary(p => p.ProductID);

            var lines = logs
                .OrderBy(l => l.CreatedAt)
                .ThenBy(l => l.StageLogID)
                .Select(l =>
                {
                    cases.TryGetValue(l.CaseID, out var caseEntity);
                    var clinicName = caseEntity != null && clinics.TryGetValue(caseEntity.ClinicID, out var clinic)
                        ? clinic.ClinicName
                        : string.Empty;

                    string? productName = null;
                    if (l.CaseItemID.HasValue &&
                        items.TryGetValue(l.CaseItemID.Value, out var item) &&
                        products.TryGetValue(item.ProductID, out var product))
                    {
                        productName = product.ProductName;
                    }

                    return new TechnicianStatementLineDto
                    {
                        StageLogID = l.StageLogID,
                        CaseID = l.CaseID,
                        CaseNumber = caseEntity?.CaseNumber ?? string.Empty,
                        ClinicName = clinicName,
                        StageName = stageTypes.TryGetValue(l.StageTypeID, out var stage) ? stage.StageName : string.Empty,
                        ProductName = productName,
                        WageType = l.WageType.ToString(),
                        AccrualStatus = l.AccrualStatus.ToString(),
                        Rate = l.Rate,
                        BaseAmount = l.BaseAmount,
                        Quantity = l.Quantity,
                        CalculatedAmount = l.CalculatedAmount,
                        ReworkFactor = l.ReworkFactor,
                        FinalAmount = l.FinalAmount,
                        IsRework = l.IsRework,
                        CreatedAt = l.CreatedAt,
                        AccruedAt = l.AccruedAt
                    };
                })
                .ToList();

            var active = logs.Where(l => l.AccrualStatus != WageAccrualStatus.Reversed).ToList();
            var pending = active.Where(l => l.AccrualStatus == WageAccrualStatus.Pending).ToList();
            var accrued = active.Where(l => l.AccrualStatus == WageAccrualStatus.Accrued).ToList();

            return new TechnicianStatementDto
            {
                TechnicianID = technician.TechnicianID,
                TechnicianName = $"{technician.FirstName} {technician.LastName}".Trim(),
                Specialization = technician.Specialization,
                From = request.From,
                To = request.To,
                PercentageAmount = active.Where(l => l.WageType == WageType.Percentage).Sum(l => l.FinalAmount),
                FixedAmount = active.Where(l => l.WageType == WageType.FixedAmount).Sum(l => l.FinalAmount),
                PendingAmount = pending.Sum(l => l.FinalAmount),
                AccruedAmount = accrued.Sum(l => l.FinalAmount),
                ReversedAmount = logs.Where(l => l.AccrualStatus == WageAccrualStatus.Reversed).Sum(l => l.FinalAmount),
                TotalAmount = active.Sum(l => l.FinalAmount),
                LineCount = lines.Count,
                Lines = lines
            };
        }
    }
}
