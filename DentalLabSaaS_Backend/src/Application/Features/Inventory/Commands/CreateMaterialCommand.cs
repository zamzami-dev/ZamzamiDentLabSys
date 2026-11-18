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
        public string MaterialName { get; set; } = string.Empty;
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

            var material = new Material
            {
                LabID = labId,
                SupplierID = data.SupplierID,
                MaterialName = data.MaterialName,
                MaterialType = data.MaterialType,
                Unit = data.Unit,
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