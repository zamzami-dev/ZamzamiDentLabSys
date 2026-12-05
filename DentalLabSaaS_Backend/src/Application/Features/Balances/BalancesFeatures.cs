using Application.Common.Services;
using Application.DTOs;
using Application.Features.Cash;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Balances
{
    /// <summary>
    /// Derived balance reports. Nothing here is stored: every figure is rebuilt from
    /// invoices, purchases, the cash ledger, custody settlements and salary payments.
    /// </summary>
    public static class BalanceCalculator
    {
        public static (decimal Current, decimal Days31To60, decimal Days61To90, decimal Over90) AddAgingBucket(
            int daysOverdue, decimal amount,
            decimal current, decimal days31To60, decimal days61To90, decimal over90)
        {
            if (amount <= 0) return (current, days31To60, days61To90, over90);
            if (daysOverdue <= 30) current += amount;
            else if (daysOverdue <= 60) days31To60 += amount;
            else if (daysOverdue <= 90) days61To90 += amount;
            else over90 += amount;
            return (current, days31To60, days61To90, over90);
        }

        public static decimal CustodyRemaining(
            Custody custody, IEnumerable<CustodySettlement> settlements)
        {
            var lines = settlements.Where(s => s.CustodyID == custody.CustodyID).ToList();
            return custody.Amount - lines.Sum(s => s.AmountSpent + s.AmountReturned);
        }
    }

    // ============================ Summary ============================

    public record GetBalanceSummaryQuery(int LabID) : IRequest<BalanceSummaryDto>;

    public class GetBalanceSummaryQueryHandler : IRequestHandler<GetBalanceSummaryQuery, BalanceSummaryDto>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetBalanceSummaryQueryHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<BalanceSummaryDto> Handle(GetBalanceSummaryQuery request, CancellationToken cancellationToken)
        {
            var invoices = await _unitOfWork.Repository<Invoice>()
                .FindAsync(i => i.LabID == request.LabID && !i.IsDeleted && i.Status != InvoiceStatus.Cancelled);
            var purchases = await _unitOfWork.Repository<Purchase>()
                .FindAsync(p => p.LabID == request.LabID && p.Status != PurchaseStatus.Cancelled && !p.IsDeleted);
            var accounts = (await _unitOfWork.Repository<CashAccount>()
                .FindAsync(a => a.LabID == request.LabID && !a.IsDeleted)).ToList();
            var transactions = (await _unitOfWork.Repository<CashTransaction>()
                .FindAsync(t => t.LabID == request.LabID)).ToList();
            var custodies = (await _unitOfWork.Repository<Custody>()
                .FindAsync(c => c.LabID == request.LabID)).ToList();
            var settlements = (await _unitOfWork.Repository<CustodySettlement>()
                .FindAsync(s => s.LabID == request.LabID)).ToList();
            var salaries = (await _unitOfWork.Repository<SalaryPayment>()
                .FindAsync(s => s.LabID == request.LabID && !s.IsDeleted &&
                    s.Status == SalaryPaymentStatus.Pending)).ToList();

            var totalCash = 0m;
            var totalBank = 0m;
            foreach (var account in accounts)
            {
                var balance = CashLedger.CalculateBalance(
                    account, transactions.Where(t => t.CashAccountID == account.CashAccountID));
                if (account.Type == CashAccountType.Cash) totalCash += balance;
                else totalBank += balance;
            }

            var receivables = invoices.Sum(i => i.Balance);
            var payables = purchases.Sum(p => p.SubTotal + p.TaxAmount - p.AmountPaid);
            var custodyOutstanding = custodies
                .Where(c => c.Status == CustodyStatus.Open || c.Status == CustodyStatus.PartiallySettled)
                .Sum(c => BalanceCalculator.CustodyRemaining(c, settlements));
            var salariesDue = salaries.Sum(s => s.NetAmount);

            return new BalanceSummaryDto
            {
                TotalReceivables = receivables,
                TotalPayables = payables,
                TotalCash = totalCash,
                TotalBank = totalBank,
                TotalCashOnHand = totalCash + totalBank,
                TotalCustodyOutstanding = custodyOutstanding,
                TotalSalariesDue = salariesDue,
                NetPosition = receivables + totalCash + totalBank - payables
            };
        }
    }

    // ============================ Clinics ============================

    public record GetClinicBalancesQuery(int LabID) : IRequest<List<ClinicBalanceDto>>;

    public class GetClinicBalancesQueryHandler : IRequestHandler<GetClinicBalancesQuery, List<ClinicBalanceDto>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetClinicBalancesQueryHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<List<ClinicBalanceDto>> Handle(GetClinicBalancesQuery request, CancellationToken cancellationToken)
        {
            var clinics = await _unitOfWork.Repository<Clinic>()
                .FindAsync(c => c.LabID == request.LabID && !c.IsDeleted);
            var invoices = await _unitOfWork.Repository<Invoice>()
                .FindAsync(i => i.LabID == request.LabID && !i.IsDeleted && i.Status != InvoiceStatus.Cancelled);

            var today = DateTime.UtcNow.Date;

            return clinics
                .Select(clinic =>
                {
                    var lines = invoices.Where(i => i.ClinicID == clinic.ClinicID).ToList();
                    var dto = new ClinicBalanceDto
                    {
                        ClinicID = clinic.ClinicID,
                        ClinicName = clinic.ClinicName,
                        TotalBilled = lines.Sum(i => i.TotalAmount),
                        TotalPaid = lines.Sum(i => i.AmountPaid),
                        Balance = lines.Sum(i => i.Balance)
                    };

                    foreach (var invoice in lines.Where(i => i.Balance > 0))
                    {
                        var days = (today - invoice.DueDate.Date).Days;
                        (dto.Current, dto.Days31To60, dto.Days61To90, dto.Over90) =
                            BalanceCalculator.AddAgingBucket(
                                days, invoice.Balance,
                                dto.Current, dto.Days31To60, dto.Days61To90, dto.Over90);
                    }

                    return dto;
                })
                .OrderByDescending(c => c.Balance)
                .ThenBy(c => c.ClinicName)
                .ToList();
        }
    }

    // ============================ Suppliers ============================

    public record GetSupplierBalancesQuery(int LabID) : IRequest<List<SupplierBalanceDto>>;

    public class GetSupplierBalancesQueryHandler : IRequestHandler<GetSupplierBalancesQuery, List<SupplierBalanceDto>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetSupplierBalancesQueryHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<List<SupplierBalanceDto>> Handle(GetSupplierBalancesQuery request, CancellationToken cancellationToken)
        {
            var suppliers = await _unitOfWork.Repository<Supplier>()
                .FindAsync(s => s.LabID == request.LabID && !s.IsDeleted);
            var purchases = await _unitOfWork.Repository<Purchase>()
                .FindAsync(p => p.LabID == request.LabID && !p.IsDeleted && p.Status != PurchaseStatus.Cancelled);

            var today = DateTime.UtcNow.Date;

            return suppliers
                .Select(supplier =>
                {
                    var lines = purchases.Where(p => p.SupplierID == supplier.SupplierID).ToList();
                    var dto = new SupplierBalanceDto
                    {
                        SupplierID = supplier.SupplierID,
                        SupplierName = supplier.SupplierName,
                        TotalPurchases = lines.Sum(p => p.SubTotal + p.TaxAmount),
                        TotalPaid = lines.Sum(p => p.AmountPaid),
                        Balance = lines.Sum(p => p.SubTotal + p.TaxAmount - p.AmountPaid)
                    };

                    foreach (var purchase in lines.Where(p => p.SubTotal + p.TaxAmount - p.AmountPaid > 0))
                    {
                        var due = purchase.DueDate ?? purchase.PurchaseDate;
                        var days = (today - due.Date).Days;
                        (dto.Current, dto.Days31To60, dto.Days61To90, dto.Over90) =
                            BalanceCalculator.AddAgingBucket(
                                days, purchase.SubTotal + purchase.TaxAmount - purchase.AmountPaid,
                                dto.Current, dto.Days31To60, dto.Days61To90, dto.Over90);
                    }

                    return dto;
                })
                .OrderByDescending(s => s.Balance)
                .ThenBy(s => s.SupplierName)
                .ToList();
        }
    }

    // ============================ Cash ============================

    public record GetCashBalancesQuery(int LabID) : IRequest<List<CashBalanceDto>>;

    public class GetCashBalancesQueryHandler : IRequestHandler<GetCashBalancesQuery, List<CashBalanceDto>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetCashBalancesQueryHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<List<CashBalanceDto>> Handle(GetCashBalancesQuery request, CancellationToken cancellationToken)
        {
            var accounts = (await _unitOfWork.Repository<CashAccount>()
                .FindAsync(a => a.LabID == request.LabID && !a.IsDeleted)).ToList();
            var transactions = (await _unitOfWork.Repository<CashTransaction>()
                .FindAsync(t => t.LabID == request.LabID)).ToList();

            return accounts
                .Select(a => new CashBalanceDto
                {
                    CashAccountID = a.CashAccountID,
                    Name = a.Name,
                    Type = a.Type.ToString(),
                    OpeningBalance = a.OpeningBalance,
                    CurrentBalance = CashLedger.CalculateBalance(
                        a, transactions.Where(t => t.CashAccountID == a.CashAccountID))
                })
                .OrderBy(a => a.Type)
                .ThenBy(a => a.Name)
                .ToList();
        }
    }

    // ============================ Custody ============================

    public record GetCustodyBalancesQuery(int LabID) : IRequest<List<CustodyBalanceDto>>;

    public class GetCustodyBalancesQueryHandler : IRequestHandler<GetCustodyBalancesQuery, List<CustodyBalanceDto>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetCustodyBalancesQueryHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<List<CustodyBalanceDto>> Handle(GetCustodyBalancesQuery request, CancellationToken cancellationToken)
        {
            var custodies = (await _unitOfWork.Repository<Custody>()
                .FindAsync(c => c.LabID == request.LabID))
                .Where(c => c.Status == CustodyStatus.Open || c.Status == CustodyStatus.PartiallySettled)
                .ToList();
            var settlements = (await _unitOfWork.Repository<CustodySettlement>()
                .FindAsync(s => s.LabID == request.LabID)).ToList();
            var employees = await EmployeeNameResolver.GetNamesAsync(_unitOfWork, request.LabID);

            return custodies
                .Select(c =>
                {
                    var lines = settlements.Where(s => s.CustodyID == c.CustodyID).ToList();
                    var spent = lines.Sum(s => s.AmountSpent);
                    var returned = lines.Sum(s => s.AmountReturned);
                    return new CustodyBalanceDto
                    {
                        CustodyID = c.CustodyID,
                        CustodyNumber = c.CustodyNumber,
                        EmployeeID = c.EmployeeID,
                        EmployeeName = c.EmployeeID.HasValue && employees.TryGetValue(c.EmployeeID.Value, out var name)
                            ? name
                            : string.Empty,
                        Amount = c.Amount,
                        TotalSpent = spent,
                        TotalReturned = returned,
                        Remaining = c.Amount - spent - returned,
                        Status = c.Status.ToString(),
                        CustodyDate = c.CustodyDate.ToString("yyyy-MM-dd")
                    };
                })
                .OrderByDescending(c => c.Remaining)
                .ThenBy(c => c.CustodyNumber)
                .ToList();
        }
    }

    // ============================ Salaries ============================

    public record GetSalaryBalancesQuery(int LabID) : IRequest<List<SalaryBalanceDto>>;

    public class GetSalaryBalancesQueryHandler : IRequestHandler<GetSalaryBalancesQuery, List<SalaryBalanceDto>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetSalaryBalancesQueryHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<List<SalaryBalanceDto>> Handle(GetSalaryBalancesQuery request, CancellationToken cancellationToken)
        {
            var salaries = (await _unitOfWork.Repository<SalaryPayment>()
                .FindAsync(s => s.LabID == request.LabID && !s.IsDeleted &&
                    s.Status == SalaryPaymentStatus.Pending)).ToList();
            var technicianNames = await EmployeeNameResolver.GetTechnicianNamesAsync(_unitOfWork, request.LabID);
            var userNames = await EmployeeNameResolver.GetUserNamesAsync(_unitOfWork, request.LabID);

            return salaries
                .GroupBy(s => new { s.EmployeeType, s.EmployeeID })
                .Select(g => new SalaryBalanceDto
                {
                    EmployeeID = g.Key.EmployeeID,
                    EmployeeType = g.Key.EmployeeType.ToString(),
                    EmployeeName = g.Key.EmployeeType == EmployeeType.Technician
                        ? (technicianNames.TryGetValue(g.Key.EmployeeID, out var technicianName) ? technicianName : $"Employee {g.Key.EmployeeID}")
                        : (userNames.TryGetValue(g.Key.EmployeeID, out var userName) ? userName : $"Employee {g.Key.EmployeeID}"),
                    PendingCount = g.Count(),
                    TotalDue = g.Sum(s => s.NetAmount)
                })
                .OrderByDescending(s => s.TotalDue)
                .ToList();
        }
    }

    // ============================ Overview ============================

    public record GetBalancesOverviewQuery(int LabID) : IRequest<BalancesOverviewDto>;

    public class GetBalancesOverviewQueryHandler : IRequestHandler<GetBalancesOverviewQuery, BalancesOverviewDto>
    {
        private readonly IMediator _mediator;

        public GetBalancesOverviewQueryHandler(IMediator mediator) => _mediator = mediator;

        public async Task<BalancesOverviewDto> Handle(GetBalancesOverviewQuery request, CancellationToken cancellationToken)
        {
            var summary = await _mediator.Send(new GetBalanceSummaryQuery(request.LabID), cancellationToken);
            var clinics = await _mediator.Send(new GetClinicBalancesQuery(request.LabID), cancellationToken);
            var suppliers = await _mediator.Send(new GetSupplierBalancesQuery(request.LabID), cancellationToken);

            return new BalancesOverviewDto
            {
                Summary = summary,
                Clinics = clinics,
                Suppliers = suppliers
            };
        }
    }
}
