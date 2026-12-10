using Application.Common.Exceptions;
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

namespace Application.Features.Cases.Commands
{
    public class AddCaseStepCommandData
    {
        /// <summary>Line the stage belongs to; optional when the case has a single line.</summary>
        public int? ItemID { get; set; }
        public int StageTypeID { get; set; }
    }

    public class ReorderCaseStepsCommandData
    {
        public int? ItemID { get; set; }
        public List<int> StepIDs { get; set; } = new();
    }

    public record AddCaseStepCommand(int CaseID, AddCaseStepCommandData Data) : IRequest<bool>;

    public record DeleteCaseStepCommand(int CaseID, int StepID) : IRequest<bool>;

    public record ReorderCaseStepsCommand(int CaseID, ReorderCaseStepsCommandData Data) : IRequest<bool>;

    internal static class CaseStepManagement
    {
        internal static ValidationException Fail(string field, string message) =>
            new(new[] { new FluentValidation.Results.ValidationFailure(field, message) });

        internal static void EnsureEditable(Case caseEntity)
        {
            if (caseEntity.Status is CaseStatus.Delivered or CaseStatus.Cancelled)
                throw Fail("Status", "Delivered or cancelled cases cannot be modified.");
        }

        internal static CaseItem ResolveItem(Case caseEntity, int? itemId)
        {
            if (itemId.HasValue)
            {
                var item = caseEntity.CaseItems.FirstOrDefault(i => i.ItemID == itemId.Value);
                if (item == null)
                    throw new NotFoundException(nameof(CaseItem), itemId.Value);
                return item;
            }

            if (caseEntity.CaseItems.Count == 1)
                return caseEntity.CaseItems.First();

            throw Fail("ItemID", "Select the case item the stage belongs to.");
        }

        internal static void Renumber(Case caseEntity, int itemId)
        {
            var ordered = caseEntity.CaseSteps
                .Where(s => s.ItemID == itemId)
                .OrderBy(s => s.SortOrder)
                .ThenBy(s => s.StepID)
                .ToList();

            for (var index = 0; index < ordered.Count; index++)
                ordered[index].SortOrder = index + 1;
        }
    }

    public class AddCaseStepCommandHandler : IRequestHandler<AddCaseStepCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IDateTimeService _dateTime;

        public AddCaseStepCommandHandler(
            IUnitOfWork unitOfWork,
            ICurrentUserService currentUser,
            IDateTimeService dateTime)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _dateTime = dateTime;
        }

        public async Task<bool> Handle(AddCaseStepCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var caseEntity = await _unitOfWork.Cases.GetWithDetailsAsync(request.CaseID);
            if (caseEntity == null || caseEntity.LabID != labId || caseEntity.IsDeleted)
                throw new NotFoundException(nameof(Case), request.CaseID);

            CaseStepManagement.EnsureEditable(caseEntity);

            var stage = await _unitOfWork.Repository<WorkStageType>().GetByIdAsync(request.Data.StageTypeID);
            if (stage == null || stage.LabID != labId)
                throw new NotFoundException(nameof(WorkStageType), request.Data.StageTypeID);

            var item = CaseStepManagement.ResolveItem(caseEntity, request.Data.ItemID);

            if (caseEntity.CaseSteps.Any(s => s.ItemID == item.ItemID && s.StageTypeID == stage.StageTypeID))
                throw CaseStepManagement.Fail("StageTypeID", "This stage already exists on the item.");

            var nextOrder = caseEntity.CaseSteps
                .Where(s => s.ItemID == item.ItemID)
                .Select(s => s.SortOrder)
                .DefaultIfEmpty(0)
                .Max() + 1;

            caseEntity.CaseSteps.Add(new CaseStep
            {
                CaseID = caseEntity.CaseID,
                ItemID = item.ItemID,
                CaseItem = item,
                StageTypeID = stage.StageTypeID,
                StageType = stage,
                Status = StepStatus.Pending,
                SortOrder = nextOrder
            });

            caseEntity.Status = CaseStatusCalculator.Calculate(caseEntity);
            caseEntity.UpdatedAt = _dateTime.Now;

            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }

    public class DeleteCaseStepCommandHandler : IRequestHandler<DeleteCaseStepCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IDateTimeService _dateTime;

        public DeleteCaseStepCommandHandler(
            IUnitOfWork unitOfWork,
            ICurrentUserService currentUser,
            IDateTimeService dateTime)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _dateTime = dateTime;
        }

        public async Task<bool> Handle(DeleteCaseStepCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var caseEntity = await _unitOfWork.Cases.GetWithDetailsAsync(request.CaseID);
            if (caseEntity == null || caseEntity.LabID != labId || caseEntity.IsDeleted)
                throw new NotFoundException(nameof(Case), request.CaseID);

            CaseStepManagement.EnsureEditable(caseEntity);

            var step = caseEntity.CaseSteps.FirstOrDefault(s => s.StepID == request.StepID);
            if (step == null)
                throw new NotFoundException(nameof(CaseStep), request.StepID);

            // Only untouched stages may be removed; started/done stages and any wage
            // snapshot are production history and must stay.
            if (step.Status != StepStatus.Pending || step.StartedAt.HasValue || step.CompletedAt.HasValue)
                throw CaseStepManagement.Fail("StepID", "Only stages that have not started can be removed.");

            if (caseEntity.StageLogs.Any(l => l.CaseStepID == step.StepID))
                throw CaseStepManagement.Fail("StepID", "A stage with a wage record cannot be removed.");

            var itemId = step.ItemID ?? 0;
            caseEntity.CaseSteps.Remove(step);
            await _unitOfWork.Repository<CaseStep>().DeleteAsync(step);

            if (itemId != 0)
                CaseStepManagement.Renumber(caseEntity, itemId);

            caseEntity.Status = CaseStatusCalculator.Calculate(caseEntity);
            caseEntity.UpdatedAt = _dateTime.Now;

            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }

    public class ReorderCaseStepsCommandHandler : IRequestHandler<ReorderCaseStepsCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IDateTimeService _dateTime;

        public ReorderCaseStepsCommandHandler(
            IUnitOfWork unitOfWork,
            ICurrentUserService currentUser,
            IDateTimeService dateTime)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _dateTime = dateTime;
        }

        public async Task<bool> Handle(ReorderCaseStepsCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var caseEntity = await _unitOfWork.Cases.GetWithDetailsAsync(request.CaseID);
            if (caseEntity == null || caseEntity.LabID != labId || caseEntity.IsDeleted)
                throw new NotFoundException(nameof(Case), request.CaseID);

            CaseStepManagement.EnsureEditable(caseEntity);

            var item = CaseStepManagement.ResolveItem(caseEntity, request.Data.ItemID);
            var current = caseEntity.CaseSteps.Where(s => s.ItemID == item.ItemID).ToList();
            var requested = request.Data.StepIDs ?? new List<int>();

            var requestedSet = requested.ToHashSet();
            if (requested.Count != current.Count ||
                requestedSet.Count != requested.Count ||
                !current.All(s => requestedSet.Contains(s.StepID)))
                throw CaseStepManagement.Fail("StepIDs", "The order must include every stage of the item exactly once.");

            var byId = current.ToDictionary(s => s.StepID);
            for (var index = 0; index < requested.Count; index++)
                byId[requested[index]].SortOrder = index + 1;

            caseEntity.UpdatedAt = _dateTime.Now;
            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }
}
