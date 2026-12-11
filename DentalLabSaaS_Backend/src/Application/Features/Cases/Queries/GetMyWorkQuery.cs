using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Cases.Queries
{
    /// <summary>
    /// Technician work queue. One row per production stage, including unassigned
    /// stages that can be claimed when the previous stage is already done.
    /// </summary>
    public record GetMyWorkQuery(string? Tab = null) : IRequest<List<MyWorkItemDto>>;

    public class GetMyWorkQueryHandler : IRequestHandler<GetMyWorkQuery, List<MyWorkItemDto>>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IDateTimeService _dateTime;

        public GetMyWorkQueryHandler(
            IUnitOfWork unitOfWork,
            ICurrentUserService currentUser,
            IDateTimeService dateTime)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _dateTime = dateTime;
        }

        public async Task<List<MyWorkItemDto>> Handle(GetMyWorkQuery request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new Common.Exceptions.ForbiddenAccessException();
            var technicianId = ResolveTechnicianId();
            if (!technicianId.HasValue)
                return new List<MyWorkItemDto>();

            var now = _dateTime.Now;

            var steps = await _unitOfWork.Repository<CaseStep>().Query()
                .Include(s => s.StageType)
                .Include(s => s.Technician)
                .Include(s => s.CaseItem!).ThenInclude(i => i.Product)
                .Include(s => s.CaseItem!).ThenInclude(i => i.Shade)
                .Include(s => s.Case!).ThenInclude(c => c.Patient)
                .Include(s => s.Case!).ThenInclude(c => c.CaseItems).ThenInclude(i => i.Product)
                .Include(s => s.Case!).ThenInclude(c => c.CaseSteps).ThenInclude(cs => cs.StageType)
                .Where(s => s.Case != null && s.Case.LabID == labId && !s.Case.IsDeleted)
                .ToListAsync(cancellationToken);

            var mySteps = steps.Where(s => s.TechnicianID == technicianId.Value).ToList();
            var available = steps
                .Where(s => s.TechnicianID == null && s.Status == StepStatus.Pending)
                .Where(s => CanStart(s, null, now))
                .ToList();

            var tab = (request.Tab ?? string.Empty).Trim().ToLowerInvariant();

            IEnumerable<CaseStep> selected = tab switch
            {
                "assigned" => mySteps.Where(s => s.Status == StepStatus.Pending),
                "inprogress" or "in-progress" => mySteps.Where(s => s.Status == StepStatus.InProgress),
                "overdue" => mySteps.Where(s => IsActive(s) && GetDue(s) < now),
                "available" => available,
                "completed" => mySteps.Where(s => s.Status is StepStatus.Done or StepStatus.Skipped),
                _ => mySteps.Where(IsActive).Concat(available)
            };

            return selected
                .OrderByDescending(s => s.Case!.Priority)
                .ThenBy(GetDue)
                .ThenBy(s => s.SortOrder)
                .Select(s => Map(s, technicianId.Value, now))
                .ToList();
        }

        private int? ResolveTechnicianId()
        {
            if (string.Equals(_currentUser.LinkedEntityType, "Technician", StringComparison.OrdinalIgnoreCase) &&
                _currentUser.LinkedEntityId.HasValue)
                return _currentUser.LinkedEntityId.Value;
            return null;
        }

        private static bool IsActive(CaseStep step) =>
            step.Status is StepStatus.Pending or StepStatus.InProgress;

        private static DateTime GetDue(CaseStep step) =>
            step.DueAt ?? step.Case?.DueDate ?? DateTime.MaxValue;

        private static bool CanStart(CaseStep step, int? technicianId, DateTime now)
        {
            if (step.Status != StepStatus.Pending)
                return false;
            if (technicianId.HasValue && step.TechnicianID.HasValue &&
                step.TechnicianID.Value != technicianId.Value)
                return false;
            if (!CaseStepSequence.IsPreviousDone(step.Case!, step))
                return false;
            if (step.StageType?.Phase == StagePhase.PostTrial &&
                step.Case!.TrialRequired &&
                step.Case.TrialStatus != TrialStatus.Approved)
                return false;
            return true;
        }

        private static MyWorkItemDto Map(CaseStep step, int technicianId, DateTime now)
        {
            var caseEntity = step.Case!;
            var previous = CaseStepSequence.GetPreviousStep(caseEntity, step);
            var previousDone = previous == null ||
                               previous.Status is StepStatus.Done or StepStatus.Skipped;
            var phaseAllowed = step.StageType?.Phase != StagePhase.PostTrial ||
                               !caseEntity.TrialRequired ||
                               caseEntity.TrialStatus == TrialStatus.Approved;
            var isMine = step.TechnicianID == technicianId;
            var due = GetDue(step);

            var productName = step.CaseItem?.Product?.ProductName;
            var productNameAr = step.CaseItem?.Product?.ProductNameAr;

            return new MyWorkItemDto
            {
                CaseID = caseEntity.CaseID,
                CaseNumber = caseEntity.CaseNumber,
                PatientName = caseEntity.Patient != null
                    ? $"{caseEntity.Patient.FirstName} {caseEntity.Patient.LastName}".Trim()
                    : caseEntity.PatientNameFree,
                PatientNameAr = caseEntity.Patient != null
                    ? $"{caseEntity.Patient.FirstNameAr} {caseEntity.Patient.LastNameAr}".Trim()
                    : null,
                ProductName = string.IsNullOrWhiteSpace(productName)
                    ? string.Join(" + ", caseEntity.CaseItems
                        .Select(i => i.Product?.ProductName)
                        .Where(n => !string.IsNullOrWhiteSpace(n)))
                    : productName,
                ProductNameAr = string.IsNullOrWhiteSpace(productNameAr)
                    ? string.Join(" + ", caseEntity.CaseItems
                        .Select(i => i.Product?.ProductNameAr)
                        .Where(n => !string.IsNullOrWhiteSpace(n)))
                    : productNameAr,
                ToothNumbers = step.CaseItem?.ToothNumbers
                    ?? string.Join(" / ", caseEntity.CaseItems
                        .Select(i => i.ToothNumbers)
                        .Where(n => !string.IsNullOrWhiteSpace(n))),
                ShadeCode = step.CaseItem?.Shade?.ShadeCode
                    ?? step.CaseItem?.ShadeNote
                    ?? string.Join(", ", caseEntity.CaseItems
                        .Select(i => i.Shade?.ShadeCode ?? i.ShadeNote)
                        .Where(n => !string.IsNullOrWhiteSpace(n))),
                Priority = caseEntity.Priority.ToString(),
                DueDate = caseEntity.DueDate,
                CaseStatus = caseEntity.Status.ToString(),

                StepID = step.StepID,
                ItemID = step.ItemID,
                StageTypeID = step.StageTypeID,
                StageName = step.StageType?.StageName ?? string.Empty,
                StageNameAr = step.StageType?.StageNameAr,
                Phase = step.StageType?.Phase.ToString() ?? StagePhase.Any.ToString(),
                SortOrder = step.SortOrder,
                Status = step.Status.ToString(),
                AttemptNumber = step.AttemptNumber,
                StartedAt = step.StartedAt,
                CompletedAt = step.CompletedAt,
                DueAt = step.DueAt,
                Remarks = step.Remarks,

                TechnicianID = step.TechnicianID,
                TechnicianName = step.Technician != null
                    ? $"{step.Technician.FirstName} {step.Technician.LastName}".Trim()
                    : null,
                TechnicianNameAr = step.Technician != null
                    ? $"{step.Technician.FirstNameAr} {step.Technician.LastNameAr}".Trim()
                    : null,
                IsAssignedToMe = isMine,
                CanStart = step.Status == StepStatus.Pending &&
                           (isMine || step.TechnicianID == null) &&
                           previousDone && phaseAllowed,
                IsOverdue = IsActive(step) && due < now,

                PreviousStageDone = previousDone,
                PreviousStageName = previous?.StageType?.StageName,
                PreviousStageNameAr = previous?.StageType?.StageNameAr,

                TrialRequired = caseEntity.TrialRequired,
                TrialStatus = caseEntity.TrialStatus.ToString(),
                SpecialInstructions = caseEntity.SpecialInstructions,
                ClinicalNotes = caseEntity.ClinicalNotes
            };
        }
    }
}
