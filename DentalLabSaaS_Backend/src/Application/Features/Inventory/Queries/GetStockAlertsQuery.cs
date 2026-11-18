using Application.DTOs;
using Domain.Entities;
using Domain.Interfaces.Repositories;
using MediatR;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Inventory.Queries
{
    public record GetStockAlertsQuery(int LabID) : IRequest<List<StockAlertDto>>;

    public class GetStockAlertsQueryHandler : IRequestHandler<GetStockAlertsQuery, List<StockAlertDto>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetStockAlertsQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<List<StockAlertDto>> Handle(GetStockAlertsQuery request, CancellationToken cancellationToken)
        {
            var alerts = await _unitOfWork.Repository<StockAlert>()
                .FindAsync(a => a.LabID == request.LabID && !a.IsResolved);

            return alerts.Select(a => new StockAlertDto
            {
                AlertID = a.AlertID,
                MaterialName = a.Material?.MaterialName ?? "",
                AlertType = a.AlertType.ToString(),
                CurrentQty = a.Material?.QtyOnHand ?? 0,
                MinLevel = a.Material?.MinStockLevel ?? 0,
                IsResolved = a.IsResolved,
                CreatedAt = a.CreatedAt
            }).ToList();
        }
    }
}