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
        private readonly IDateTimeService _dateTime;

        public DeleteCaseCommandHandler(IUnitOfWork unitOfWork, IDateTimeService dateTime)
        {
            _unitOfWork = unitOfWork;
            _dateTime = dateTime;
        }

        public async Task<bool> Handle(DeleteCaseCommand request, CancellationToken cancellationToken)
        {
            var caseEntity = await _unitOfWork.Cases.GetByIdAsync(request.CaseID);
            if (caseEntity == null)
                throw new NotFoundException(nameof(Case), request.CaseID);

            caseEntity.IsDeleted = true;
            caseEntity.DeletedAt = _dateTime.Now;
            caseEntity.UpdatedAt = _dateTime.Now;

            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }
}