using Application.Common.Exceptions;
using Domain.Entities;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Clinics.Commands
{
    public record DeleteClinicCommand(int ClinicID) : IRequest<bool>;

    public class DeleteClinicCommandHandler : IRequestHandler<DeleteClinicCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IDateTimeService _dateTime;

        public DeleteClinicCommandHandler(
            IUnitOfWork unitOfWork, ICurrentUserService currentUser, IDateTimeService dateTime)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _dateTime = dateTime;
        }

        public async Task<bool> Handle(DeleteClinicCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var clinic = await _unitOfWork.Clinics.GetByIdAsync(request.ClinicID);
            if (clinic == null || clinic.IsDeleted || clinic.LabID != labId)
                throw new NotFoundException(nameof(Clinic), request.ClinicID);

            var hasCases = await _unitOfWork.Repository<Case>()
                .ExistsAsync(c => c.ClinicID == request.ClinicID && !c.IsDeleted);
            var hasInvoices = await _unitOfWork.Repository<Invoice>()
                .ExistsAsync(i => i.ClinicID == request.ClinicID && !i.IsDeleted);
            if (hasCases || hasInvoices)
                throw new ValidationException(new[]
                {
                    new FluentValidation.Results.ValidationFailure(
                        "ClinicID",
                        "Cannot delete a clinic that has cases or invoices. Deactivate it instead.")
                });

            clinic.IsDeleted = true;
            clinic.DeletedAt = _dateTime.Now;
            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }
}
