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

namespace Application.Features.Suppliers.Queries
{
    public record GetSuppliersListQuery(int LabID, string? SearchTerm = null, bool ActiveOnly = false)
        : IRequest<List<SupplierDto>>;

    public class GetSuppliersListQueryHandler : IRequestHandler<GetSuppliersListQuery, List<SupplierDto>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetSuppliersListQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<List<SupplierDto>> Handle(GetSuppliersListQuery request, CancellationToken cancellationToken)
        {
            var suppliers = await _unitOfWork.Repository<Supplier>()
                .FindAsync(s => (s.LabID == request.LabID || s.LabID == null) && !s.IsDeleted);
            var materials = await _unitOfWork.Repository<Material>()
                .FindAsync(m => m.LabID == request.LabID && !m.IsDeleted);
            var purchases = await _unitOfWork.Repository<Purchase>()
                .FindAsync(p => p.LabID == request.LabID);

            var materialCounts = materials
                .Where(m => m.SupplierID.HasValue)
                .GroupBy(m => m.SupplierID!.Value)
                .ToDictionary(g => g.Key, g => g.Count());
            var balances = purchases
                .GroupBy(p => p.SupplierID)
                .ToDictionary(g => g.Key, g => g.Sum(p => p.TotalAmount - p.AmountPaid));

            var query = suppliers.AsQueryable();
            if (request.ActiveOnly)
                query = query.Where(s => s.IsActive);
            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                var term = request.SearchTerm.Trim().ToLower();
                query = query.Where(s => s.SupplierName.ToLower().Contains(term)
                    || (s.SupplierNameAr != null && s.SupplierNameAr.ToLower().Contains(term))
                    || (s.ContactPerson != null && s.ContactPerson.ToLower().Contains(term))
                    || (s.Phone != null && s.Phone.Contains(term))
                    || (s.Email != null && s.Email.ToLower().Contains(term)));
            }

            return query
                .AsEnumerable()
                .OrderBy(s => s.SupplierName)
                .Select(s => new SupplierDto
                {
                    SupplierID = s.SupplierID,
                    SupplierName = s.SupplierName,
                    SupplierNameAr = s.SupplierNameAr,
                    ContactPerson = s.ContactPerson,
                    Phone = s.Phone,
                    Email = s.Email,
                    Address = s.Address,
                    IsActive = s.IsActive,
                    MaterialCount = materialCounts.TryGetValue(s.SupplierID, out var count) ? count : 0,
                    Balance = balances.TryGetValue(s.SupplierID, out var balance) ? balance : 0
                })
                .ToList();
        }
    }

    public record GetSupplierByIdQuery(int SupplierID) : IRequest<SupplierDto>;

    public class GetSupplierByIdQueryHandler : IRequestHandler<GetSupplierByIdQuery, SupplierDto>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public GetSupplierByIdQueryHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<SupplierDto> Handle(GetSupplierByIdQuery request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var supplier = await _unitOfWork.Repository<Supplier>().GetByIdAsync(request.SupplierID);

            if (supplier == null || supplier.IsDeleted || (supplier.LabID.HasValue && supplier.LabID != labId))
                throw new NotFoundException(nameof(Supplier), request.SupplierID);

            var materials = await _unitOfWork.Repository<Material>()
                .FindAsync(m => m.SupplierID == request.SupplierID && !m.IsDeleted);
            var purchases = await _unitOfWork.Repository<Purchase>()
                .FindAsync(p => p.SupplierID == request.SupplierID);

            return new SupplierDto
            {
                SupplierID = supplier.SupplierID,
                SupplierName = supplier.SupplierName,
                SupplierNameAr = supplier.SupplierNameAr,
                ContactPerson = supplier.ContactPerson,
                Phone = supplier.Phone,
                Email = supplier.Email,
                Address = supplier.Address,
                IsActive = supplier.IsActive,
                MaterialCount = materials.Count(),
                Balance = purchases.Sum(p => p.TotalAmount - p.AmountPaid)
            };
        }
    }
}
