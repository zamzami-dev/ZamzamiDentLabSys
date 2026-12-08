using Application.Common.Exceptions;
using Application.DTOs;
using Domain.Entities;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Units.Commands
{
    public record CreateUnitCommand(CreateUnitCommandData Data) : IRequest<int>;

    public class CreateUnitCommandHandler : IRequestHandler<CreateUnitCommand, int>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public CreateUnitCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<int> Handle(CreateUnitCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var name = request.Data.Name.Trim();

            var exists = await _unitOfWork.Repository<MeasurementUnit>()
                .ExistsAsync(u => u.LabID == labId && u.Name.ToLower() == name.ToLower());
            if (exists)
                throw new ValidationException(new[]
                {
                    new FluentValidation.Results.ValidationFailure("Name", "A unit with this name already exists.")
                });

            var unit = new MeasurementUnit
            {
                LabID = labId,
                Name = name,
                NameAr = request.Data.NameAr,
                Symbol = request.Data.Symbol?.Trim() ?? string.Empty,
                IsActive = request.Data.IsActive
            };

            await _unitOfWork.Repository<MeasurementUnit>().AddAsync(unit);
            await _unitOfWork.SaveChangesAsync();
            return unit.UnitID;
        }
    }

    public record UpdateUnitCommand(UpdateUnitCommandData Data) : IRequest<bool>;

    public class UpdateUnitCommandHandler : IRequestHandler<UpdateUnitCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public UpdateUnitCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<bool> Handle(UpdateUnitCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var data = request.Data;
            var unit = await _unitOfWork.Repository<MeasurementUnit>().GetByIdAsync(data.UnitID);

            if (unit == null || (unit.LabID.HasValue && unit.LabID != labId))
                throw new NotFoundException(nameof(MeasurementUnit), data.UnitID);

            var name = data.Name.Trim();
            var exists = await _unitOfWork.Repository<MeasurementUnit>()
                .ExistsAsync(u => u.UnitID != data.UnitID && u.LabID == labId && u.Name.ToLower() == name.ToLower());
            if (exists)
                throw new ValidationException(new[]
                {
                    new FluentValidation.Results.ValidationFailure("Name", "A unit with this name already exists.")
                });

            unit.Name = name;
            unit.NameAr = data.NameAr;
            unit.Symbol = data.Symbol?.Trim() ?? string.Empty;
            unit.IsActive = data.IsActive;

            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }

    public record DeleteUnitCommand(int UnitID) : IRequest<bool>;

    public class DeleteUnitCommandHandler : IRequestHandler<DeleteUnitCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public DeleteUnitCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<bool> Handle(DeleteUnitCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var unit = await _unitOfWork.Repository<MeasurementUnit>().GetByIdAsync(request.UnitID);

            if (unit == null || (unit.LabID.HasValue && unit.LabID != labId))
                throw new NotFoundException(nameof(MeasurementUnit), request.UnitID);

            var usedByMaterial = await _unitOfWork.Repository<Material>()
                .ExistsAsync(m => m.UnitID == request.UnitID && !m.IsDeleted);
            var usedByProduct = await _unitOfWork.Repository<Product>()
                .ExistsAsync(p => p.UnitID == request.UnitID && !p.IsDeleted);

            // A unit that is referenced by materials or products must stay in the
            // database so historical rows keep a valid foreign key. Deactivate it
            // instead of deleting it (plan §5.1).
            if (usedByMaterial || usedByProduct)
            {
                if (!unit.IsActive)
                    return true;

                unit.IsActive = false;
                await _unitOfWork.SaveChangesAsync();
                return true;
            }

            await _unitOfWork.Repository<MeasurementUnit>().DeleteAsync(unit);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }
}
