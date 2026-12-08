using Application.DTOs;
using Domain.Interfaces.Repositories;
using MediatR;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Inventory.Queries
{
    public record GetMaterialsListQuery(int LabID, bool? LowStockOnly = null) : IRequest<List<MaterialDto>>;

    public class GetMaterialsListQueryHandler : IRequestHandler<GetMaterialsListQuery, List<MaterialDto>>
    {
        private readonly IMaterialRepository _materialRepository;

        public GetMaterialsListQueryHandler(IMaterialRepository materialRepository)
        {
            _materialRepository = materialRepository;
        }

        public async Task<List<MaterialDto>> Handle(GetMaterialsListQuery request, CancellationToken cancellationToken)
        {
            var materials = request.LowStockOnly == true
                ? await _materialRepository.GetLowStockAsync(request.LabID)
                : await _materialRepository.GetByLabAsync(request.LabID);

            return materials.Where(m => !m.IsDeleted).Select(m => new MaterialDto
            {
                MaterialID = m.MaterialID,
                SupplierID = m.SupplierID,
                UnitID = m.UnitID,
                UnitName = m.UnitEntity != null ? m.UnitEntity.Name : m.Unit,
                MaterialName = m.MaterialName,
                MaterialNameAr = m.MaterialNameAr,
                MaterialType = m.MaterialType.ToString(),
                Unit = m.Unit,
                QtyOnHand = m.QtyOnHand,
                MinStockLevel = m.MinStockLevel,
                ReorderQty = m.ReorderQty,
                UnitCost = m.UnitCost,
                StockValue = Math.Round(m.QtyOnHand * m.UnitCost, 2),
                StockStatus = m.QtyOnHand == 0 ? "OutOfStock" : m.QtyOnHand < m.MinStockLevel ? "LowStock" : "OK",
                SupplierName = m.Supplier?.SupplierName,
                IsActive = m.IsActive
            }).ToList();
        }
    }
}