using Application.Common.Exceptions;
using Application.Common.Pricing;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Cases.Commands
{
    public record UpdateCaseStepCommand(
        int CaseID,
        int StepID,
        StepStatus Status,
        int? TechnicianID,
        string? Remarks,
        bool? QCPassed,
        bool IsRework = false,
        FaultSide? FaultSide = null,
        decimal? ReworkFactor = null) : IRequest<bool>;

    public class UpdateCaseStepCommandHandler : IRequestHandler<UpdateCaseStepCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IDateTimeService _dateTime;
        private readonly ITechnicianPricingService _pricing;
        private readonly INotificationService _notification;

        public UpdateCaseStepCommandHandler(
            IUnitOfWork unitOfWork,
            ICurrentUserService currentUser,
            IDateTimeService dateTime,
            ITechnicianPricingService pricing,
            INotificationService notification)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _dateTime = dateTime;
            _pricing = pricing;
            _notification = notification;
        }

        public async Task<bool> Handle(UpdateCaseStepCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var caseEntity = await _unitOfWork.Cases.GetWithDetailsAsync(request.CaseID);
            if (caseEntity == null || caseEntity.LabID != labId || caseEntity.IsDeleted)
                throw new NotFoundException(nameof(Case), request.CaseID);

            if (caseEntity.Status is CaseStatus.Delivered or CaseStatus.Cancelled)
                throw new ValidationException(new[]
                {
                    new FluentValidation.Results.ValidationFailure(
                        "Status", "Delivered or cancelled cases cannot be modified.")
                });

            var step = caseEntity.CaseSteps.FirstOrDefault(s => s.StepID == request.StepID);
            if (step == null)
                throw new NotFoundException(nameof(CaseStep), request.StepID);

            // A user linked to a technician record may only work on their own steps, and only
            // case-assign holders may hand a step to a different technician.
            var linkedTechnicianId = string.Equals(_currentUser.LinkedEntityType, "Technician",
                StringComparison.OrdinalIgnoreCase)
                ? _currentUser.LinkedEntityId
                : null;

            var changingAssignment = request.TechnicianID.HasValue &&
                                     step.TechnicianID != request.TechnicianID.Value;

            if (changingAssignment &&
                linkedTechnicianId != request.TechnicianID.Value &&
                !await _currentUser.HasPermissionAsync("cases.assign"))
                throw new ForbiddenAccessException();

            if (!changingAssignment && linkedTechnicianId.HasValue &&
                step.TechnicianID.HasValue && step.TechnicianID.Value != linkedTechnicianId.Value &&
                !await _currentUser.HasPermissionAsync("cases.assign"))
                throw new ForbiddenAccessException();

            // Quality-control stages can only be completed or failed by a QC approver.
            var isQcStage = step.StageType?.IsQCStage == true;
            var touchesQcDecision = request.QCPassed.HasValue || request.IsRework ||
                                    request.Status == StepStatus.Done;
            if (isQcStage && touchesQcDecision &&
                !await _currentUser.HasPermissionAsync("qc.approve"))
                throw new ForbiddenAccessException();

            var now = _dateTime.Now;
            var previousStepStatus = step.Status;
            var originalTechnicianId = step.TechnicianID;
            var autoClaimed = false;

            // A stage cannot start before the previous stage of the same item is done or skipped.
            // `cases.assign` holders may override the order.
            var isStarting = previousStepStatus == StepStatus.Pending &&
                             request.Status is StepStatus.InProgress or StepStatus.Done or StepStatus.Skipped;
            if (isStarting && !CaseStepSequence.IsPreviousDone(caseEntity, step) &&
                !await _currentUser.HasPermissionAsync("cases.assign"))
            {
                throw new ValidationException(new[]
                {
                    new FluentValidation.Results.ValidationFailure(
                        "Status", "The previous stage of this item must be completed or skipped first.")
                });
            }

            // Post-trial stages wait for the dentist trial to be approved.
            if (isStarting && step.StageType?.Phase == StagePhase.PostTrial &&
                caseEntity.TrialRequired && caseEntity.TrialStatus != TrialStatus.Approved)
            {
                throw new ValidationException(new[]
                {
                    new FluentValidation.Results.ValidationFailure(
                        "Status", "The dentist trial must be approved before this post-trial stage can start.")
                });
            }

            var technicianId = step.TechnicianID;
            if (request.TechnicianID.HasValue)
            {
                var technician = await _unitOfWork.Repository<Technician>().GetByIdAsync(request.TechnicianID.Value);
                if (technician == null || technician.LabID != labId || technician.IsDeleted)
                    throw new NotFoundException(nameof(Technician), request.TechnicianID.Value);
                step.TechnicianID = technician.TechnicianID;
                technicianId = technician.TechnicianID;
                if (originalTechnicianId != technician.TechnicianID)
                {
                    step.AssignedAt = now;
                    step.AssignedByUserID = _currentUser.UserId;
                }
            }
            else if (step.TechnicianID == null && linkedTechnicianId.HasValue &&
                     request.Status != StepStatus.Pending)
            {
                // A technician who starts an unassigned stage implicitly claims it.
                step.TechnicianID = linkedTechnicianId;
                technicianId = linkedTechnicianId;
                step.AssignedAt = now;
                step.AssignedByUserID = _currentUser.UserId;
                autoClaimed = true;
            }

            step.Status = request.Status;

            switch (request.Status)
            {
                case StepStatus.InProgress:
                    step.StartedAt ??= now;
                    step.CompletedAt = null;
                    break;
                case StepStatus.Done:
                    step.StartedAt ??= now;
                    step.CompletedAt ??= now;
                    break;
                case StepStatus.Skipped:
                    step.CompletedAt ??= now;
                    break;
                case StepStatus.Pending:
                    step.StartedAt = null;
                    step.CompletedAt = null;
                    step.QCPassed = null;
                    break;
            }

            if (request.QCPassed.HasValue)
                step.QCPassed = request.QCPassed;
            if (request.Remarks != null)
                step.Remarks = string.IsNullOrWhiteSpace(request.Remarks) ? null : request.Remarks.Trim();

            await SyncStageLogAsync(labId, caseEntity, step, technicianId,
                request, cancellationToken);

            await AddStepEventsAsync(labId, caseEntity, step, request, previousStepStatus,
                originalTechnicianId, autoClaimed, now);

            var previousStatus = caseEntity.Status;
            caseEntity.Status = CaseStatusCalculator.Calculate(caseEntity);
            caseEntity.UpdatedAt = now;

            await _unitOfWork.SaveChangesAsync();

            // الأجر لا يُرحّل إلا بعد اعتماد الجودة أو التسليم.
            if (caseEntity.Status is CaseStatus.Ready or CaseStatus.Delivered)
            {
                var accrued = await _pricing.AccrueCaseWagesAsync(labId, caseEntity.CaseID);
                if (accrued > 0)
                    await _unitOfWork.SaveChangesAsync();
            }

            await NotifyStepEventsAsync(labId, caseEntity, step, technicianId,
                request, previousStatus, changingAssignment);

            return true;
        }

        private async Task AddStepEventsAsync(
            int labId,
            Case caseEntity,
            CaseStep step,
            UpdateCaseStepCommand request,
            StepStatus previousStatus,
            int? originalTechnicianId,
            bool autoClaimed,
            DateTime now)
        {
            var events = _unitOfWork.Repository<CaseEvent>();

            if (autoClaimed || originalTechnicianId != step.TechnicianID)
            {
                await events.AddAsync(new CaseEvent
                {
                    LabID = labId,
                    CaseID = caseEntity.CaseID,
                    CaseStepID = step.StepID,
                    EventType = autoClaimed ? CaseEventType.Claimed : CaseEventType.Assigned,
                    ToStatus = step.Status.ToString(),
                    PerformedByUserID = _currentUser.UserId,
                    PerformedAt = now,
                    Remarks = request.Remarks
                });
            }

            if (previousStatus == request.Status)
                return;

            var eventType = request.Status switch
            {
                StepStatus.InProgress => CaseEventType.Started,
                StepStatus.Done => step.StageType?.IsQCStage == true
                    ? (request.QCPassed == false ? CaseEventType.QcFailed : CaseEventType.QcPassed)
                    : CaseEventType.Completed,
                StepStatus.Skipped => CaseEventType.Skipped,
                StepStatus.Pending => CaseEventType.Reopened,
                _ => (CaseEventType?)null
            };

            if (!eventType.HasValue)
                return;

            await events.AddAsync(new CaseEvent
            {
                LabID = labId,
                CaseID = caseEntity.CaseID,
                CaseStepID = step.StepID,
                EventType = eventType.Value,
                FromStatus = previousStatus.ToString(),
                ToStatus = request.Status.ToString(),
                PerformedByUserID = _currentUser.UserId,
                PerformedAt = now,
                Remarks = request.Remarks
            });
        }

        private async Task NotifyStepEventsAsync(
            int labId,
            Case caseEntity,
            CaseStep step,
            int? technicianId,
            UpdateCaseStepCommand request,
            CaseStatus previousStatus,
            bool assignmentChanged)
        {
            var isRework = request.IsRework || request.QCPassed == false;

            // إشعار الفني عند إسناد المرحلة إليه أو تغيير المسؤول عنها.
            if (assignmentChanged && technicianId.HasValue)
            {
                var assignedUser = (await _unitOfWork.Repository<User>()
                        .FindAsync(u => u.LabID == labId &&
                                        !u.IsDeleted &&
                                        u.IsActive &&
                                        u.LinkedEntityType == "Technician" &&
                                        u.LinkedEntityID == technicianId.Value))
                    .FirstOrDefault();

                if (assignedUser != null)
                {
                    await _notification.SendNotificationAsync(
                        labId,
                        assignedUser.Id,
                        NotificationType.CaseAssigned,
                        "تم إسناد مرحلة",
                        $"تم إسناد مرحلة {step.StageType?.StageName ?? "غير محددة"} في الحالة {caseEntity.CaseNumber} إليك.",
                        "Case",
                        caseEntity.CaseID,
                        templateKey: "caseAssigned",
                        templateData: System.Text.Json.JsonSerializer.Serialize(new
                        {
                            caseNumber = caseEntity.CaseNumber,
                            stageName = step.StageType?.StageName,
                            technicianName = assignedUser.FullName
                        }));
                }
            }

            if (isRework && technicianId.HasValue)
            {
                var technicianUser = (await _unitOfWork.Repository<User>()
                        .FindAsync(u => u.LabID == labId &&
                                        !u.IsDeleted &&
                                        u.LinkedEntityType == "Technician" &&
                                        u.LinkedEntityID == technicianId.Value))
                    .FirstOrDefault();

                var additional = technicianUser != null
                    ? new[] { technicianUser.Id }
                    : Array.Empty<int>();

                await _notification.SendNotificationAsync(
                    labId,
                    null,
                    NotificationType.ReworkRequest,
                    "طلب إعادة عمل",
                    $"الحالة {caseEntity.CaseNumber} تحتاج إعادة عمل في مرحلة {step.StageType?.StageName ?? "غير محددة"}.",
                    "Case",
                    caseEntity.CaseID,
                    templateKey: "reworkRequest",
                    templateData: System.Text.Json.JsonSerializer.Serialize(new
                    {
                        caseNumber = caseEntity.CaseNumber,
                        stageName = step.StageType?.StageName,
                        remarks = request.Remarks
                    }),
                    additionalUserIds: additional);
            }

            if (previousStatus != CaseStatus.Ready && caseEntity.Status == CaseStatus.Ready)
            {
                await _notification.SendNotificationAsync(
                    labId,
                    null,
                    NotificationType.CaseReady,
                    "حالة جاهزة للتسليم",
                    $"الحالة {caseEntity.CaseNumber} جاهزة للتسليم",
                    "Case",
                    caseEntity.CaseID,
                    templateKey: "caseReady",
                    templateData: System.Text.Json.JsonSerializer.Serialize(new
                    {
                        caseNumber = caseEntity.CaseNumber
                    }));
            }
        }

        private async Task SyncStageLogAsync(
            int labId,
            Case caseEntity,
            CaseStep step,
            int? technicianId,
            UpdateCaseStepCommand request,
            CancellationToken cancellationToken)
        {
            var existing = (await _unitOfWork.Repository<CaseStageLog>()
                .FindAsync(l => l.LabID == labId && l.CaseStepID == step.StepID &&
                                l.AccrualStatus != WageAccrualStatus.Reversed))
                .OrderByDescending(l => l.StageLogID)
                .FirstOrDefault();

            if (request.Status == StepStatus.Pending)
            {
                // إعادة المرحلة إلى الانتظار تلغي الأجر غير المرحّل فقط.
                if (existing != null && existing.AccrualStatus == WageAccrualStatus.Pending)
                    await _unitOfWork.Repository<CaseStageLog>().DeleteAsync(existing);
                return;
            }

            if (request.Status is not (StepStatus.Done or StepStatus.Skipped) || !technicianId.HasValue)
                return;

            var isRework = request.IsRework || request.QCPassed == false;
            if (existing != null && existing.AccrualStatus == WageAccrualStatus.Accrued && !isRework)
                return; // snapshot مرحّل لا يُعدّل.

            var calculation = await _pricing.CalculateAsync(
                labId, caseEntity, step, technicianId.Value,
                isRework, request.FaultSide, request.ReworkFactor,
                existing?.AccrualStatus == WageAccrualStatus.Pending ? existing.StageLogID : null,
                cancellationToken);

            CaseStageLog target;
            if (existing != null && existing.AccrualStatus == WageAccrualStatus.Pending)
            {
                target = existing;
            }
            else
            {
                target = new CaseStageLog
                {
                    LabID = labId,
                    CaseID = caseEntity.CaseID,
                    CaseStepID = step.StepID,
                    StageTypeID = step.StageTypeID,
                    TechnicianID = technicianId.Value,
                    CreatedAt = DateTime.UtcNow
                };
                await _unitOfWork.Repository<CaseStageLog>().AddAsync(target);
            }

            target.CaseTypeID = caseEntity.CaseTypeID;
            target.CaseItemID = step.ItemID;
            target.PolicyID = calculation.Policy?.PolicyID;
            target.WageType = calculation.WageType;
            target.Unit = calculation.Unit;
            target.Basis = calculation.Basis;
            target.BaseAmount = calculation.BaseAmount;
            target.Quantity = calculation.Quantity;
            target.Rate = calculation.Rate;
            target.CalculatedAmount = calculation.CalculatedAmount;
            target.IsRework = isRework;
            target.FaultSide = isRework ? request.FaultSide : null;
            target.ReworkFactor = calculation.ReworkFactor;
            target.FinalAmount = calculation.FinalAmount;
            target.Notes = request.Remarks;
        }
    }
}
