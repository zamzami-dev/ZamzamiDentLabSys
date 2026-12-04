using Application.Common.Exceptions;
using Application.DTOs;
using Domain.Entities;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Products.Commands
{
    public record AddProductMaterialCommand(int ProductID, SaveProductMaterialCommandData Data) : IRequest<int>;

    public class AddProductMaterialCommandHandler : IRequestHandler<AddProductMaterialCommand, int>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public AddProductMaterialCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<int> Handle(AddProductMaterialCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            await EnsureProductAndMaterialAsync(labId, request.ProductID, request.Data.MaterialID);

            var duplicate = await _unitOfWork.Repository<ProductMaterial>()
                .ExistsAsync(pm => pm.ProductID == request.ProductID && pm.MaterialID == request.Data.MaterialID);
            if (duplicate)
                throw new ValidationException(new[]
                {
                    new FluentValidation.Results.ValidationFailure(
                        "MaterialID",
                        "This material is already part of the product bill of materials.")
                });

            var line = new ProductMaterial
            {
                ProductID = request.ProductID,
                MaterialID = request.Data.MaterialID,
                QtyPerUnit = request.Data.QtyPerUnit,
                Notes = request.Data.Notes
            };

            await _unitOfWork.Repository<ProductMaterial>().AddAsync(line);
            await _unitOfWork.SaveChangesAsync();
            return line.ID;
        }

        private async Task EnsureProductAndMaterialAsync(int labId, int productId, int materialId)
        {
            var product = await _unitOfWork.Repository<Product>().GetByIdAsync(productId);
            if (product == null || product.IsDeleted || (product.LabID.HasValue && product.LabID != labId))
                throw new NotFoundException(nameof(Product), productId);

            var material = await _unitOfWork.Repository<Material>().GetByIdAsync(materialId);
            if (material == null || material.IsDeleted || material.LabID != labId)
                throw new NotFoundException(nameof(Material), materialId);
        }
    }

    public record UpdateProductMaterialCommand(int ProductID, int LineID, SaveProductMaterialCommandData Data) : IRequest<bool>;

    public class UpdateProductMaterialCommandHandler : IRequestHandler<UpdateProductMaterialCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public UpdateProductMaterialCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<bool> Handle(UpdateProductMaterialCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var product = await _unitOfWork.Repository<Product>().GetByIdAsync(request.ProductID);
            if (product == null || product.IsDeleted || (product.LabID.HasValue && product.LabID != labId))
                throw new NotFoundException(nameof(Product), request.ProductID);

            var line = await _unitOfWork.Repository<ProductMaterial>().GetByIdAsync(request.LineID);
            if (line == null || line.ProductID != request.ProductID)
                throw new NotFoundException(nameof(ProductMaterial), request.LineID);

            var material = await _unitOfWork.Repository<Material>().GetByIdAsync(request.Data.MaterialID);
            if (material == null || material.IsDeleted || material.LabID != labId)
                throw new NotFoundException(nameof(Material), request.Data.MaterialID);

            var duplicate = await _unitOfWork.Repository<ProductMaterial>()
                .ExistsAsync(pm => pm.ID != request.LineID && pm.ProductID == request.ProductID
                                   && pm.MaterialID == request.Data.MaterialID);
            if (duplicate)
                throw new ValidationException(new[]
                {
                    new FluentValidation.Results.ValidationFailure(
                        "MaterialID",
                        "This material is already part of the product bill of materials.")
                });

            line.MaterialID = request.Data.MaterialID;
            line.QtyPerUnit = request.Data.QtyPerUnit;
            line.Notes = request.Data.Notes;

            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }

    public record DeleteProductMaterialCommand(int ProductID, int LineID) : IRequest<bool>;

    public class DeleteProductMaterialCommandHandler : IRequestHandler<DeleteProductMaterialCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public DeleteProductMaterialCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<bool> Handle(DeleteProductMaterialCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var product = await _unitOfWork.Repository<Product>().GetByIdAsync(request.ProductID);
            if (product == null || product.IsDeleted || (product.LabID.HasValue && product.LabID != labId))
                throw new NotFoundException(nameof(Product), request.ProductID);

            var line = await _unitOfWork.Repository<ProductMaterial>().GetByIdAsync(request.LineID);
            if (line == null || line.ProductID != request.ProductID)
                throw new NotFoundException(nameof(ProductMaterial), request.LineID);

            await _unitOfWork.Repository<ProductMaterial>().DeleteAsync(line);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }
}
