using Application.Common.Exceptions;
using Application.DTOs;
using Domain.Entities;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Products.Queries
{
    public record GetProductMaterialsQuery(int ProductID) : IRequest<List<ProductMaterialDto>>;

    public class GetProductMaterialsQueryHandler : IRequestHandler<GetProductMaterialsQuery, List<ProductMaterialDto>>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public GetProductMaterialsQueryHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<List<ProductMaterialDto>> Handle(GetProductMaterialsQuery request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var product = await _unitOfWork.Repository<Product>().GetByIdAsync(request.ProductID);
            if (product == null || product.IsDeleted || (product.LabID.HasValue && product.LabID != labId))
                throw new NotFoundException(nameof(Product), request.ProductID);

            var lines = await _unitOfWork.Repository<ProductMaterial>()
                .FindAsync(pm => pm.ProductID == request.ProductID);
            var materials = (await _unitOfWork.Repository<Material>()
                    .FindAsync(m => m.LabID == labId && !m.IsDeleted))
                .ToDictionary(m => m.MaterialID);

            return lines
                .OrderBy(l => l.ID)
                .Select(l =>
                {
                    materials.TryGetValue(l.MaterialID ?? 0, out var material);
                    return new ProductMaterialDto
                    {
                        ID = l.ID,
                        ProductID = l.ProductID,
                        MaterialID = l.MaterialID,
                        MaterialName = material?.MaterialName,
                        Unit = material?.Unit,
                        UnitCost = material?.UnitCost ?? 0,
                        QtyPerUnit = l.QtyPerUnit,
                        LineCost = (material?.UnitCost ?? 0) * l.QtyPerUnit,
                        Notes = l.Notes
                    };
                })
                .ToList();
        }
    }
}
