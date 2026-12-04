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
    public record UpdateCaseStepCommand(
        int CaseID,
        int StepID,
        StepStatus Status,
        int? TechnicianID,
        string? Remarks,
        bool? QCPassed) : IRequest<bool>;

    public class UpdateCaseStepCommandHandler : IRequestHandler<UpdateCaseStepCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IDateTimeService _dateTime;

        public UpdateCaseStepCommandHandler(
            IUnitOfWork unitOfWork,
            ICurrentUserService currentUser,
            IDateTimeService dateTime)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _dateTime = dateTime;
        }

        public async Task<bool> Handle(UpdateCaseStepCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var caseEntity = await _unitOfWork.Cases.GetWithDetailsAsync(request.CaseID);
            if (caseEntity == null || caseEntity.LabID != labId || caseEntity.IsDeleted)
                throw new NotFoundException(nameof(Case), request.CaseID);

            var step = caseEntity.CaseSteps.FirstOrDefault(s => s.StepID == request.StepID);
            if (step == null)
                throw new NotFoundException(nameof(CaseStep), request.StepID);

            if (request.TechnicianID.HasValue)
            {
                var technician = await _unitOfWork.Repository<Technician>().GetByIdAsync(request.TechnicianID.Value);
                if (technician == null || technician.LabID != labId || technician.IsDeleted)
                    throw new NotFoundException(nameof(Technician), request.TechnicianID.Value);
                step.TechnicianID = technician.TechnicianID;
            }

            var now = _dateTime.Now;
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

            caseEntity.Status = CalculateCaseStatus(caseEntity);
            caseEntity.UpdatedAt = now;

            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        private static CaseStatus CalculateCaseStatus(Case caseEntity)
        {
            if (caseEntity.Status is CaseStatus.Delivered or CaseStatus.Cancelled)
                return caseEntity.Status;

            var steps = caseEntity.CaseSteps.ToList();
            if (steps.Count == 0)
                return caseEntity.Status;

            var qcSteps = steps.Where(s => s.StageType?.IsQCStage == true).ToList();
            if (qcSteps.Any(s => s.QCPassed == false))
                return CaseStatus.Rework;

            if (steps.Any(s => s.Status == StepStatus.InProgress))
            {
                return steps.Any(s => s.Status == StepStatus.InProgress && s.StageType?.IsQCStage == true)
                    ? CaseStatus.QC
                    : CaseStatus.InProgress;
            }

            if (steps.All(s => s.Status is StepStatus.Done or StepStatus.Skipped))
            {
                if (qcSteps.Count == 0 || qcSteps.All(s => s.QCPassed == true))
                    return CaseStatus.Ready;
                return CaseStatus.QC;
            }

            if (steps.Any(s => s.Status is StepStatus.Done or StepStatus.Skipped))
                return CaseStatus.InProgress;

            return CaseStatus.Received;
        }
    }
}
