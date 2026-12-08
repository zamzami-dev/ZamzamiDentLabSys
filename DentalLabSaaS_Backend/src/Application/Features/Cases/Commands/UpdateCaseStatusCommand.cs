using Application.Common.Exceptions;
using Application.Common.Pricing;
using Application.Common.Security;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Cases.Commands
{
    public record UpdateCaseStatusCommand(int CaseID, CaseStatus Status, string? Remarks) : IRequest<bool>;

    public class UpdateCaseStatusCommandHandler : IRequestHandler<UpdateCaseStatusCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IDateTimeService _dateTime;
        private readonly INotificationService _notification;
        private readonly ITechnicianPricingService _pricing;

        public UpdateCaseStatusCommandHandler(
            IUnitOfWork unitOfWork,
            ICurrentUserService currentUser,
            IDateTimeService dateTime,
            INotificationService notification,
            ITechnicianPricingService pricing)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _dateTime = dateTime;
            _notification = notification;
            _pricing = pricing;
        }

        public async Task<bool> Handle(UpdateCaseStatusCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var caseEntity = await _unitOfWork.Cases.GetByIdAsync(request.CaseID);
            if (caseEntity == null || caseEntity.IsDeleted || caseEntity.LabID != labId)
                throw new NotFoundException(nameof(Case), request.CaseID);

            // Marking a case as delivered is a logistics action that a delivery driver can
            // perform with just the delivery permission. Any other transition is an
            // operational change and requires the general case-update permission.
            if (request.Status == CaseStatus.Delivered)
            {
                if (!await _currentUser.HasPermissionAsync("delivery.update"))
                    throw new ForbiddenAccessException();
            }
            else if (!await _currentUser.HasPermissionAsync("cases.update"))
            {
                throw new ForbiddenAccessException();
            }

            caseEntity.Status = request.Status;

            if (request.Status == CaseStatus.Delivered)
            {
                caseEntity.DeliveredDate = _dateTime.Now;
            }

            caseEntity.UpdatedAt = _dateTime.Now;

            // الأجر لا يُرحّل إلا بعد اعتماد الجودة أو التسليم.
            if (request.Status is CaseStatus.Ready or CaseStatus.Delivered)
                await _pricing.AccrueCaseWagesAsync(labId, caseEntity.CaseID);

            await _unitOfWork.SaveChangesAsync();

            // Send notification if case is ready
            if (request.Status == CaseStatus.Ready)
            {
                await _notification.SendNotificationAsync(
                    caseEntity.LabID,
                    null,
                    NotificationType.CaseReady,
                    "حالة جاهزة للتسليم",
                    $"الحالة {caseEntity.CaseNumber} جاهزة للتسليم",
                    "Case",
                    caseEntity.CaseID,
                    templateKey: "caseReady",
                    templateData: System.Text.Json.JsonSerializer.Serialize(new
                    {
                        caseNumber = caseEntity.CaseNumber
                    }));
            }

            return true;
        }
    }
}