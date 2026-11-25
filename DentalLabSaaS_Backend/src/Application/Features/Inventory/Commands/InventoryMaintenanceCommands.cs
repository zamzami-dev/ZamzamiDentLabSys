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

namespace Application.Features.Inventory
{
    public record UpdateMaterialCommand(UpdateMaterialCommandData Data) : IRequest<bool>;

    public class UpdateMaterialCommandData
    {
        public int MaterialID { get; set; }
        public int? SupplierID { get; set; }
        public string MaterialName { get; set; } = string.Empty;
        public MaterialType MaterialType { get; set; } = MaterialType.Other;
        public string Unit { get; set; } = string.Empty;
        public decimal MinStockLevel { get; set; }
        public decimal ReorderQty { get; set; }
        public decimal UnitCost { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class UpdateMaterialCommandHandler : IRequestHandler<UpdateMaterialCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;

        public UpdateMaterialCommandHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<bool> Handle(UpdateMaterialCommand request, CancellationToken cancellationToken)
        {
            var data = request.Data;
            var material = await _unitOfWork.Materials.GetByIdAsync(data.MaterialID);
            if (material == null || material.IsDeleted)
                throw new NotFoundException(nameof(Material), data.MaterialID);

            if (string.IsNullOrWhiteSpace(data.MaterialName) || string.IsNullOrWhiteSpace(data.Unit))
                throw new ValidationException(new[] { new FluentValidation.Results.ValidationFailure("MaterialName", "Material name and unit are required.") });

            material.SupplierID = data.SupplierID;
            material.MaterialName = data.MaterialName.Trim();
            material.MaterialType = data.MaterialType;
            material.Unit = data.Unit.Trim();
            material.MinStockLevel = data.MinStockLevel;
            material.ReorderQty = data.ReorderQty;
            material.UnitCost = data.UnitCost;
            material.IsActive = data.IsActive;

            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }

    public record DeleteMaterialCommand(int MaterialID) : IRequest<bool>;

    public class DeleteMaterialCommandHandler : IRequestHandler<DeleteMaterialCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IDateTimeService _dateTime;

        public DeleteMaterialCommandHandler(IUnitOfWork unitOfWork, IDateTimeService dateTime)
        {
            _unitOfWork = unitOfWork;
            _dateTime = dateTime;
        }

        public async Task<bool> Handle(DeleteMaterialCommand request, CancellationToken cancellationToken)
        {
            var material = await _unitOfWork.Materials.GetByIdAsync(request.MaterialID);
            if (material == null || material.IsDeleted)
                throw new NotFoundException(nameof(Material), request.MaterialID);

            material.IsDeleted = true;
            material.DeletedAt = _dateTime.Now;
            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }

    public record GetInventoryMovementsQuery(int LabID, int? MaterialID = null)
        : IRequest<List<InventoryMovementDto>>;

    public class GetInventoryMovementsQueryHandler : IRequestHandler<GetInventoryMovementsQuery, List<InventoryMovementDto>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetInventoryMovementsQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<List<InventoryMovementDto>> Handle(GetInventoryMovementsQuery request, CancellationToken cancellationToken)
        {
            var movements = (await _unitOfWork.Repository<InventoryMovement>()
                .FindAsync(m => m.LabID == request.LabID)).ToList();

            if (request.MaterialID.HasValue)
                movements = movements.Where(m => m.MaterialID == request.MaterialID.Value).ToList();

            var materials = (await _unitOfWork.Materials.GetByLabAsync(request.LabID))
                .ToDictionary(m => m.MaterialID, m => m.MaterialName);

            return movements
                .OrderByDescending(m => m.MovementDate)
                .Select(m => new InventoryMovementDto
                {
                    MovementID = m.MovementID,
                    MaterialName = materials.TryGetValue(m.MaterialID, out var name) ? name : string.Empty,
                    MovementType = m.MovementType.ToString(),
                    Qty = m.Qty,
                    TotalCost = m.TotalCost,
                    MovementDate = m.MovementDate,
                    Reference = m.Reference,
                    Notes = m.Notes
                }).ToList();
        }
    }

    public record GetSuppliersListQuery(int LabID) : IRequest<List<SupplierLookupDto>>;

    public class SupplierLookupDto
    {
        public int SupplierID { get; set; }
        public string SupplierName { get; set; } = string.Empty;
    }

    public class GetSuppliersListQueryHandler : IRequestHandler<GetSuppliersListQuery, List<SupplierLookupDto>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetSuppliersListQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<List<SupplierLookupDto>> Handle(GetSuppliersListQuery request, CancellationToken cancellationToken)
        {
            var suppliers = await _unitOfWork.Repository<Supplier>()
                .FindAsync(s => (s.LabID == request.LabID || s.LabID == null) && !s.IsDeleted);

            return suppliers
                .OrderBy(s => s.SupplierName)
                .Select(s => new SupplierLookupDto
                {
                    SupplierID = s.SupplierID,
                    SupplierName = s.SupplierName
                }).ToList();
        }
    }
}
