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
    public record GetProductStagesQuery(int ProductID) : IRequest<List<ProductStageDto>>;

    public class GetProductStagesQueryHandler
        : IRequestHandler<GetProductStagesQuery, List<ProductStageDto>>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public GetProductStagesQueryHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<List<ProductStageDto>> Handle(
            GetProductStagesQuery request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var product = await _unitOfWork.Repository<Product>().GetByIdAsync(request.ProductID);
            if (product == null || product.IsDeleted ||
                (product.LabID.HasValue && product.LabID.Value != labId))
                throw new NotFoundException(nameof(Product), request.ProductID);

            var links = (await _unitOfWork.Repository<ProductStage>()
                    .FindAsync(ps => ps.ProductID == request.ProductID))
                .OrderBy(ps => ps.SortOrder)
                .ToList();

            var stageIds = links.Select(l => l.StageTypeID).Distinct().ToList();
            var stages = stageIds.Count == 0
                ? new Dictionary<int, WorkStageType>()
                : (await _unitOfWork.Repository<WorkStageType>()
                    .FindAsync(s => stageIds.Contains(s.StageTypeID)))
                    .ToDictionary(s => s.StageTypeID);

            return links.Select(l => new ProductStageDto
            {
                ProductStageID = l.ProductStageID,
                StageTypeID = l.StageTypeID,
                StageName = stages.TryGetValue(l.StageTypeID, out var stage) ? stage.StageName : string.Empty,
                SortOrder = l.SortOrder,
                IsRequired = l.IsRequired
            }).ToList();
        }
    }
}
