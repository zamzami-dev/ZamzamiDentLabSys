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
        public DateTime? ReceivedDate { get; set; }
        public DateTime? TrialDate { get; set; }
        public DateTime DueDate { get; set; }
        public Priority Priority { get; set; } = Priority.Normal;
        public string? ClinicalNotes { get; set; }
        public string? SpecialInstructions { get; set; }
        public string? ImpressionType { get; set; }
        public int? CaseTypeID { get; set; }
        public decimal? TechnicianWageCap { get; set; }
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

            // Every related entity has to belong to the caller's lab; otherwise a
            // client could attach another lab's clinic/dentist/patient to its case.
            var clinicEntity = await _unitOfWork.Clinics.GetByIdAsync(data.ClinicID);
            if (clinicEntity == null || clinicEntity.IsDeleted || clinicEntity.LabID != labId)
                throw new NotFoundException(nameof(Clinic), data.ClinicID);

            var dentistEntity = await _unitOfWork.Repository<Dentist>().GetByIdAsync(data.DentistID);
            if (dentistEntity == null || dentistEntity.IsDeleted || dentistEntity.LabID != labId)
                throw new NotFoundException(nameof(Dentist), data.DentistID);

            if (data.PatientID.HasValue)
            {
                var patientEntity = await _unitOfWork.Repository<Patient>().GetByIdAsync(data.PatientID.Value);
                if (patientEntity == null || patientEntity.LabID != labId)
                    throw new NotFoundException(nameof(Patient), data.PatientID.Value);
            }

            if (data.CaseTypeID.HasValue)
            {
                var caseType = await _unitOfWork.Repository<CaseType>().GetByIdAsync(data.CaseTypeID.Value);
                if (caseType == null || caseType.IsDeleted || caseType.LabID != labId)
                    throw new NotFoundException(nameof(CaseType), data.CaseTypeID.Value);
            }

            if (data.TechnicianWageCap.HasValue && data.TechnicianWageCap.Value < 0)
                throw new ValidationException(new[]
                {
                    new FluentValidation.Results.ValidationFailure(
                        "TechnicianWageCap", "Technician wage cap cannot be negative.")
                });

            // Generate case number
            var year = _dateTime.Now.Year;
            var sequence = await _unitOfWork.Cases.GetNextCaseSequenceAsync(labId, year);
            var caseNumber = $"LAB{labId:D3}-{year}-{sequence:D5}";

            var caseEntity = new Case
            {
                LabID = labId,
                CaseNumber = caseNumber,
                ClinicID = data.ClinicID,
                DentistID = data.DentistID,
                PatientID = data.PatientID,
                PatientNameFree = data.PatientNameFree,
                ReceivedDate = data.ReceivedDate ?? _dateTime.Now,
                TrialDate = data.TrialDate,
                DueDate = data.DueDate,
                Priority = data.Priority,
                ClinicalNotes = data.ClinicalNotes,
                SpecialInstructions = data.SpecialInstructions,
                ImpressionType = data.ImpressionType,
                CaseTypeID = data.CaseTypeID,
                TechnicianWageCap = data.TechnicianWageCap,
                CreatedByUserID = _currentUser.UserId
            };

            // Add items
            foreach (var item in data.Items)
            {
                var product = await _unitOfWork.Repository<Product>().GetByIdAsync(item.ProductID);
                if (product == null || product.IsDeleted ||
                    (product.LabID.HasValue && product.LabID.Value != labId))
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

            // Start every new case with the production stages of each product route,
            // falling back to all lab stages when a product has no route.
            var defaultStages = (await _unitOfWork.Repository<WorkStageType>().FindAsync(s => s.LabID == labId))
                .OrderBy(s => s.SortOrder)
                .ToList();
            var productIds = caseEntity.CaseItems.Select(i => i.ProductID).Distinct().ToList();
            var productStages = (await _unitOfWork.Repository<ProductStage>()
                    .FindAsync(ps => productIds.Contains(ps.ProductID)))
                .ToList();

            foreach (var item in caseEntity.CaseItems)
            {
                var route = productStages
                    .Where(ps => ps.ProductID == item.ProductID)
                    .OrderBy(ps => ps.SortOrder)
                    .Select(ps => ps.StageTypeID)
                    .ToList();
                var stageIds = route.Count > 0
                    ? route
                    : defaultStages.Select(s => s.StageTypeID).ToList();

                for (var index = 0; index < stageIds.Count; index++)
                {
                    caseEntity.CaseSteps.Add(new CaseStep
                    {
                        CaseItem = item,
                        StageTypeID = stageIds[index],
                        Status = StepStatus.Pending,
                        SortOrder = index + 1
                    });
                }
            }

            await _unitOfWork.Cases.AddAsync(caseEntity);
            await _unitOfWork.SaveChangesAsync();

            return caseEntity.CaseID;
        }
    }
}