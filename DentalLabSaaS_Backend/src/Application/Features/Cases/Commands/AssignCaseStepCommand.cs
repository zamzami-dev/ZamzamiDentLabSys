using Application.Common.Exceptions;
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
    /// <summary>
    /// Lets a technician take an unassigned stage. Only the linked technician may
    /// claim for themselves; handing a stage to somebody else needs <c>cases.assign</c>.
    /// </summary>
    public record ClaimCaseStepCommand(int CaseID, int StepID) : IRequest<bool>;

    /// <summary>
    /// Assigns or reassigns a stage to a technician. Requires <c>cases.assign</c>.
    /// </summary>
    public record AssignCaseStepCommand(
        int CaseID,
        int StepID,
        int TechnicianID,
        DateTime? DueAt,
        string? Remarks) : IRequest<bool>;

    public class ClaimCaseStepCommandHandler : IRequestHandler<ClaimCaseStepCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IDateTimeService _dateTime;

        public ClaimCaseStepCommandHandler(
            IUnitOfWork unitOfWork,
            ICurrentUserService currentUser,
            IDateTimeService dateTime)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _dateTime = dateTime;
        }

        public async Task<bool> Handle(ClaimCaseStepCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var technicianId = ResolveTechnicianId();

            var caseEntity = await LoadCaseAsync(labId, request.CaseID);
            var step = caseEntity.CaseSteps.FirstOrDefault(s => s.StepID == request.StepID)
                       ?? throw new NotFoundException(nameof(CaseStep), request.StepID);

            if (step.TechnicianID.HasValue && step.TechnicianID.Value != technicianId)
                throw new ForbiddenAccessException();

            if (step.Status != StepStatus.Pending)
                throw new ValidationException(new[]
                {
                    new FluentValidation.Results.ValidationFailure(
                        "Status", "Only pending stages can be claimed.")
                });

            var canOverride = await _currentUser.HasPermissionAsync("cases.assign");
            if (!canOverride && !CaseStepSequence.IsPreviousDone(caseEntity, step))
                throw new ValidationException(new[]
                {
                    new FluentValidation.Results.ValidationFailure(
                        "Status", "The previous stage of this item must be completed or skipped first.")
                });

            if (step.StageType?.Phase == StagePhase.PostTrial &&
                caseEntity.TrialRequired && caseEntity.TrialStatus != TrialStatus.Approved)
                throw new ValidationException(new[]
                {
                    new FluentValidation.Results.ValidationFailure(
                        "Status", "The dentist trial must be approved before this post-trial stage can start.")
                });

            var now = _dateTime.Now;
            step.TechnicianID = technicianId;
            step.AssignedAt = now;
            step.AssignedByUserID = _currentUser.UserId;

            if (!step.DueAt.HasValue && step.StageType?.DefaultDuration is > 0)
                step.DueAt = now.AddMinutes(step.StageType.DefaultDuration.Value);

            await _unitOfWork.Repository<CaseEvent>().AddAsync(new CaseEvent
            {
                LabID = labId,
                CaseID = caseEntity.CaseID,
                CaseStepID = step.StepID,
                EventType = CaseEventType.Claimed,
                ToStatus = step.Status.ToString(),
                PerformedByUserID = _currentUser.UserId,
                PerformedAt = now
            });

            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        private int ResolveTechnicianId()
        {
            if (string.Equals(_currentUser.LinkedEntityType, "Technician", StringComparison.OrdinalIgnoreCase) &&
                _currentUser.LinkedEntityId.HasValue)
                return _currentUser.LinkedEntityId.Value;

            throw new ForbiddenAccessException();
        }

        private async Task<Case> LoadCaseAsync(int labId, int caseId)
        {
            var caseEntity = await _unitOfWork.Cases.GetWithDetailsAsync(caseId);
            if (caseEntity == null || caseEntity.LabID != labId || caseEntity.IsDeleted)
                throw new NotFoundException(nameof(Case), caseId);

            if (caseEntity.Status is CaseStatus.Delivered or CaseStatus.Cancelled)
                throw new ValidationException(new[]
                {
                    new FluentValidation.Results.ValidationFailure(
                        "Status", "Delivered or cancelled cases cannot be modified.")
                });

            return caseEntity;
        }
    }

    public class AssignCaseStepCommandHandler : IRequestHandler<AssignCaseStepCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IDateTimeService _dateTime;
        private readonly INotificationService _notification;

        public AssignCaseStepCommandHandler(
            IUnitOfWork unitOfWork,
            ICurrentUserService currentUser,
            IDateTimeService dateTime,
            INotificationService notification)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _dateTime = dateTime;
            _notification = notification;
        }

        public async Task<bool> Handle(AssignCaseStepCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            if (!await _currentUser.HasPermissionAsync("cases.assign"))
                throw new ForbiddenAccessException();

            var caseEntity = await _unitOfWork.Cases.GetWithDetailsAsync(request.CaseID);
            if (caseEntity == null || caseEntity.LabID != labId || caseEntity.IsDeleted)
                throw new NotFoundException(nameof(Case), request.CaseID);

            if (caseEntity.Status is CaseStatus.Delivered or CaseStatus.Cancelled)
                throw new ValidationException(new[]
                {
                    new FluentValidation.Results.ValidationFailure(
                        "Status", "Delivered or cancelled cases cannot be modified.")
                });

            var step = caseEntity.CaseSteps.FirstOrDefault(s => s.StepID == request.StepID)
                       ?? throw new NotFoundException(nameof(CaseStep), request.StepID);

            if (step.Status is StepStatus.Done or StepStatus.Skipped)
                throw new ValidationException(new[]
                {
                    new FluentValidation.Results.ValidationFailure(
                        "Status", "Completed or skipped stages cannot be reassigned.")
                });

            var technician = await _unitOfWork.Repository<Technician>().GetByIdAsync(request.TechnicianID);
            if (technician == null || technician.LabID != labId || technician.IsDeleted)
                throw new NotFoundException(nameof(Technician), request.TechnicianID);

            var now = _dateTime.Now;
            var changed = step.TechnicianID != technician.TechnicianID;

            step.TechnicianID = technician.TechnicianID;
            step.AssignedAt = now;
            step.AssignedByUserID = _currentUser.UserId;

            if (request.DueAt.HasValue)
                step.DueAt = request.DueAt;
            else if (!step.DueAt.HasValue && step.StageType?.DefaultDuration is > 0)
                step.DueAt = now.AddMinutes(step.StageType.DefaultDuration.Value);

            if (changed)
            {
                await _unitOfWork.Repository<CaseEvent>().AddAsync(new CaseEvent
                {
                    LabID = labId,
                    CaseID = caseEntity.CaseID,
                    CaseStepID = step.StepID,
                    EventType = CaseEventType.Assigned,
                    ToStatus = step.Status.ToString(),
                    PerformedByUserID = _currentUser.UserId,
                    PerformedAt = now,
                    Remarks = request.Remarks
                });
            }

            await _unitOfWork.SaveChangesAsync();

            if (changed)
                await NotifyAssignedUserAsync(labId, caseEntity, step, technician, request.Remarks);

            return true;
        }

        private async Task NotifyAssignedUserAsync(
            int labId,
            Case caseEntity,
            CaseStep step,
            Technician technician,
            string? remarks)
        {
            var assignedUser = (await _unitOfWork.Repository<User>()
                    .FindAsync(u => u.LabID == labId &&
                                    !u.IsDeleted &&
                                    u.IsActive &&
                                    u.LinkedEntityType == "Technician" &&
                                    u.LinkedEntityID == technician.TechnicianID))
                .FirstOrDefault();

            if (assignedUser == null)
                return;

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
                    technicianName = assignedUser.FullName,
                    remarks
                }));
        }
    }
}
