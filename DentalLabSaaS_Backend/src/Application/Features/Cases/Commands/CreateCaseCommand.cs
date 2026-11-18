using Application.Common.Exceptions;
using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Cases.Commands
{
    public record CreateCaseCommand(CreateCaseCommandData Data) : IRequest<int>;

    public class CreateCaseCommandData
    {
        public int ClinicID { get; set; }
        public int DentistID { get; set; }
        public int? PatientID { get; set; }
        public string? PatientNameFree { get; set; }
        public DateTime DueDate { get; set; }
        public Priority Priority { get; set; } = Priority.Normal;
        public string? ClinicalNotes { get; set; }
        public string? SpecialInstructions { get; set; }
        public string? ImpressionType { get; set; }
        public System.Collections.Generic.List<CreateCaseItemCommand> Items { get; set; } = new();
    }

    public class CreateCaseCommandHandler : IRequestHandler<CreateCaseCommand, int>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IDateTimeService _dateTime;

        public CreateCaseCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser, IDateTimeService dateTime)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _dateTime = dateTime;
        }

        public async Task<int> Handle(CreateCaseCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var data = request.Data;

            // Generate case number
            var year = _dateTime.Now.Year;
            var count = await _unitOfWork.Cases.CountAsync(c => c.LabID == labId && c.ReceivedDate.Year == year) + 1;
            var caseNumber = $"LAB{labId:D3}-{year}-{count:D5}";

            var caseEntity = new Case
            {
                LabID = labId,
                CaseNumber = caseNumber,
                ClinicID = data.ClinicID,
                DentistID = data.DentistID,
                PatientID = data.PatientID,
                PatientNameFree = data.PatientNameFree,
                DueDate = data.DueDate,
                Priority = data.Priority,
                ClinicalNotes = data.ClinicalNotes,
                SpecialInstructions = data.SpecialInstructions,
                ImpressionType = data.ImpressionType,
                CreatedByUserID = _currentUser.UserId,
                ReceivedDate = _dateTime.Now
            };

            // Add items
            foreach (var item in data.Items)
            {
                var product = await _unitOfWork.Repository<Product>().GetByIdAsync(item.ProductID);
                if (product == null)
                    throw new NotFoundException(nameof(Product), item.ProductID);

                caseEntity.CaseItems.Add(new CaseItem
                {
                    ProductID = item.ProductID,
                    ToothNumbers = item.ToothNumbers,
                    ShadeID = item.ShadeID,
                    ShadeNote = item.ShadeNote,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice > 0 ? item.UnitPrice : product.BasePrice,
                    Notes = item.Notes
                });
            }

            caseEntity.TotalPrice = caseEntity.CaseItems.Sum(i => i.LineTotal);

            await _unitOfWork.Cases.AddAsync(caseEntity);
            await _unitOfWork.SaveChangesAsync();

            return caseEntity.CaseID;
        }
    }
}