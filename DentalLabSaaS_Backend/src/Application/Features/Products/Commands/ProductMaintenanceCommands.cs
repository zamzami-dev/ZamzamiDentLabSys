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

namespace Application.Features.Products.Commands
{
    public record UpdateProductCommand(UpdateProductCommandData Data) : IRequest<bool>;

    public class UpdateProductCommandData
    {
        public int ProductID { get; set; }
        public int? CategoryID { get; set; }
        public int? UnitID { get; set; }
        public string ProductCode { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public string? ProductNameAr { get; set; }
        public string? Material { get; set; }
        public decimal BasePrice { get; set; }
        public byte TurnaroundDays { get; set; } = 3;
        public bool RequiresShade { get; set; } = true;
        public bool IsActive { get; set; } = true;
    }

    public class UpdateProductCommandHandler : IRequestHandler<UpdateProductCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public UpdateProductCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<bool> Handle(UpdateProductCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var data = request.Data;
            var product = await _unitOfWork.Repository<Product>().GetByIdAsync(data.ProductID);
            if (product == null || product.IsDeleted ||
                (product.LabID.HasValue && product.LabID != labId))
                throw new NotFoundException(nameof(Product), data.ProductID);

            if (string.IsNullOrWhiteSpace(data.ProductName) || string.IsNullOrWhiteSpace(data.ProductCode))
                throw new ValidationException(new[] { new FluentValidation.Results.ValidationFailure("ProductName", "Product code and name are required.") });

            product.CategoryID = data.CategoryID;
            product.UnitID = data.UnitID;
            product.ProductCode = data.ProductCode.Trim();
            product.ProductName = data.ProductName.Trim();
            product.ProductNameAr = data.ProductNameAr;
            product.Material = data.Material;
            product.BasePrice = data.BasePrice;
            product.TurnaroundDays = data.TurnaroundDays;
            product.RequiresShade = data.RequiresShade;
            product.IsActive = data.IsActive;

            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }

    public record DeleteProductCommand(int ProductID) : IRequest<bool>;

    public class DeleteProductCommandHandler : IRequestHandler<DeleteProductCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IDateTimeService _dateTime;
        private readonly ICurrentUserService _currentUser;

        public DeleteProductCommandHandler(
            IUnitOfWork unitOfWork, IDateTimeService dateTime, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _dateTime = dateTime;
            _currentUser = currentUser;
        }

        public async Task<bool> Handle(DeleteProductCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var product = await _unitOfWork.Repository<Product>().GetByIdAsync(request.ProductID);
            if (product == null || product.IsDeleted ||
                (product.LabID.HasValue && product.LabID != labId))
                throw new NotFoundException(nameof(Product), request.ProductID);

            var inUse = await _unitOfWork.Repository<CaseItem>()
                .ExistsAsync(i => i.ProductID == request.ProductID);
            if (inUse)
                throw new ValidationException(new[] { new FluentValidation.Results.ValidationFailure("ProductID", "Cannot delete a product used by existing cases.") });

            product.IsDeleted = true;
            product.DeletedAt = _dateTime.Now;
            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }

    public record GetProductCategoriesQuery(int LabID) : IRequest<List<ProductCategoryDto>>;

    public class GetProductCategoriesQueryHandler : IRequestHandler<GetProductCategoriesQuery, List<ProductCategoryDto>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetProductCategoriesQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<List<ProductCategoryDto>> Handle(GetProductCategoriesQuery request, CancellationToken cancellationToken)
        {
            var categories = await _unitOfWork.Repository<ProductCategory>()
                .FindAsync(c => c.LabID == request.LabID || c.LabID == null);
            var products = await _unitOfWork.Repository<Product>()
                .FindAsync(p => (p.LabID == request.LabID || p.LabID == null) && !p.IsDeleted);

            return categories.Select(c => new ProductCategoryDto
            {
                CategoryID = c.CategoryID,
                CategoryName = c.CategoryName,
                CategoryNameAr = c.CategoryNameAr,
                Description = c.Description,
                ProductCount = products.Count(p => p.CategoryID == c.CategoryID)
            }).OrderBy(c => c.CategoryName).ToList();
        }
    }
}
