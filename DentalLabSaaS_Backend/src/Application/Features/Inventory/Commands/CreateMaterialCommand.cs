using Application.DTOs;
using Domain.Entities;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Inventory.Commands
{
    public record CreateMaterialCommand(CreateMaterialCommandData Data) : IRequest<int>;

    public class CreateMaterialCommandData
    {
        public int? SupplierID { get; set; }
        public int? UnitID { get; set; }
        public string MaterialName { get; set; } = string.Empty;
        public string? MaterialNameAr { get; set; }
        public Domain.Enums.MaterialType MaterialType { get; set; } = Domain.Enums.MaterialType.Other;
        public string Unit { get; set; } = string.Empty;
        public decimal MinStockLevel { get; set; } = 0;
        public decimal ReorderQty { get; set; } = 0;
        public decimal UnitCost { get; set; } = 0;
    }

    public class CreateMaterialCommandHandler : IRequestHandler<CreateMaterialCommand, int>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public CreateMaterialCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<int> Handle(CreateMaterialCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new Application.Common.Exceptions.ForbiddenAccessException();
            var data = request.Data;

            var unitName = data.Unit?.Trim() ?? string.Empty;
            if (data.UnitID.HasValue)
            {
                var unit = await _unitOfWork.Repository<MeasurementUnit>().GetByIdAsync(data.UnitID.Value);
                if (unit == null || (unit.LabID.HasValue && unit.LabID != labId))
                    throw new Application.Common.Exceptions.NotFoundException(nameof(MeasurementUnit), data.UnitID.Value);
                unitName = unit.Name;
            }

            var material = new Material
            {
                LabID = labId,
                SupplierID = data.SupplierID,
                UnitID = data.UnitID,
                MaterialName = data.MaterialName,
                MaterialNameAr = data.MaterialNameAr,
                MaterialType = data.MaterialType,
                Unit = unitName,
                MinStockLevel = data.MinStockLevel,
                ReorderQty = data.ReorderQty,
                UnitCost = data.UnitCost
            };

            await _unitOfWork.Materials.AddAsync(material);
            await _unitOfWork.SaveChangesAsync();

            return material.MaterialID;
        }
    }
}