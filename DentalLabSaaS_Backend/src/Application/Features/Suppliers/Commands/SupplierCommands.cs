using Application.Common.Exceptions;
using Application.DTOs;
using Domain.Entities;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Suppliers.Commands
{
    public record CreateSupplierCommand(CreateSupplierCommandData Data) : IRequest<int>;

    public class CreateSupplierCommandHandler : IRequestHandler<CreateSupplierCommand, int>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public CreateSupplierCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<int> Handle(CreateSupplierCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var name = request.Data.SupplierName.Trim();

            var exists = await _unitOfWork.Repository<Supplier>()
                .ExistsAsync(s => s.LabID == labId && !s.IsDeleted && s.SupplierName.ToLower() == name.ToLower());
            if (exists)
                throw new ValidationException(new[]
                {
                    new FluentValidation.Results.ValidationFailure("SupplierName", "A supplier with this name already exists.")
                });

            var supplier = new Supplier
            {
                LabID = labId,
                SupplierName = name,
                SupplierNameAr = request.Data.SupplierNameAr,
                ContactPerson = request.Data.ContactPerson,
                Phone = request.Data.Phone,
                Email = request.Data.Email,
                Address = request.Data.Address,
                IsActive = request.Data.IsActive
            };

            await _unitOfWork.Repository<Supplier>().AddAsync(supplier);
            await _unitOfWork.SaveChangesAsync();
            return supplier.SupplierID;
        }
    }

    public record UpdateSupplierCommand(UpdateSupplierCommandData Data) : IRequest<bool>;

    public class UpdateSupplierCommandHandler : IRequestHandler<UpdateSupplierCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public UpdateSupplierCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<bool> Handle(UpdateSupplierCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var data = request.Data;
            var supplier = await _unitOfWork.Repository<Supplier>().GetByIdAsync(data.SupplierID);

            if (supplier == null || supplier.IsDeleted || (supplier.LabID.HasValue && supplier.LabID != labId))
                throw new NotFoundException(nameof(Supplier), data.SupplierID);

            var name = data.SupplierName.Trim();
            var exists = await _unitOfWork.Repository<Supplier>()
                .ExistsAsync(s => s.SupplierID != data.SupplierID && s.LabID == labId && !s.IsDeleted
                                  && s.SupplierName.ToLower() == name.ToLower());
            if (exists)
                throw new ValidationException(new[]
                {
                    new FluentValidation.Results.ValidationFailure("SupplierName", "A supplier with this name already exists.")
                });

            supplier.SupplierName = name;
            supplier.SupplierNameAr = data.SupplierNameAr;
            supplier.ContactPerson = data.ContactPerson;
            supplier.Phone = data.Phone;
            supplier.Email = data.Email;
            supplier.Address = data.Address;
            supplier.IsActive = data.IsActive;

            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }

    public record DeleteSupplierCommand(int SupplierID) : IRequest<bool>;

    public class DeleteSupplierCommandHandler : IRequestHandler<DeleteSupplierCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IDateTimeService _dateTime;

        public DeleteSupplierCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser, IDateTimeService dateTime)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _dateTime = dateTime;
        }

        public async Task<bool> Handle(DeleteSupplierCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var supplier = await _unitOfWork.Repository<Supplier>().GetByIdAsync(request.SupplierID);

            if (supplier == null || supplier.IsDeleted || (supplier.LabID.HasValue && supplier.LabID != labId))
                throw new NotFoundException(nameof(Supplier), request.SupplierID);

            // Suppliers referenced by purchases are deactivated rather than removed so
            // historical documents keep their supplier reference.
            var hasPurchases = await _unitOfWork.Repository<Purchase>()
                .ExistsAsync(p => p.SupplierID == request.SupplierID);
            if (hasPurchases)
            {
                supplier.IsActive = false;
            }
            else
            {
                supplier.IsDeleted = true;
                supplier.DeletedAt = _dateTime.Now;
            }

            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }
}
