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
    /// <summary>
    /// Updates the header data and the item lines of an existing case. Production
    /// stages are kept in sync: new items receive the stages of their product route,
    /// and the product of an item may only be changed while none of its stages has
    /// started. Delivered and cancelled cases are read-only.
    /// </summary>
    public record UpdateCaseCommand(int CaseID, UpdateCaseCommandData Data) : IRequest<bool>;

    public class UpdateCaseCommandData
    {
        public int ClinicID { get; set; }
        public int DentistID { get; set; }
        public int? PatientID { get; set; }
        public string? PatientNameFree { get; set; }
        public DateTime? ReceivedDate { get; set; }
        public DateTime? TrialDate { get; set; }
        public DateTime DueDate { get; set; }
        public Priority Priority { get; set; } = Priority.Normal;
        public string? ClinicalNotes { get; set; }
        public string? SpecialInstructions { get; set; }
        public string? ImpressionType { get; set; }
        public int? CaseTypeID { get; set; }
        public decimal? TechnicianWageCap { get; set; }
        public List<UpdateCaseItemCommand> Items { get; set; } = new();
    }

    public class UpdateCaseItemCommand
    {
        /// <summary>Existing line to update; omit to add a new line.</summary>
        public int? ItemID { get; set; }
        public int ProductID { get; set; }
        public string ToothNumbers { get; set; } = string.Empty;
        public int? ShadeID { get; set; }
        public string? ShadeNote { get; set; }
        public byte Quantity { get; set; } = 1;
        public decimal UnitPrice { get; set; }
        public string? Notes { get; set; }
    }

    public class UpdateCaseCommandHandler : IRequestHandler<UpdateCaseCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IDateTimeService _dateTime;

        public UpdateCaseCommandHandler(
            IUnitOfWork unitOfWork,
            ICurrentUserService currentUser,
            IDateTimeService dateTime)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _dateTime = dateTime;
        }

        public async Task<bool> Handle(UpdateCaseCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var data = request.Data;

            var caseEntity = await _unitOfWork.Cases.GetWithDetailsAsync(request.CaseID);
            if (caseEntity == null || caseEntity.LabID != labId || caseEntity.IsDeleted)
                throw new NotFoundException(nameof(Case), request.CaseID);

            // Delivered/cancelled cases are historical records: their items, prices
            // and stage history must stay untouched.
            if (caseEntity.Status is CaseStatus.Delivered or CaseStatus.Cancelled)
                throw Fail("Status", "Delivered or cancelled cases cannot be edited.");

            if (data.Items.Count == 0)
                throw Fail("Items", "At least one case item is required.");

            if (data.TechnicianWageCap.HasValue && data.TechnicianWageCap.Value < 0)
                throw Fail("TechnicianWageCap", "Technician wage cap cannot be negative.");

            await EnsureSameLabAsync(labId, data);

            var now = _dateTime.Now;

            caseEntity.ClinicID = data.ClinicID;
            caseEntity.DentistID = data.DentistID;
            caseEntity.PatientID = data.PatientID;
            caseEntity.PatientNameFree = data.PatientNameFree;
            caseEntity.ReceivedDate = data.ReceivedDate ?? caseEntity.ReceivedDate;
            caseEntity.TrialDate = data.TrialDate;
            caseEntity.DueDate = data.DueDate;
            caseEntity.Priority = data.Priority;
            caseEntity.ClinicalNotes = data.ClinicalNotes;
            caseEntity.SpecialInstructions = data.SpecialInstructions;
            caseEntity.ImpressionType = data.ImpressionType;
            caseEntity.CaseTypeID = data.CaseTypeID;
            caseEntity.TechnicianWageCap = data.TechnicianWageCap;

            var defaultStages = (await _unitOfWork.Repository<WorkStageType>()
                    .FindAsync(s => s.LabID == labId))
                .OrderBy(s => s.SortOrder)
                .ToList();

            var productIds = data.Items.Select(i => i.ProductID).Distinct().ToList();
            var productStages = (await _unitOfWork.Repository<ProductStage>()
                    .FindAsync(ps => productIds.Contains(ps.ProductID)))
                .ToList();

            var existingById = caseEntity.CaseItems.ToDictionary(i => i.ItemID);
            var incomingIds = data.Items
                .Where(i => i.ItemID.HasValue)
                .Select(i => i.ItemID!.Value)
                .ToHashSet();

            var itemsToRoute = new List<CaseItem>();

            foreach (var incoming in data.Items)
            {
                var product = await _unitOfWork.Repository<Product>().GetByIdAsync(incoming.ProductID);
                if (product == null || product.IsDeleted ||
                    (product.LabID.HasValue && product.LabID.Value != labId))
                    throw new NotFoundException(nameof(Product), incoming.ProductID);

                if (string.IsNullOrWhiteSpace(incoming.ToothNumbers))
                    throw Fail("Items", "Tooth numbers are required for every case item.");
                if (incoming.Quantity == 0)
                    throw Fail("Items", "Quantity must be greater than zero.");

                CaseItem item;
                if (incoming.ItemID.HasValue)
                {
                    if (!existingById.TryGetValue(incoming.ItemID.Value, out var existingItem))
                        throw new NotFoundException(nameof(CaseItem), incoming.ItemID.Value);

                    item = existingItem;

                    if (item.ProductID != incoming.ProductID)
                    {
                        EnsureItemCanChangeProduct(caseEntity, item);
                        await RemoveStepsAsync(caseEntity, item);
                        item.ProductID = incoming.ProductID;
                        itemsToRoute.Add(item);
                    }
                }
                else
                {
                    item = new CaseItem { ProductID = incoming.ProductID };
                    caseEntity.CaseItems.Add(item);
                    itemsToRoute.Add(item);
                }

                item.ToothNumbers = incoming.ToothNumbers.Trim();
                item.ShadeID = incoming.ShadeID;
                item.ShadeNote = string.IsNullOrWhiteSpace(incoming.ShadeNote)
                    ? null
                    : incoming.ShadeNote.Trim();
                item.Quantity = incoming.Quantity;
                // Users without pricing.view receive 0 prices from the API; keep the
                // stored price for existing lines instead of resetting it.
                if (incoming.UnitPrice > 0)
                    item.UnitPrice = incoming.UnitPrice;
                else if (!incoming.ItemID.HasValue)
                    item.UnitPrice = product.BasePrice;
                item.Notes = string.IsNullOrWhiteSpace(incoming.Notes) ? null : incoming.Notes.Trim();
            }

            // Remove lines the client dropped. Lines with started stages (or wage
            // snapshots) are kept to protect production/accounting history.
            var removed = caseEntity.CaseItems
                .Where(i => i.ItemID != 0 && !incomingIds.Contains(i.ItemID))
                .ToList();

            foreach (var item in removed)
            {
                EnsureItemCanChangeProduct(caseEntity, item);
                await RemoveStepsAsync(caseEntity, item);
                caseEntity.CaseItems.Remove(item);
                await _unitOfWork.Repository<CaseItem>().DeleteAsync(item);
            }

            foreach (var item in itemsToRoute)
            {
                var route = productStages
                    .Where(ps => ps.ProductID == item.ProductID)
                    .OrderBy(ps => ps.SortOrder)
                    .Select(ps => ps.StageTypeID)
                    .ToList();

                var stageIds = route.Count > 0
                    ? route
                    : defaultStages.Select(s => s.StageTypeID).ToList();

                for (var index = 0; index < stageIds.Count; index++)
                {
                    caseEntity.CaseSteps.Add(new CaseStep
                    {
                        CaseItem = item,
                        StageTypeID = stageIds[index],
                        Status = StepStatus.Pending,
                        SortOrder = index + 1
                    });
                }
            }

            caseEntity.TotalPrice = caseEntity.CaseItems.Sum(i => i.LineTotal);
            caseEntity.UpdatedAt = now;

            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        private async Task EnsureSameLabAsync(int labId, UpdateCaseCommandData data)
        {
            var clinic = await _unitOfWork.Clinics.GetByIdAsync(data.ClinicID);
            if (clinic == null || clinic.IsDeleted || clinic.LabID != labId)
                throw new NotFoundException(nameof(Clinic), data.ClinicID);

            var dentist = await _unitOfWork.Repository<Dentist>().GetByIdAsync(data.DentistID);
            if (dentist == null || dentist.IsDeleted || dentist.LabID != labId)
                throw new NotFoundException(nameof(Dentist), data.DentistID);

            if (data.PatientID.HasValue)
            {
                var patient = await _unitOfWork.Repository<Patient>().GetByIdAsync(data.PatientID.Value);
                if (patient == null || patient.LabID != labId)
                    throw new NotFoundException(nameof(Patient), data.PatientID.Value);
            }

            if (data.CaseTypeID.HasValue)
            {
                var caseType = await _unitOfWork.Repository<CaseType>().GetByIdAsync(data.CaseTypeID.Value);
                if (caseType == null || caseType.IsDeleted || caseType.LabID != labId)
                    throw new NotFoundException(nameof(CaseType), data.CaseTypeID.Value);
            }
        }

        private static void EnsureItemCanChangeProduct(Case caseEntity, CaseItem item)
        {
            var hasStartedSteps = caseEntity.CaseSteps
                .Any(s => s.ItemID == item.ItemID && s.Status != StepStatus.Pending);
            var hasStageLogs = caseEntity.StageLogs.Any(l => l.CaseItemID == item.ItemID);

            if (hasStartedSteps || hasStageLogs)
                throw Fail("Items",
                    "Cannot change or remove an item whose production stages have already started.");
        }

        private async Task RemoveStepsAsync(Case caseEntity, CaseItem item)
        {
            var steps = caseEntity.CaseSteps
                .Where(s => s.ItemID == item.ItemID)
                .ToList();

            foreach (var step in steps)
            {
                caseEntity.CaseSteps.Remove(step);
                await _unitOfWork.Repository<CaseStep>().DeleteAsync(step);
            }
        }

        private static ValidationException Fail(string field, string message) =>
            new(new[]
            {
                new FluentValidation.Results.ValidationFailure(field, message)
            });
    }
}
