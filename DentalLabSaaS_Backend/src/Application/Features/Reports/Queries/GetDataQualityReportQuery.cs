using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Reports.Queries
{
    /// <summary>
    /// Rule-based data-quality scan across cases, billing, inventory, people and
    /// requests. Each check reports a count and up to a handful of sample issues.
    /// </summary>
    public record GetDataQualityReportQuery(int LabID)
        : IRequest<DataQualityReportDto>;

    public class GetDataQualityReportQueryHandler
        : IRequestHandler<GetDataQualityReportQuery, DataQualityReportDto>
    {
        private const int SamplesPerCheck = 60;
        private const int MaxRows = 500;

        private readonly IUnitOfWork _unitOfWork;
        private readonly IDateTimeService _dateTime;

        public GetDataQualityReportQueryHandler(IUnitOfWork unitOfWork, IDateTimeService dateTime)
        {
            _unitOfWork = unitOfWork;
            _dateTime = dateTime;
        }

        public async Task<DataQualityReportDto> Handle(
            GetDataQualityReportQuery request,
            CancellationToken cancellationToken)
        {
            var labId = request.LabID;
            var now = _dateTime.Now;
            var staleBefore = now.AddDays(-7);

            var issues = new List<DataQualityIssueDto>();
            var checks = new List<DataQualityCheckDto>();

            void Add(string key, string severity, string area, IEnumerable<DataQualityIssueDto> found)
            {
                var list = found.ToList();
                checks.Add(new DataQualityCheckDto { Key = key, Severity = severity, Count = list.Count });
                foreach (var issue in list.Take(SamplesPerCheck))
                {
                    issue.Key = key;
                    issue.Severity = severity;
                    issue.Area = area;
                    issues.Add(issue);
                }
            }

            // ----- Cases: open work without an assigned technician -----
            var openCaseQuery = _unitOfWork.Repository<Case>().Query()
                .Where(c => c.LabID == labId && !c.IsDeleted &&
                            c.Status != CaseStatus.Delivered &&
                            c.Status != CaseStatus.Cancelled);

            Add("caseNoTechnician", "warning", "production",
                (await openCaseQuery
                    .Where(c => !c.CaseSteps.Any(s => s.TechnicianID != null))
                    .Select(c => new { c.CaseID, c.CaseNumber, c.ReceivedDate })
                    .AsNoTracking()
                    .ToListAsync(cancellationToken))
                .Select(c => Issue("Case", c.CaseID, c.CaseNumber,
                    "Open case has no technician assigned to any step.", c.ReceivedDate)));

            Add("caseNoItems", "critical", "billing",
                (await openCaseQuery
                    .Where(c => !c.CaseItems.Any())
                    .Select(c => new { c.CaseID, c.CaseNumber, c.ReceivedDate })
                    .AsNoTracking()
                    .ToListAsync(cancellationToken))
                .Select(c => Issue("Case", c.CaseID, c.CaseNumber,
                    "Case has no product items.", c.ReceivedDate)));

            Add("caseZeroPrice", "warning", "billing",
                (await openCaseQuery
                    .Where(c => c.TotalPrice <= 0)
                    .Select(c => new { c.CaseID, c.CaseNumber, c.ReceivedDate })
                    .AsNoTracking()
                    .ToListAsync(cancellationToken))
                .Select(c => Issue("Case", c.CaseID, c.CaseNumber,
                    "Case total price is zero.", c.ReceivedDate)));

            Add("caseDueBeforeReceived", "critical", "scheduling",
                (await _unitOfWork.Repository<Case>().Query()
                    .Where(c => c.LabID == labId && !c.IsDeleted &&
                                c.Status != CaseStatus.Cancelled &&
                                c.DueDate < c.ReceivedDate)
                    .Select(c => new { c.CaseID, c.CaseNumber, c.ReceivedDate })
                    .AsNoTracking()
                    .ToListAsync(cancellationToken))
                .Select(c => Issue("Case", c.CaseID, c.CaseNumber,
                    "Due date is earlier than the received date.", c.ReceivedDate)));

            Add("openStepNoTechnician", "warning", "production",
                (await _unitOfWork.Repository<CaseStep>().Query()
                    .Where(s => s.Case != null && s.Case.LabID == labId && !s.Case.IsDeleted &&
                                s.Case.Status != CaseStatus.Delivered &&
                                s.Case.Status != CaseStatus.Cancelled &&
                                s.Status != StepStatus.Done &&
                                s.Status != StepStatus.Skipped &&
                                s.TechnicianID == null)
                    .Select(s => new { s.StepID, s.Case!.CaseNumber, s.CreatedAt })
                    .AsNoTracking()
                    .ToListAsync(cancellationToken))
                .Select(s => Issue("CaseStep", s.StepID, s.CaseNumber,
                    "Open production step has no technician.", s.CreatedAt)));

            Add("itemZeroPrice", "warning", "billing",
                (await _unitOfWork.Repository<CaseItem>().Query()
                    .Where(i => i.Case != null && i.Case.LabID == labId && !i.Case.IsDeleted &&
                                i.Case.Status != CaseStatus.Cancelled &&
                                i.UnitPrice <= 0)
                    .Select(i => new
                    {
                        i.ItemID,
                        Reference = i.Case!.CaseNumber,
                        i.CreatedAt,
                        ProductName = i.Product != null ? i.Product.ProductName : string.Empty
                    })
                    .AsNoTracking()
                    .ToListAsync(cancellationToken))
                .Select(i => Issue("CaseItem", i.ItemID, i.Reference,
                    $"Item unit price is zero ({i.ProductName}).", i.CreatedAt)));

            Add("duplicateCaseNumbers", "critical", "identity",
                (await _unitOfWork.Repository<Case>().Query()
                    .Where(c => c.LabID == labId && !c.IsDeleted)
                    .GroupBy(c => c.CaseNumber)
                    .Where(g => g.Count() > 1)
                    .Select(g => new { Number = g.Key, Count = g.Count(), FirstID = g.Min(c => c.CaseID) })
                    .AsNoTracking()
                    .ToListAsync(cancellationToken))
                .Select(g => Issue("Case", g.FirstID, g.Number,
                    $"Case number is used by {g.Count} records.", null)));

            // ----- Billing -----
            var invoices = await _unitOfWork.Repository<Invoice>().Query()
                .Where(i => i.LabID == labId && !i.IsDeleted &&
                            i.Status != InvoiceStatus.Cancelled)
                .Select(i => new
                {
                    i.InvoiceID,
                    i.InvoiceNumber,
                    i.SubTotal,
                    i.DiscountAmount,
                    i.TaxAmount,
                    i.AmountPaid,
                    i.InvoiceDate
                })
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            Add("invoiceOverpaid", "warning", "billing",
                invoices
                    .Where(i => i.AmountPaid > i.SubTotal - i.DiscountAmount + i.TaxAmount)
                    .Select(i => Issue("Invoice", i.InvoiceID, i.InvoiceNumber,
                        "Amount paid exceeds invoice total.",
                        i.InvoiceDate)));

            // ----- Inventory -----
            var materials = await _unitOfWork.Repository<Material>().Query()
                .Where(m => m.LabID == labId && !m.IsDeleted && m.IsActive)
                .Select(m => new
                {
                    m.MaterialID,
                    m.MaterialName,
                    m.QtyOnHand,
                    m.MinStockLevel
                })
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            Add("materialNegativeStock", "critical", "inventory",
                materials
                    .Where(m => m.QtyOnHand < 0)
                    .Select(m => Issue("Material", m.MaterialID, m.MaterialName,
                        $"Stock on hand is negative ({m.QtyOnHand}).", null)));

            Add("materialBelowMin", "info", "inventory",
                materials
                    .Where(m => m.MinStockLevel > 0 && m.QtyOnHand <= m.MinStockLevel)
                    .Select(m => Issue("Material", m.MaterialID, m.MaterialName,
                        $"Stock on hand {m.QtyOnHand} is at or below minimum {m.MinStockLevel}.", null)));

            // ----- People -----
            var technicians = await _unitOfWork.Repository<Technician>().Query()
                .Where(t => t.LabID == labId && !t.IsDeleted && t.IsActive)
                .Select(t => new
                {
                    t.TechnicianID,
                    Name = (t.FirstName + " " + t.LastName).Trim(),
                    t.HourlyRate,
                    t.MonthlySalary
                })
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            Add("technicianNoRate", "info", "payroll",
                technicians
                    .Where(t => t.HourlyRate <= 0 && t.MonthlySalary <= 0)
                    .Select(t => Issue("Technician", t.TechnicianID, t.Name,
                        "Technician has neither an hourly rate nor a monthly salary.", null)));

            var clinics = await _unitOfWork.Repository<Clinic>().Query()
                .Where(c => c.LabID == labId && !c.IsDeleted && c.IsActive)
                .Select(c => new { c.ClinicID, c.ClinicName, c.Phone, c.Email })
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            Add("clinicNoContact", "info", "crm",
                clinics
                    .Where(c => string.IsNullOrWhiteSpace(c.Phone) && string.IsNullOrWhiteSpace(c.Email))
                    .Select(c => Issue("Clinic", c.ClinicID, c.ClinicName,
                        "Clinic has no phone or email.", null)));

            Add("inactiveClinicInUse", "warning", "crm",
                (await _unitOfWork.Repository<Clinic>().Query()
                    .Where(c => c.LabID == labId && !c.IsDeleted && !c.IsActive &&
                                c.Cases.Any(x => !x.IsDeleted &&
                                                 x.Status != CaseStatus.Delivered &&
                                                 x.Status != CaseStatus.Cancelled))
                    .Select(c => new { c.ClinicID, c.ClinicName })
                    .AsNoTracking()
                    .ToListAsync(cancellationToken))
                .Select(c => Issue("Clinic", c.ClinicID, c.ClinicName,
                    "Inactive clinic still has open cases.", null)));

            // ----- Requests -----
            Add("stalePendingRequests", "warning", "requests",
                (await _unitOfWork.Repository<CaseRequest>().Query()
                    .Where(r => r.LabID == labId && !r.IsDeleted &&
                                r.Status == CaseRequestStatus.Submitted &&
                                r.SubmittedAt < staleBefore)
                    .Select(r => new { r.CaseRequestID, r.RequestNumber, r.SubmittedAt })
                    .AsNoTracking()
                    .ToListAsync(cancellationToken))
                .Select(r => Issue("CaseRequest", r.CaseRequestID, r.RequestNumber,
                    "Request has been pending for more than 7 days.", r.SubmittedAt)));

            Add("requestNoItems", "warning", "requests",
                (await _unitOfWork.Repository<CaseRequest>().Query()
                    .Where(r => r.LabID == labId && !r.IsDeleted &&
                                !r.Items.Any())
                    .Select(r => new { r.CaseRequestID, r.RequestNumber, r.SubmittedAt })
                    .AsNoTracking()
                    .ToListAsync(cancellationToken))
                .Select(r => Issue("CaseRequest", r.CaseRequestID, r.RequestNumber,
                    "Request has no items.", r.SubmittedAt)));

            var totalIssues = checks.Sum(c => c.Count);
            var rows = issues.Take(MaxRows).ToList();

            return new DataQualityReportDto
            {
                GeneratedAt = now,
                Kpis = new DataQualityKpisDto
                {
                    TotalIssues = totalIssues,
                    Critical = checks.Where(c => c.Severity == "critical").Sum(c => c.Count),
                    Warning = checks.Where(c => c.Severity == "warning").Sum(c => c.Count),
                    Info = checks.Where(c => c.Severity == "info").Sum(c => c.Count),
                    PassedChecks = checks.Count(c => c.Count == 0),
                    TotalChecks = checks.Count
                },
                Checks = checks,
                Rows = rows
            };
        }

        private static DataQualityIssueDto Issue(
            string entityType, int entityId, string reference, string description, DateTime? detectedAt) =>
            new()
            {
                EntityType = entityType,
                EntityID = entityId,
                Reference = reference,
                Description = description,
                DetectedAt = detectedAt
            };
    }
}
