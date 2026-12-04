using Application.Common.Exceptions;
using Application.DTOs;
using Domain.Entities;
using Domain.Interfaces.Repositories;
using MediatR;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Cases.Queries
{
    public record GetCaseByIdQuery(int CaseID) : IRequest<CaseDto>;

    public class GetCaseByIdQueryHandler : IRequestHandler<GetCaseByIdQuery, CaseDto>
    {
        private readonly ICaseRepository _caseRepository;
        private readonly ICaseRequestRepository _caseRequestRepository;

        public GetCaseByIdQueryHandler(
            ICaseRepository caseRepository,
            ICaseRequestRepository caseRequestRepository)
        {
            _caseRepository = caseRepository;
            _caseRequestRepository = caseRequestRepository;
        }

        public async Task<CaseDto> Handle(GetCaseByIdQuery request, CancellationToken cancellationToken)
        {
            var caseEntity = await _caseRepository.GetWithDetailsAsync(request.CaseID);
            if (caseEntity == null || caseEntity.IsDeleted)
                throw new NotFoundException(nameof(Case), request.CaseID);

            var sourceRequest = (await _caseRequestRepository.FindAsync(r => r.CaseID == caseEntity.CaseID))
                .FirstOrDefault();

            return new CaseDto
            {
                CaseID = caseEntity.CaseID,
                CaseNumber = caseEntity.CaseNumber,
                ClinicName = caseEntity.Clinic?.ClinicName ?? "",
                DentistName = $"{caseEntity.Dentist?.FirstName} {caseEntity.Dentist?.LastName}".Trim(),
                PatientName = caseEntity.Patient != null 
                    ? $"{caseEntity.Patient.FirstName} {caseEntity.Patient.LastName}" 
                    : caseEntity.PatientNameFree,
                ReceivedDate = caseEntity.ReceivedDate,
                DueDate = caseEntity.DueDate,
                DeliveredDate = caseEntity.DeliveredDate,
                Priority = caseEntity.Priority.ToString(),
                Status = caseEntity.Status.ToString(),
                ClinicalNotes = caseEntity.ClinicalNotes,
                TotalPrice = caseEntity.TotalPrice,
                TotalCost = caseEntity.TotalCost,
                ProfitMargin = caseEntity.ProfitMargin,
                CaseRequestID = sourceRequest?.CaseRequestID,
                RequestNumber = sourceRequest?.RequestNumber,
                Items = caseEntity.CaseItems.Select(i => new CaseItemDto
                {
                    ItemID = i.ItemID,
                    ProductName = i.Product?.ProductName ?? "",
                    ToothNumbers = i.ToothNumbers,
                    ShadeCode = i.Shade?.ShadeCode ?? i.ShadeNote,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice,
                    LineTotal = i.LineTotal
                }).ToList(),
                Steps = caseEntity.CaseSteps.Select(s => new CaseStepDto
                {
                    StepID = s.StepID,
                    StageName = s.StageType?.StageName ?? "",
                    TechnicianName = s.Technician != null ? $"{s.Technician.FirstName} {s.Technician.LastName}" : null,
                    Status = s.Status.ToString(),
                    StartedAt = s.StartedAt,
                    CompletedAt = s.CompletedAt,
                    DurationMinutes = s.DurationMinutes,
                    LaborCost = s.LaborCost,
                    QCPassed = s.QCPassed,
                    IsQCStage = s.StageType?.IsQCStage ?? false,
                    Remarks = s.Remarks
                }).ToList()
            };
        }
    }
}