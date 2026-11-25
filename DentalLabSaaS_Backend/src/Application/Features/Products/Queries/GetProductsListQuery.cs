using Application.DTOs;
using Domain.Entities;
using Domain.Interfaces.Repositories;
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

        public GetProductsListQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<List<ProductDto>> Handle(GetProductsListQuery request, CancellationToken cancellationToken)
        {
            var products = await _unitOfWork.Repository<Product>().FindAsync(p => p.LabID == request.LabID && !p.IsDeleted);
            var categories = (await _unitOfWork.Repository<ProductCategory>()
                    .FindAsync(c => c.LabID == request.LabID || c.LabID == null))
                .GroupBy(c => c.CategoryID)
                .ToDictionary(g => g.Key, g => g.First().CategoryName);
            var query = products.AsQueryable();

            if (request.CategoryID.HasValue)
                query = query.Where(p => p.CategoryID == request.CategoryID.Value);

            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
                query = query.Where(p => p.ProductName.Contains(request.SearchTerm) || p.ProductCode.Contains(request.SearchTerm));

            return query.AsEnumerable().Select(p => new ProductDto
            {
                ProductID = p.ProductID,
                ProductCode = p.ProductCode,
                ProductName = p.ProductName,
                CategoryID = p.CategoryID,
                CategoryName = p.CategoryID.HasValue && categories.TryGetValue(p.CategoryID.Value, out var categoryName)
                    ? categoryName
                    : (p.Category != null ? p.Category.CategoryName : null),
                Material = p.Material,
                BasePrice = p.BasePrice,
                TurnaroundDays = p.TurnaroundDays,
                RequiresShade = p.RequiresShade,
                IsActive = p.IsActive
            }).ToList();
        }
    }
}