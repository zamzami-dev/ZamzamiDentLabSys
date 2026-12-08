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
    public record GetProductsListQuery(int LabID, string? SearchTerm = null, int? CategoryID = null) : IRequest<List<ProductDto>>;

    public class GetProductsListQueryHandler : IRequestHandler<GetProductsListQuery, List<ProductDto>>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public GetProductsListQueryHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<List<ProductDto>> Handle(GetProductsListQuery request, CancellationToken cancellationToken)
        {
            var products = await _unitOfWork.Repository<Product>().FindAsync(p => p.LabID == request.LabID && !p.IsDeleted);
            var categories = (await _unitOfWork.Repository<ProductCategory>()
                    .FindAsync(c => c.LabID == request.LabID || c.LabID == null))
                .GroupBy(c => c.CategoryID)
                .ToDictionary(g => g.Key, g => g.First().CategoryName);
            var units = (await _unitOfWork.Repository<MeasurementUnit>()
                    .FindAsync(u => u.LabID == request.LabID || u.LabID == null))
                .GroupBy(u => u.UnitID)
                .ToDictionary(g => g.Key, g => g.First());
            var query = products.AsQueryable();

            if (request.CategoryID.HasValue)
                query = query.Where(p => p.CategoryID == request.CategoryID.Value);

            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
                query = query.Where(p => p.ProductName.Contains(request.SearchTerm)
                    || (p.ProductNameAr != null && p.ProductNameAr.Contains(request.SearchTerm))
                    || p.ProductCode.Contains(request.SearchTerm));

            var filtered = query.ToList();
            var productIds = filtered.Select(p => p.ProductID).ToHashSet();
            var bomLines = await _unitOfWork.Repository<ProductMaterial>()
                .FindAsync(pm => productIds.Contains(pm.ProductID));
            var materials = (await _unitOfWork.Repository<Material>()
                    .FindAsync(m => m.LabID == request.LabID && !m.IsDeleted))
                .ToDictionary(m => m.MaterialID);
            var materialCosts = bomLines
                .GroupBy(pm => pm.ProductID)
                .ToDictionary(
                    g => g.Key,
                    g => g.Sum(pm => pm.QtyPerUnit * (materials.TryGetValue(pm.MaterialID ?? 0, out var material) ? material.UnitCost : 0)));

            // Prices and material costs are hidden from roles that only need the catalogue.
            var canSeePrices = await _currentUser.HasPermissionAsync("pricing.view");

            return filtered.Select(p => new ProductDto
            {
                ProductID = p.ProductID,
                ProductCode = p.ProductCode,
                ProductName = p.ProductName,
                ProductNameAr = p.ProductNameAr,
                CategoryID = p.CategoryID,
                CategoryName = p.CategoryID.HasValue && categories.TryGetValue(p.CategoryID.Value, out var categoryName)
                    ? categoryName
                    : (p.Category != null ? p.Category.CategoryName : null),
                UnitID = p.UnitID,
                UnitName = p.UnitID.HasValue && units.TryGetValue(p.UnitID.Value, out var unit) ? unit.Name : null,
                Material = p.Material,
                BasePrice = canSeePrices ? p.BasePrice : 0,
                TurnaroundDays = p.TurnaroundDays,
                RequiresShade = p.RequiresShade,
                IsActive = p.IsActive,
                MaterialCost = canSeePrices
                    ? (materialCosts.TryGetValue(p.ProductID, out var cost) ? cost : 0)
                    : 0
            }).ToList();
        }
    }
}
