using Application.DTOs;
using Domain.Entities;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Products.Commands
{
    public record CreateProductCommand(CreateProductCommandData Data) : IRequest<int>;

    public class CreateProductCommandData
    {
        public int? CategoryID { get; set; }
        public int? UnitID { get; set; }
        public string ProductCode { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public string? ProductNameAr { get; set; }
        public string? Material { get; set; }
        public decimal BasePrice { get; set; } = 0;
        public byte TurnaroundDays { get; set; } = 3;
        public bool RequiresShade { get; set; } = true;
    }

    public class CreateProductCommandHandler : IRequestHandler<CreateProductCommand, int>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public CreateProductCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<int> Handle(CreateProductCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new Application.Common.Exceptions.ForbiddenAccessException();
            var data = request.Data;

            var product = new Product
            {
                LabID = labId,
                CategoryID = data.CategoryID,
                UnitID = data.UnitID,
                ProductCode = data.ProductCode,
                ProductName = data.ProductName,
                ProductNameAr = data.ProductNameAr,
                Material = data.Material,
                BasePrice = data.BasePrice,
                TurnaroundDays = data.TurnaroundDays,
                RequiresShade = data.RequiresShade
            };

            await _unitOfWork.Repository<Product>().AddAsync(product);
            await _unitOfWork.SaveChangesAsync();

            return product.ProductID;
        }
    }
}