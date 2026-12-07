using Application.Common.Exceptions;
using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Inventory.Commands
{
    public record RecordInventoryMovementCommand(CreateInventoryMovementCommand Data) : IRequest<int>;

    public class RecordInventoryMovementCommandHandler : IRequestHandler<RecordInventoryMovementCommand, int>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IDateTimeService _dateTime;
        private readonly INotificationService _notification;

        public RecordInventoryMovementCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser, IDateTimeService dateTime, INotificationService notification)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _dateTime = dateTime;
            _notification = notification;
        }

        public async Task<int> Handle(RecordInventoryMovementCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var data = request.Data;

            var material = await _unitOfWork.Materials.GetByIdAsync(data.MaterialID);
            if (material == null || material.IsDeleted)
                throw new NotFoundException(nameof(Material), data.MaterialID);
            if (material.LabID != labId)
                throw new ForbiddenAccessException();

            if (data.CaseID.HasValue)
            {
                var caseExists = await _unitOfWork.Repository<Case>()
                    .ExistsAsync(c => c.CaseID == data.CaseID.Value && c.LabID == labId && !c.IsDeleted);
                if (!caseExists)
                    throw new ValidationException(new[]
                    {
                        new FluentValidation.Results.ValidationFailure("CaseID", "The selected case does not belong to this lab.")
                    });
            }

            if (data.PurchaseID.HasValue)
            {
                var purchaseExists = await _unitOfWork.Repository<Purchase>()
                    .ExistsAsync(p => p.PurchaseID == data.PurchaseID.Value && p.LabID == labId);
                if (!purchaseExists)
                    throw new ValidationException(new[]
                    {
                        new FluentValidation.Results.ValidationFailure("PurchaseID", "The selected purchase does not belong to this lab.")
                    });
            }

            var decreasesStock = data.MovementType == MovementType.OUT || data.MovementType == MovementType.SCRAP;
            if (decreasesStock && data.Qty > material.QtyOnHand)
                throw new ValidationException(new[]
                {
                    new FluentValidation.Results.ValidationFailure(
                        "Qty",
                        $"Insufficient stock. Available quantity is {material.QtyOnHand} {material.Unit}.")
                });

            var movement = new InventoryMovement
            {
                LabID = labId,
                MaterialID = data.MaterialID,
                MovementType = data.MovementType,
                Qty = data.Qty,
                UnitCost = data.UnitCost > 0 ? data.UnitCost : material.UnitCost,
                CaseID = data.CaseID,
                PurchaseID = data.PurchaseID,
                Reference = data.Reference,
                Notes = data.Notes,
                CreatedByUserID = _currentUser.UserId,
                MovementDate = _dateTime.Now
            };

            // Update stock
            if (data.MovementType == MovementType.IN || data.MovementType == MovementType.RETURN)
                material.QtyOnHand += data.Qty;
            else if (decreasesStock)
                material.QtyOnHand -= data.Qty;
            else if (data.MovementType == MovementType.ADJUST)
                material.QtyOnHand = data.Qty;

            material.LastRestockedAt = data.MovementType == MovementType.IN ? _dateTime.Now : material.LastRestockedAt;

            await _unitOfWork.Repository<InventoryMovement>().AddAsync(movement);
            await _unitOfWork.SaveChangesAsync();

            // Check for low stock
            if (material.QtyOnHand <= material.MinStockLevel && material.QtyOnHand > 0)
            {
                await _notification.SendNotificationAsync(
                    labId,
                    null,
                    NotificationType.StockLow,
                    "تنبيه مخزون منخفض",
                    $"المادة {material.MaterialName} وصلت للحد الأدنى ({material.QtyOnHand} {material.Unit})",
                    "Material",
                    material.MaterialID,
                    templateKey: "stockLow",
                    templateData: System.Text.Json.JsonSerializer.Serialize(new
                    {
                        materialName = material.MaterialName,
                        quantity = material.QtyOnHand,
                        unit = material.Unit
                    }));
            }
            else if (material.QtyOnHand == 0)
            {
                await _notification.SendNotificationAsync(
                    labId,
                    null,
                    NotificationType.StockLow,
                    "نفاد المخزون",
                    $"المادة {material.MaterialName} نفدت من المخزون",
                    "Material",
                    material.MaterialID,
                    templateKey: "stockOut",
                    templateData: System.Text.Json.JsonSerializer.Serialize(new
                    {
                        materialName = material.MaterialName
                    }));
            }

            return movement.MovementID;
        }
    }
}
