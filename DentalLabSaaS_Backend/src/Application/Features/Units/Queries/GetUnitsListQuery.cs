using Application.DTOs;
using Domain.Entities;
using Domain.Interfaces.Repositories;
using MediatR;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Units.Queries
{
    public record GetUnitsListQuery(int LabID, bool ActiveOnly = false) : IRequest<List<UnitDto>>;

    public class GetUnitsListQueryHandler : IRequestHandler<GetUnitsListQuery, List<UnitDto>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetUnitsListQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<List<UnitDto>> Handle(GetUnitsListQuery request, CancellationToken cancellationToken)
        {
            var units = await _unitOfWork.Repository<MeasurementUnit>()
                .FindAsync(u => u.LabID == request.LabID || u.LabID == null);
            var materials = await _unitOfWork.Repository<Material>()
                .FindAsync(m => m.LabID == request.LabID && !m.IsDeleted);
            var products = await _unitOfWork.Repository<Product>()
                .FindAsync(p => p.LabID == request.LabID && !p.IsDeleted);

            var materialCounts = materials
                .Where(m => m.UnitID.HasValue)
                .GroupBy(m => m.UnitID!.Value)
                .ToDictionary(g => g.Key, g => g.Count());
            var productCounts = products
                .Where(p => p.UnitID.HasValue)
                .GroupBy(p => p.UnitID!.Value)
                .ToDictionary(g => g.Key, g => g.Count());

            return units
                .Where(u => !request.ActiveOnly || u.IsActive)
                .OrderBy(u => u.Name)
                .Select(u => new UnitDto
                {
                    UnitID = u.UnitID,
                    Name = u.Name,
                    NameAr = u.NameAr,
                    Symbol = u.Symbol,
                    IsActive = u.IsActive,
                    UsageCount = (materialCounts.TryGetValue(u.UnitID, out var mc) ? mc : 0)
                               + (productCounts.TryGetValue(u.UnitID, out var pc) ? pc : 0)
                })
                .ToList();
        }
    }
}
