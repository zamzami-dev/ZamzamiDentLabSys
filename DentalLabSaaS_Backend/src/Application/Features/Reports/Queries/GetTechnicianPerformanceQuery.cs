using Application.DTOs;
using Domain.Interfaces.Repositories;
using MediatR;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Reports.Queries
{
    public record GetTechnicianPerformanceQuery(int LabID) : IRequest<List<TechnicianPerformanceDto>>;

    public class GetTechnicianPerformanceQueryHandler : IRequestHandler<GetTechnicianPerformanceQuery, List<TechnicianPerformanceDto>>
    {
        private readonly ITechnicianRepository _technicianRepository;

        public GetTechnicianPerformanceQueryHandler(ITechnicianRepository technicianRepository)
        {
            _technicianRepository = technicianRepository;
        }

        public async Task<List<TechnicianPerformanceDto>> Handle(GetTechnicianPerformanceQuery request, CancellationToken cancellationToken)
        {
            var technicians = await _technicianRepository.GetByLabAsync(request.LabID);

            return technicians.Where(t => !t.IsDeleted).Select(t =>
            {
                var steps = t.CaseSteps?.Where(s => s.Status == Domain.Enums.StepStatus.Done).ToList() ?? new();
                var totalSteps = steps.Count;
                var totalMinutes = steps.Sum(s => s.DurationMinutes ?? 0);
                var passedQC = steps.Count(s => s.QCPassed == true);
                var failedQC = steps.Count(s => s.QCPassed == false);

                return new TechnicianPerformanceDto
                {
                    TechnicianID = t.TechnicianID,
                    TechnicianName = $"{t.FirstName} {t.LastName}",
                    Specialization = t.Specialization,
                    TotalSteps = totalSteps,
                    TotalMinutes = totalMinutes > 0 ? totalMinutes : null,
                    TotalLaborCost = steps.Sum(s => s.LaborCost),
                    AvgMinutesPerStep = totalSteps > 0 ? (double?)steps.Average(s => s.DurationMinutes ?? 0) : null,
                    PassedQC = passedQC,
                    FailedQC = failedQC,
                    QCPassRate = totalSteps > 0 ? Math.Round((double)passedQC / totalSteps * 100, 1) : 0
                };
            }).ToList();
        }
    }
}