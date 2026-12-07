using Application.Common.Exceptions;
using Application.DTOs;
using Domain.Entities;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Labs
{
    public record GetCurrentLabQuery : IRequest<LabSettingsDto>;

    public class GetCurrentLabQueryHandler : IRequestHandler<GetCurrentLabQuery, LabSettingsDto>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public GetCurrentLabQueryHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<LabSettingsDto> Handle(GetCurrentLabQuery request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var lab = await _unitOfWork.Labs.GetByIdAsync(labId);
            if (lab == null || lab.IsDeleted)
                throw new NotFoundException(nameof(Lab), labId);

            return new LabSettingsDto
            {
                LabID = lab.LabID,
                LabCode = lab.LabCode,
                LabName = lab.LabName,
                OwnerName = lab.OwnerName,
                Phone = lab.Phone,
                Email = lab.Email,
                Address = lab.Address,
                Country = lab.Country,
                City = lab.City,
                Currency = lab.Currency,
                LogoURL = lab.LogoURL,
                PrintHeaderText = lab.PrintHeaderText,
                PrintFooterText = lab.PrintFooterText,
                PrintShowLogo = lab.PrintShowLogo,
                PrintShowLabName = lab.PrintShowLabName,
                PrintShowAddress = lab.PrintShowAddress,
                PrintShowPhone = lab.PrintShowPhone,
                PrintShowEmail = lab.PrintShowEmail,
                PrintShowDate = lab.PrintShowDate,
                PrintShowUserName = lab.PrintShowUserName,
                PrintShowPageNumbers = lab.PrintShowPageNumbers,
                PrintPaperSize = lab.PrintPaperSize,
                PrintOrientation = lab.PrintOrientation,
                SubscriptionPlan = lab.SubscriptionPlan.ToString(),
                SubscriptionExpiry = lab.SubscriptionExpiry,
                IsActive = lab.IsActive
            };
        }
    }

    public record UpdateCurrentLabCommand(UpdateLabSettingsCommand Data) : IRequest<bool>;

    public class UpdateCurrentLabCommandHandler : IRequestHandler<UpdateCurrentLabCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IDateTimeService _dateTime;

        public UpdateCurrentLabCommandHandler(
            IUnitOfWork unitOfWork,
            ICurrentUserService currentUser,
            IDateTimeService dateTime)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _dateTime = dateTime;
        }

        public async Task<bool> Handle(UpdateCurrentLabCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var lab = await _unitOfWork.Labs.GetByIdAsync(labId);
            if (lab == null || lab.IsDeleted)
                throw new NotFoundException(nameof(Lab), labId);

            if (string.IsNullOrWhiteSpace(request.Data.LabName) || string.IsNullOrWhiteSpace(request.Data.OwnerName))
                throw new ValidationException(new[] { new FluentValidation.Results.ValidationFailure("LabName", "Lab name and owner name are required.") });

            lab.LabName = request.Data.LabName.Trim();
            lab.OwnerName = request.Data.OwnerName.Trim();
            lab.Phone = request.Data.Phone;
            lab.Email = request.Data.Email;
            lab.Address = request.Data.Address;
            lab.Country = request.Data.Country;
            lab.City = request.Data.City;
            if (!string.IsNullOrWhiteSpace(request.Data.Currency))
                lab.Currency = request.Data.Currency.Trim().ToUpperInvariant();
            lab.PrintHeaderText = string.IsNullOrWhiteSpace(request.Data.PrintHeaderText) ? null : request.Data.PrintHeaderText.Trim();
            lab.PrintFooterText = string.IsNullOrWhiteSpace(request.Data.PrintFooterText) ? null : request.Data.PrintFooterText.Trim();
            lab.PrintShowLogo = request.Data.PrintShowLogo;
            lab.PrintShowLabName = request.Data.PrintShowLabName;
            lab.PrintShowAddress = request.Data.PrintShowAddress;
            lab.PrintShowPhone = request.Data.PrintShowPhone;
            lab.PrintShowEmail = request.Data.PrintShowEmail;
            lab.PrintShowDate = request.Data.PrintShowDate;
            lab.PrintShowUserName = request.Data.PrintShowUserName;
            lab.PrintShowPageNumbers = request.Data.PrintShowPageNumbers;
            lab.PrintPaperSize = string.IsNullOrWhiteSpace(request.Data.PrintPaperSize) ? "A4" : request.Data.PrintPaperSize.Trim();
            lab.PrintOrientation = string.IsNullOrWhiteSpace(request.Data.PrintOrientation) ? "Portrait" : request.Data.PrintOrientation.Trim();
            lab.UpdatedAt = _dateTime.Now;

            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }

    public record UpdateCurrentLabLogoCommand(string? LogoUrl) : IRequest<bool>;

    public class UpdateCurrentLabLogoCommandHandler : IRequestHandler<UpdateCurrentLabLogoCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IDateTimeService _dateTime;

        public UpdateCurrentLabLogoCommandHandler(
            IUnitOfWork unitOfWork,
            ICurrentUserService currentUser,
            IDateTimeService dateTime)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _dateTime = dateTime;
        }

        public async Task<bool> Handle(UpdateCurrentLabLogoCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var lab = await _unitOfWork.Labs.GetByIdAsync(labId);
            if (lab == null || lab.IsDeleted)
                throw new NotFoundException(nameof(Lab), labId);

            lab.LogoURL = string.IsNullOrWhiteSpace(request.LogoUrl) ? null : request.LogoUrl.Trim();
            lab.UpdatedAt = _dateTime.Now;
            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }
}
