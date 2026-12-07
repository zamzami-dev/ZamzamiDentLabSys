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
    /// <summary>يستبدل مسار مراحل المنتج بالقائمة المرسلة (مرتبة).</summary>
    public record SaveProductStagesCommand(int ProductID, List<SaveProductStageItem> Stages)
        : IRequest<bool>;

    public class SaveProductStagesCommandHandler
        : IRequestHandler<SaveProductStagesCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public SaveProductStagesCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<bool> Handle(SaveProductStagesCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var product = await _unitOfWork.Repository<Product>().GetByIdAsync(request.ProductID);
            if (product == null || product.IsDeleted ||
                (product.LabID.HasValue && product.LabID.Value != labId))
                throw new NotFoundException(nameof(Product), request.ProductID);

            var requested = (request.Stages ?? new List<SaveProductStageItem>())
                .GroupBy(s => s.StageTypeID)
                .Select(g => g.First())
                .ToList();

            if (requested.Any(s => s.StageTypeID <= 0))
                throw new ValidationException(new[] { "Every route row needs a workflow stage." });

            var stageIds = requested.Select(s => s.StageTypeID).ToList();
            if (stageIds.Count > 0)
            {
                var validStages = (await _unitOfWork.Repository<WorkStageType>()
                        .FindAsync(s => stageIds.Contains(s.StageTypeID) && s.LabID == labId))
                    .Select(s => s.StageTypeID)
                    .ToHashSet();
                if (stageIds.Any(id => !validStages.Contains(id)))
                    throw new ValidationException(new[] { "A workflow stage does not belong to this lab." });
            }

            var existing = (await _unitOfWork.Repository<ProductStage>()
                    .FindAsync(ps => ps.ProductID == request.ProductID))
                .ToList();
            foreach (var link in existing)
                await _unitOfWork.Repository<ProductStage>().DeleteAsync(link);

            var order = 1;
            foreach (var stage in requested.OrderBy(s => s.SortOrder))
            {
                await _unitOfWork.Repository<ProductStage>().AddAsync(new ProductStage
                {
                    ProductID = request.ProductID,
                    StageTypeID = stage.StageTypeID,
                    SortOrder = (byte)order++,
                    IsRequired = stage.IsRequired
                });
            }

            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }
}
