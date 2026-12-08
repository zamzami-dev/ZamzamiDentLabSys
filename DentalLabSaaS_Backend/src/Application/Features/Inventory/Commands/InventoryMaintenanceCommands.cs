using Application.Common.Exceptions;
using Application.DTOs;
using Application.Features.Cases.Queries;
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
        public int? UnitID { get; set; }
        public string MaterialName { get; set; } = string.Empty;
        public string? MaterialNameAr { get; set; }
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
        private readonly ICurrentUserService _currentUser;

        public UpdateMaterialCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<bool> Handle(UpdateMaterialCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var data = request.Data;
            var material = await _unitOfWork.Materials.GetByIdAsync(data.MaterialID);
            if (material == null || material.IsDeleted || material.LabID != labId)
                throw new NotFoundException(nameof(Material), data.MaterialID);

            var unitName = data.Unit?.Trim() ?? string.Empty;
            if (data.UnitID.HasValue)
            {
                var unit = await _unitOfWork.Repository<MeasurementUnit>().GetByIdAsync(data.UnitID.Value);
                if (unit == null || (unit.LabID.HasValue && unit.LabID != material.LabID))
                    throw new NotFoundException(nameof(MeasurementUnit), data.UnitID.Value);
                unitName = unit.Name;
            }

            if (string.IsNullOrWhiteSpace(data.MaterialName) || string.IsNullOrWhiteSpace(unitName))
                throw new ValidationException(new[] { new FluentValidation.Results.ValidationFailure("MaterialName", "Material name and unit are required.") });

            material.SupplierID = data.SupplierID;
            material.UnitID = data.UnitID;
            material.MaterialName = data.MaterialName.Trim();
            material.MaterialNameAr = data.MaterialNameAr;
            material.MaterialType = data.MaterialType;
            material.Unit = unitName;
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
        private readonly ICurrentUserService _currentUser;

        public DeleteMaterialCommandHandler(
            IUnitOfWork unitOfWork, IDateTimeService dateTime, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _dateTime = dateTime;
            _currentUser = currentUser;
        }

        public async Task<bool> Handle(DeleteMaterialCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var material = await _unitOfWork.Materials.GetByIdAsync(request.MaterialID);
            if (material == null || material.IsDeleted || material.LabID != labId)
                throw new NotFoundException(nameof(Material), request.MaterialID);

            material.IsDeleted = true;
            material.DeletedAt = _dateTime.Now;
            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }

    public record GetInventoryMovementsQuery(
        int LabID,
        int? MaterialID = null,
        MovementType? MovementType = null,
        DateTime? From = null,
        DateTime? To = null,
        string? SearchTerm = null,
        int Page = 1,
        int PageSize = 50)
        : IRequest<PaginatedList<InventoryMovementDto>>;

    public class GetInventoryMovementsQueryHandler : IRequestHandler<GetInventoryMovementsQuery, PaginatedList<InventoryMovementDto>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetInventoryMovementsQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<PaginatedList<InventoryMovementDto>> Handle(GetInventoryMovementsQuery request, CancellationToken cancellationToken)
        {
            var movements = (await _unitOfWork.Repository<InventoryMovement>()
                .FindAsync(m => m.LabID == request.LabID)).AsQueryable();

            if (request.MaterialID.HasValue)
                movements = movements.Where(m => m.MaterialID == request.MaterialID.Value);
            if (request.MovementType.HasValue)
                movements = movements.Where(m => m.MovementType == request.MovementType.Value);
            if (request.From.HasValue)
                movements = movements.Where(m => m.MovementDate >= request.From.Value.Date);
            if (request.To.HasValue)
                movements = movements.Where(m => m.MovementDate < request.To.Value.Date.AddDays(1));

            var materials = (await _unitOfWork.Materials.GetByLabAsync(request.LabID))
                .ToDictionary(m => m.MaterialID, m => m.MaterialName);

            var items = movements
                .AsEnumerable()
                .OrderByDescending(m => m.MovementDate)
                .Select(m => new InventoryMovementDto
                {
                    MovementID = m.MovementID,
                    MaterialID = m.MaterialID,
                    MaterialName = materials.TryGetValue(m.MaterialID, out var name) ? name : string.Empty,
                    MovementType = m.MovementType.ToString(),
                    Qty = m.Qty,
                    UnitCost = m.UnitCost,
                    TotalCost = m.TotalCost,
                    MovementDate = m.MovementDate,
                    CaseID = m.CaseID,
                    PurchaseID = m.PurchaseID,
                    Reference = m.Reference,
                    Notes = m.Notes,
                    SourceType = m.PurchaseID.HasValue ? "Purchase" : m.CaseID.HasValue ? "Case" : "Manual"
                })
                .ToList();

            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                var term = request.SearchTerm.Trim().ToLower();
                items = items.Where(m =>
                    m.MaterialName.ToLower().Contains(term)
                    || (m.Reference != null && m.Reference.ToLower().Contains(term))
                    || (m.Notes != null && m.Notes.ToLower().Contains(term))).ToList();
            }

            var page = Math.Max(1, request.Page);
            var pageSize = Math.Clamp(request.PageSize, 1, 200);
            var total = items.Count;
            var paged = items.Skip((page - 1) * pageSize).Take(pageSize).ToList();

            return new PaginatedList<InventoryMovementDto>(paged, total, page, pageSize);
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
