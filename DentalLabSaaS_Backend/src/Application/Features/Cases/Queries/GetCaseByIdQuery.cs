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

            EnsureCanAccess(caseEntity);

            var canSeePrices = await _currentUser.HasPermissionAsync("pricing.view");

            var sourceRequest = (await _caseRequestRepository.FindAsync(r => r.CaseID == caseEntity.CaseID))
                .FirstOrDefault();

            return new CaseDto
            {
                CaseID = caseEntity.CaseID,
                CaseNumber = caseEntity.CaseNumber,
                ClinicID = caseEntity.ClinicID,
                DentistID = caseEntity.DentistID,
                PatientID = caseEntity.PatientID,
                PatientNameFree = caseEntity.PatientNameFree,
                ClinicName = caseEntity.Clinic?.ClinicName ?? "",
                ClinicNameAr = caseEntity.Clinic?.ClinicNameAr,
                DentistName = $"{caseEntity.Dentist?.FirstName} {caseEntity.Dentist?.LastName}".Trim(),
                DentistNameAr = $"{caseEntity.Dentist?.FirstNameAr} {caseEntity.Dentist?.LastNameAr}".Trim(),
                PatientName = caseEntity.Patient != null 
                    ? $"{caseEntity.Patient.FirstName} {caseEntity.Patient.LastName}" 
                    : caseEntity.PatientNameFree,
                PatientNameAr = caseEntity.Patient != null
                    ? $"{caseEntity.Patient.FirstNameAr} {caseEntity.Patient.LastNameAr}".Trim()
                    : null,
                ReceivedDate = caseEntity.ReceivedDate,
                TrialDate = caseEntity.TrialDate,
                DueDate = caseEntity.DueDate,
                DeliveredDate = caseEntity.DeliveredDate,
                Priority = caseEntity.Priority.ToString(),
                Status = caseEntity.Status.ToString(),
                ClinicalNotes = caseEntity.ClinicalNotes,
                SpecialInstructions = caseEntity.SpecialInstructions,
                ImpressionType = caseEntity.ImpressionType,
                TotalPrice = canSeePrices ? caseEntity.TotalPrice : 0,
                TotalCost = canSeePrices ? caseEntity.TotalCost : 0,
                ProfitMargin = canSeePrices ? caseEntity.ProfitMargin : 0,
                CaseTypeID = caseEntity.CaseTypeID,
                CaseTypeName = caseEntity.CaseType?.Name,
                CaseTypeNameAr = caseEntity.CaseType?.NameAr,
                TechnicianWageCap = canSeePrices ? caseEntity.TechnicianWageCap : null,
                TechnicianWageTotal = canSeePrices
                    ? caseEntity.StageLogs
                        .Where(l => l.AccrualStatus != WageAccrualStatus.Reversed)
                        .Sum(l => l.FinalAmount)
                    : 0,
                TechnicianWageAccrued = canSeePrices
                    ? caseEntity.StageLogs
                        .Where(l => l.AccrualStatus == WageAccrualStatus.Accrued)
                        .Sum(l => l.FinalAmount)
                    : 0,
                TrialRequired = caseEntity.TrialRequired,
                TrialStatus = caseEntity.TrialStatus.ToString(),
                CurrentTrialRound = caseEntity.CurrentTrialRound,
                CaseRequestID = sourceRequest?.CaseRequestID,
                RequestNumber = sourceRequest?.RequestNumber,
                Items = caseEntity.CaseItems.Select(i => new CaseItemDto
                {
                    ItemID = i.ItemID,
                    ProductID = i.ProductID,
                    ProductName = i.Product?.ProductName ?? "",
                    ProductNameAr = i.Product?.ProductNameAr,
                    CategoryID = i.Product?.CategoryID,
                    CategoryName = i.Product?.Category?.CategoryName,
                    CategoryNameAr = i.Product?.Category?.CategoryNameAr,
                    ToothNumbers = i.ToothNumbers,
                    ShadeID = i.ShadeID,
                    ShadeCode = i.Shade?.ShadeCode ?? i.ShadeNote,
                    ShadeNote = i.ShadeNote,
                    Quantity = i.Quantity,
                    UnitPrice = canSeePrices ? i.UnitPrice : 0,
                    LineTotal = canSeePrices ? i.LineTotal : 0,
                    Notes = i.Notes
                }).ToList(),
                Steps = caseEntity.CaseSteps
                    .OrderBy(s => s.ItemID)
                    .ThenBy(s => s.SortOrder)
                    .ThenBy(s => s.StepID)
                    .Select(s => new CaseStepDto
                {
                    StepID = s.StepID,
                    ItemID = s.ItemID,
                    StageTypeID = s.StageTypeID,
                    ProductName = s.CaseItem?.Product?.ProductName,
                    ProductNameAr = s.CaseItem?.Product?.ProductNameAr,
                    StageName = s.StageType?.StageName ?? "",
                    StageNameAr = s.StageType?.StageNameAr,
                    SortOrder = s.SortOrder,
                    TechnicianID = s.TechnicianID,
                    TechnicianName = s.Technician != null ? $"{s.Technician.FirstName} {s.Technician.LastName}" : null,
                    TechnicianNameAr = s.Technician != null ? $"{s.Technician.FirstNameAr} {s.Technician.LastNameAr}".Trim() : null,
                    AssignedAt = s.AssignedAt,
                    AssignedByUserID = s.AssignedByUserID,
                    AssignedByName = s.AssignedByUser?.FullName,
                    DueAt = s.DueAt,
                    AttemptNumber = s.AttemptNumber,
                    Status = s.Status.ToString(),
                    Phase = s.StageType?.Phase.ToString() ?? "Any",
                    StartedAt = s.StartedAt,
                    CompletedAt = s.CompletedAt,
                    DurationMinutes = s.DurationMinutes,
                    LaborCost = canSeePrices ? s.LaborCost : 0,
                    QCPassed = s.QCPassed,
                    IsQCStage = s.StageType?.IsQCStage ?? false,
                    Remarks = s.Remarks
                }).ToList(),
                StageLogs = canSeePrices
                    ? caseEntity.StageLogs.Select(l => new CaseStageLogDto
                    {
                        StageLogID = l.StageLogID,
                        CaseStepID = l.CaseStepID,
                        CaseItemID = l.CaseItemID,
                        ProductName = l.CaseItem?.Product?.ProductName,
                        ProductNameAr = l.CaseItem?.Product?.ProductNameAr,
                        StageTypeID = l.StageTypeID,
                        StageName = l.StageType?.StageName ?? "",
                        StageNameAr = l.StageType?.StageNameAr,
                        TechnicianID = l.TechnicianID,
                        TechnicianName = $"{l.Technician?.FirstName} {l.Technician?.LastName}".Trim(),
                        TechnicianNameAr = $"{l.Technician?.FirstNameAr} {l.Technician?.LastNameAr}".Trim(),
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
                    : new List<CaseStageLogDto>(),
                Trials = caseEntity.CaseTrials
                    .OrderByDescending(t => t.RoundNumber)
                    .Select(t => new CaseTrialDto
                    {
                        TrialID = t.TrialID,
                        CaseID = t.CaseID,
                        CaseNumber = caseEntity.CaseNumber,
                        RoundNumber = t.RoundNumber,
                        Status = t.Status.ToString(),
                        SentAt = t.SentAt,
                        SentByUserID = t.SentByUserID,
                        SentByUserName = t.SentByUser?.FullName,
                        ResponseDueAt = t.ResponseDueAt,
                        DecisionAt = t.DecisionAt,
                        DecisionByUserID = t.DecisionByUserID,
                        DecisionByUserName = t.DecisionByUser?.FullName,
                        DecisionNotes = t.DecisionNotes,
                        ReworkRequestID = t.ReworkRequestID,
                        IsOverdue = t.ResponseDueAt.HasValue &&
                                    t.Status == TrialStatus.SentForTrial &&
                                    t.ResponseDueAt.Value < DateTime.UtcNow,
                        PatientName = caseEntity.Patient != null
                            ? $"{caseEntity.Patient.FirstName} {caseEntity.Patient.LastName}"
                            : caseEntity.PatientNameFree,
                        PatientNameAr = caseEntity.Patient != null
                            ? $"{caseEntity.Patient.FirstNameAr} {caseEntity.Patient.LastNameAr}".Trim()
                            : null,
                        ProductName = string.Join(" + ", caseEntity.CaseItems
                            .Select(i => i.Product?.ProductName)
                            .Where(n => !string.IsNullOrWhiteSpace(n))),
                        ProductNameAr = string.Join(" + ", caseEntity.CaseItems
                            .Select(i => i.Product?.ProductNameAr)
                            .Where(n => !string.IsNullOrWhiteSpace(n))),
                        ToothNumbers = string.Join(" / ", caseEntity.CaseItems
                            .Select(i => i.ToothNumbers)
                            .Where(n => !string.IsNullOrWhiteSpace(n))),
                        ShadeCode = string.Join(", ", caseEntity.CaseItems
                            .Select(i => i.Shade?.ShadeCode ?? i.ShadeNote)
                            .Where(n => !string.IsNullOrWhiteSpace(n))),
                        Priority = caseEntity.Priority.ToString()
                    }).ToList(),
                Events = caseEntity.CaseEvents
                    .OrderByDescending(e => e.PerformedAt)
                    .ThenByDescending(e => e.EventID)
                    .Select(e => new CaseEventDto
                    {
                        EventID = e.EventID,
                        CaseID = e.CaseID,
                        CaseStepID = e.CaseStepID,
                        StageName = e.CaseStep?.StageType?.StageName,
                        StageNameAr = e.CaseStep?.StageType?.StageNameAr,
                        CaseTrialID = e.CaseTrialID,
                        ReworkID = e.ReworkID,
                        EventType = e.EventType.ToString(),
                        FromStatus = e.FromStatus,
                        ToStatus = e.ToStatus,
                        PerformedByUserID = e.PerformedByUserID,
                        PerformedByUserName = e.PerformedByUser?.FullName,
                        PerformedAt = e.PerformedAt,
                        Remarks = e.Remarks
                    }).ToList()
            };
        }

        /// <summary>
        /// Row-level scope: technicians may only open cases with a step of theirs, and
        /// clinic/dentist portal users may only open their own cases.
        /// </summary>
        private void EnsureCanAccess(Case caseEntity)
        {
            var clinicId = Application.Common.Security.PortalScope.ClinicId(_currentUser);
            if (Application.Common.Security.PortalScope.IsClinicPortal(_currentUser))
            {
                if (!clinicId.HasValue || caseEntity.ClinicID != clinicId.Value)
                    throw new ForbiddenAccessException();
                return;
            }

            var dentistId = Application.Common.Security.PortalScope.DentistId(_currentUser);
            if (Application.Common.Security.PortalScope.IsDentistPortal(_currentUser))
            {
                if (!dentistId.HasValue || caseEntity.DentistID != dentistId.Value)
                    throw new ForbiddenAccessException();
                return;
            }

            if (Application.Common.Security.PortalScope.IsTechnicianScope(_currentUser))
            {
                var technicianId = Application.Common.Security.PortalScope.TechnicianId(_currentUser);
                if (technicianId.HasValue &&
                    !caseEntity.CaseSteps.Any(s => s.TechnicianID == technicianId.Value))
                    throw new ForbiddenAccessException();
            }
        }
    }
}