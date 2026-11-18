using Application.DTOs;
using Domain.Interfaces.Repositories;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Reports.Queries
{
    public record GetRevenueReportQuery(int LabID, DateTime From, DateTime To, string GroupBy = "month") : IRequest<List<RevenueReportDto>>;

    public class GetRevenueReportQueryHandler : IRequestHandler<GetRevenueReportQuery, List<RevenueReportDto>>
    {
        private readonly ICaseRepository _caseRepository;

        public GetRevenueReportQueryHandler(ICaseRepository caseRepository)
        {
            _caseRepository = caseRepository;
        }

        public async Task<List<RevenueReportDto>> Handle(GetRevenueReportQuery request, CancellationToken cancellationToken)
        {
            var cases = await _caseRepository.GetCasesByDateRangeAsync(request.LabID, request.From, request.To);
            var deliveredCases = cases.Where(c => c.DeliveredDate.HasValue && !c.IsDeleted).ToList();

            var grouped = request.GroupBy.ToLower() switch
            {
                "day" => deliveredCases.GroupBy(c => c.DeliveredDate!.Value.Date),
                "week" => deliveredCases.GroupBy(c => 
                    c.DeliveredDate!.Value.Date.AddDays(-(int)c.DeliveredDate!.Value.DayOfWeek)),
                _ => deliveredCases.GroupBy(c => new DateTime(c.DeliveredDate!.Value.Year, c.DeliveredDate!.Value.Month, 1))
            };

            return grouped.Select(g => new RevenueReportDto
            {
                Period = request.GroupBy == "day" 
                    ? g.Key.ToString("yyyy-MM-dd")
                    : request.GroupBy == "week"
                        ? $"Week of {g.Key:yyyy-MM-dd}"
                        : g.Key.ToString("yyyy-MM"),
                Revenue = g.Sum(c => c.TotalPrice),
                Cost = g.Sum(c => c.TotalCost),
                Profit = g.Sum(c => c.TotalPrice - c.TotalCost),
                ProfitMargin = g.Sum(c => c.TotalPrice) > 0 
                    ? Math.Round(g.Sum(c => c.TotalPrice - c.TotalCost) / g.Sum(c => c.TotalPrice) * 100, 2) 
                    : 0,
                CaseCount = g.Count()
            }).OrderBy(r => r.Period).ToList();
        }
    }
}