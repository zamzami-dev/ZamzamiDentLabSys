using Application.Common.Exceptions;
using Domain.Entities;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Cases.Commands
{
    public record DeleteCaseCommand(int CaseID) : IRequest<bool>;

    public class DeleteCaseCommandHandler : IRequestHandler<DeleteCaseCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IDateTimeService _dateTime;

        public DeleteCaseCommandHandler(
            IUnitOfWork unitOfWork, ICurrentUserService currentUser, IDateTimeService dateTime)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _dateTime = dateTime;
        }

        public async Task<bool> Handle(DeleteCaseCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var caseEntity = await _unitOfWork.Cases.GetByIdAsync(request.CaseID);
            if (caseEntity == null || caseEntity.LabID != labId)
                throw new NotFoundException(nameof(Case), request.CaseID);

            caseEntity.IsDeleted = true;
            caseEntity.DeletedAt = _dateTime.Now;
            caseEntity.UpdatedAt = _dateTime.Now;

            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }
}