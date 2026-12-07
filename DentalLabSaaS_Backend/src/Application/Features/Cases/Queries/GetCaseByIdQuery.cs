using Application.Common.Exceptions;
using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Cases.Queries
{
    public record GetCaseByIdQuery(int CaseID) : IRequest<CaseDto>;

    public class GetCaseByIdQueryHandler : IRequestHandler<GetCaseByIdQuery, CaseDto>
    {
        private readonly ICaseRepository _caseRepository;
        private readonly ICaseRequestRepository _caseRequestRepository;
        private readonly ICurrentUserService _currentUser;

        public GetCaseByIdQueryHandler(
            ICaseRepository caseRepository,
            ICaseRequestRepository caseRequestRepository,
            ICurrentUserService currentUser)
        {
            _caseRepository = caseRepository;
            _caseRequestRepository = caseRequestRepository;
            _currentUser = currentUser;
        }

        public async Task<CaseDto> Handle(GetCaseByIdQuery request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var caseEntity = await _caseRepository.GetWithDetailsAsync(request.CaseID);
            if (caseEntity == null || caseEntity.IsDeleted || caseEntity.LabID != labId)
                throw new NotFoundException(nameof(Case), request.CaseID);

            var sourceRequest = (await _caseRequestRepository.FindAsync(r => r.CaseID == caseEntity.CaseID))
                .FirstOrDefault();

            return new CaseDto
            {
                CaseID = caseEntity.CaseID,
                CaseNumber = caseEntity.CaseNumber,
                ClinicName = caseEntity.Clinic?.ClinicName ?? "",
                DentistName = $"{caseEntity.Dentist?.FirstName} {caseEntity.Dentist?.LastName}".Trim(),
                PatientName = caseEntity.Patient != null 
                    ? $"{caseEntity.Patient.FirstName} {caseEntity.Patient.LastName}" 
                    : caseEntity.PatientNameFree,
                ReceivedDate = caseEntity.ReceivedDate,
                DueDate = caseEntity.DueDate,
                DeliveredDate = caseEntity.DeliveredDate,
                Priority = caseEntity.Priority.ToString(),
                Status = caseEntity.Status.ToString(),
                ClinicalNotes = caseEntity.ClinicalNotes,
                TotalPrice = caseEntity.TotalPrice,
                TotalCost = caseEntity.TotalCost,
                ProfitMargin = caseEntity.ProfitMargin,
                CaseTypeID = caseEntity.CaseTypeID,
                CaseTypeName = caseEntity.CaseType?.Name,
                TechnicianWageCap = caseEntity.TechnicianWageCap,
                TechnicianWageTotal = caseEntity.StageLogs
                    .Where(l => l.AccrualStatus != WageAccrualStatus.Reversed)
                    .Sum(l => l.FinalAmount),
                TechnicianWageAccrued = caseEntity.StageLogs
                    .Where(l => l.AccrualStatus == WageAccrualStatus.Accrued)
                    .Sum(l => l.FinalAmount),
                CaseRequestID = sourceRequest?.CaseRequestID,
                RequestNumber = sourceRequest?.RequestNumber,
                Items = caseEntity.CaseItems.Select(i => new CaseItemDto
                {
                    ItemID = i.ItemID,
                    ProductID = i.ProductID,
                    ProductName = i.Product?.ProductName ?? "",
                    CategoryID = i.Product?.CategoryID,
                    CategoryName = i.Product?.Category?.CategoryName,
                    ToothNumbers = i.ToothNumbers,
                    ShadeCode = i.Shade?.ShadeCode ?? i.ShadeNote,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice,
                    LineTotal = i.LineTotal
                }).ToList(),
                Steps = caseEntity.CaseSteps.Select(s => new CaseStepDto
                {
                    StepID = s.StepID,
                    ItemID = s.ItemID,
                    ProductName = s.CaseItem?.Product?.ProductName,
                    StageName = s.StageType?.StageName ?? "",
                    TechnicianName = s.Technician != null ? $"{s.Technician.FirstName} {s.Technician.LastName}" : null,
                    Status = s.Status.ToString(),
                    StartedAt = s.StartedAt,
                    CompletedAt = s.CompletedAt,
                    DurationMinutes = s.DurationMinutes,
                    LaborCost = s.LaborCost,
                    QCPassed = s.QCPassed,
                    IsQCStage = s.StageType?.IsQCStage ?? false,
                    Remarks = s.Remarks
                }).ToList(),
                StageLogs = caseEntity.StageLogs.Select(l => new CaseStageLogDto
                {
                    StageLogID = l.StageLogID,
                    CaseStepID = l.CaseStepID,
                    CaseItemID = l.CaseItemID,
                    ProductName = l.CaseItem?.Product?.ProductName,
                    StageTypeID = l.StageTypeID,
                    StageName = l.StageType?.StageName ?? "",
                    TechnicianID = l.TechnicianID,
                    TechnicianName = $"{l.Technician?.FirstName} {l.Technician?.LastName}".Trim(),
                    CaseTypeID = l.CaseTypeID,
                    PolicyID = l.PolicyID,
                    WageType = l.WageType.ToString(),
                    Unit = l.Unit.ToString(),
                    Basis = l.Basis.ToString(),
                    BaseAmount = l.BaseAmount,
                    Quantity = l.Quantity,
                    Rate = l.Rate,
                    CalculatedAmount = l.CalculatedAmount,
                    IsRework = l.IsRework,
                    FaultSide = l.FaultSide?.ToString(),
                    ReworkFactor = l.ReworkFactor,
                    FinalAmount = l.FinalAmount,
                    AccrualStatus = l.AccrualStatus.ToString(),
                    AccruedAt = l.AccruedAt
                }).ToList()
            };
        }
    }
}