using Application.Common.Exceptions;
using Domain.Entities;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Clinics.Commands
{
    public record UpdateClinicCommand(UpdateClinicCommandData Data) : IRequest<bool>;

    public class UpdateClinicCommandData
    {
        public int ClinicID { get; set; }
        public string ClinicName { get; set; } = string.Empty;
        public string? ClinicNameAr { get; set; }
        public string? ContactPerson { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? Address { get; set; }
        public string? TaxNumber { get; set; }
        public Domain.Enums.PaymentTerms PaymentTerms { get; set; } = Domain.Enums.PaymentTerms.Net30;
        public decimal CreditLimit { get; set; } = 0;
        public bool IsActive { get; set; } = true;
    }

    public class UpdateClinicCommandHandler : IRequestHandler<UpdateClinicCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IDateTimeService _dateTime;

        public UpdateClinicCommandHandler(
            IUnitOfWork unitOfWork, ICurrentUserService currentUser, IDateTimeService dateTime)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _dateTime = dateTime;
        }

        public async Task<bool> Handle(UpdateClinicCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var data = request.Data;
            var clinic = await _unitOfWork.Clinics.GetByIdAsync(data.ClinicID);
            if (clinic == null || clinic.IsDeleted || clinic.LabID != labId)
                throw new NotFoundException(nameof(Clinic), data.ClinicID);

            clinic.ClinicName = data.ClinicName;
            clinic.ClinicNameAr = data.ClinicNameAr;
            clinic.ContactPerson = data.ContactPerson;
            clinic.Phone = data.Phone;
            clinic.Email = data.Email;
            clinic.Address = data.Address;
            clinic.TaxNumber = data.TaxNumber;
            clinic.PaymentTerms = data.PaymentTerms;
            clinic.CreditLimit = data.CreditLimit;
            clinic.IsActive = data.IsActive;
            clinic.UpdatedAt = _dateTime.Now;

            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }
}