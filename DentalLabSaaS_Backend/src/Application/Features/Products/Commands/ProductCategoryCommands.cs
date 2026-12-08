using Application.Common.Exceptions;
using Application.DTOs;
using Domain.Entities;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Products.Commands
{
    public record CreateProductCategoryCommand(CreateProductCategoryCommandData Data) : IRequest<int>;

    public class CreateProductCategoryCommandHandler : IRequestHandler<CreateProductCategoryCommand, int>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public CreateProductCategoryCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<int> Handle(CreateProductCategoryCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var name = request.Data.CategoryName.Trim();

            var exists = await _unitOfWork.Repository<ProductCategory>()
                .ExistsAsync(c => c.LabID == labId && c.CategoryName.ToLower() == name.ToLower());
            if (exists)
                throw new ValidationException(new[]
                {
                    new FluentValidation.Results.ValidationFailure("CategoryName", "A category with this name already exists.")
                });

            var category = new ProductCategory
            {
                LabID = labId,
                CategoryName = name,
                CategoryNameAr = request.Data.CategoryNameAr,
                Description = request.Data.Description
            };

            await _unitOfWork.Repository<ProductCategory>().AddAsync(category);
            await _unitOfWork.SaveChangesAsync();
            return category.CategoryID;
        }
    }

    public record UpdateProductCategoryCommand(UpdateProductCategoryCommandData Data) : IRequest<bool>;

    public class UpdateProductCategoryCommandHandler : IRequestHandler<UpdateProductCategoryCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public UpdateProductCategoryCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<bool> Handle(UpdateProductCategoryCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var data = request.Data;
            var category = await _unitOfWork.Repository<ProductCategory>().GetByIdAsync(data.CategoryID);

            if (category == null || (category.LabID.HasValue && category.LabID != labId))
                throw new NotFoundException(nameof(ProductCategory), data.CategoryID);

            var name = data.CategoryName.Trim();
            var exists = await _unitOfWork.Repository<ProductCategory>()
                .ExistsAsync(c => c.CategoryID != data.CategoryID && c.LabID == labId
                                  && c.CategoryName.ToLower() == name.ToLower());
            if (exists)
                throw new ValidationException(new[]
                {
                    new FluentValidation.Results.ValidationFailure("CategoryName", "A category with this name already exists.")
                });

            category.CategoryName = name;
            category.CategoryNameAr = data.CategoryNameAr;
            category.Description = data.Description;

            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }

    public record DeleteProductCategoryCommand(int CategoryID) : IRequest<bool>;

    public class DeleteProductCategoryCommandHandler : IRequestHandler<DeleteProductCategoryCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public DeleteProductCategoryCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<bool> Handle(DeleteProductCategoryCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var category = await _unitOfWork.Repository<ProductCategory>().GetByIdAsync(request.CategoryID);

            if (category == null || (category.LabID.HasValue && category.LabID != labId))
                throw new NotFoundException(nameof(ProductCategory), request.CategoryID);

            var usedByProduct = await _unitOfWork.Repository<Product>()
                .ExistsAsync(p => p.CategoryID == request.CategoryID && !p.IsDeleted);
            if (usedByProduct)
                throw new ValidationException(new[]
                {
                    new FluentValidation.Results.ValidationFailure(
                        "CategoryID",
                        "Cannot delete a category that is linked to products.")
                });

            await _unitOfWork.Repository<ProductCategory>().DeleteAsync(category);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }
}
