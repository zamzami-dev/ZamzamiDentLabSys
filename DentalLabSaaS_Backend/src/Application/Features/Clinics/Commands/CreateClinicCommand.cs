using Application.DTOs;
using Domain.Entities;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Clinics.Commands
{
    public record CreateClinicCommand(CreateClinicCommandData Data) : IRequest<int>;

    public class CreateClinicCommandData
    {
        public string ClinicName { get; set; } = string.Empty;
        public string? ClinicNameAr { get; set; }
        public string? ContactPerson { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? Address { get; set; }
        public string? TaxNumber { get; set; }
        public Domain.Enums.PaymentTerms PaymentTerms { get; set; } = Domain.Enums.PaymentTerms.Net30;
        public decimal CreditLimit { get; set; } = 0;
    }

    public class CreateClinicCommandHandler : IRequestHandler<CreateClinicCommand, int>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public CreateClinicCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<int> Handle(CreateClinicCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new Application.Common.Exceptions.ForbiddenAccessException();
            var data = request.Data;

            var clinic = new Clinic
            {
                LabID = labId,
                ClinicName = data.ClinicName,
                ClinicNameAr = data.ClinicNameAr,
                ContactPerson = data.ContactPerson,
                Phone = data.Phone,
                Email = data.Email,
                Address = data.Address,
                TaxNumber = data.TaxNumber,
                PaymentTerms = data.PaymentTerms,
                CreditLimit = data.CreditLimit
            };

            await _unitOfWork.Clinics.AddAsync(clinic);
            await _unitOfWork.SaveChangesAsync();

            return clinic.ClinicID;
        }
    }
}