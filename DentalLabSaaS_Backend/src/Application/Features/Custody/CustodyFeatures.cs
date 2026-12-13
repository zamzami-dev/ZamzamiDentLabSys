using Application.Common.Exceptions;
using Application.Common.Services;
using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Custodies
{
    // ============================ Commands ============================

    public record CreateCustodyCommandData
    {
        public int LabID { get; set; }
        public int? EmployeeID { get; set; }
        public decimal Amount { get; set; }
        public string? Purpose { get; set; }
        public int CashAccountID { get; set; }
        public DateTime CustodyDate { get; set; } = DateTime.UtcNow;
        public string? Notes { get; set; }
        public int? UserID { get; set; }
    }

    public record CreateCustodyCommand(CreateCustodyCommandData Data) : IRequest<int>;

    public class CreateCustodyCommandHandler : IRequestHandler<CreateCustodyCommand, int>
    {
        private readonly IUnitOfWork _unitOfWork;

        public CreateCustodyCommandHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<int> Handle(CreateCustodyCommand request, CancellationToken cancellationToken)
        {
            var data = request.Data;

            if (data.Amount <= 0)
                throw new ValidationException(new[] { "Custody amount must be greater than zero." });

            var account = await _unitOfWork.Repository<CashAccount>().GetByIdAsync(data.CashAccountID);
            if (account == null || account.LabID != data.LabID)
                throw new NotFoundException(nameof(CashAccount), data.CashAccountID);

            var year = data.CustodyDate.Year;
            var number = await DocumentNumberGenerator.NextAsync(
                _unitOfWork, data.LabID, "CUS", $"CUS-{year}", year);

            var custody = new Custody
            {
                LabID = data.LabID,
                CustodyNumber = number,
                EmployeeID = data.EmployeeID,
                Type = CustodyType.Cash,
                Amount = data.Amount,
                Purpose = data.Purpose,
                Status = CustodyStatus.Open,
                CashAccountID = data.CashAccountID,
                CustodyDate = data.CustodyDate,
                Notes = data.Notes
            };

            await _unitOfWork.Repository<Custody>().AddAsync(custody);
            await _unitOfWork.SaveChangesAsync();

            var employeeName = data.EmployeeID.HasValue
                ? (await EmployeeNameResolver.GetNamesAsync(_unitOfWork, data.LabID))
                    .TryGetValue(data.EmployeeID.Value, out var name) ? name : $"Employee {data.EmployeeID}"
                : "Employee";

            var transaction = new CashTransaction
            {
                LabID = data.LabID,
                CashAccountID = data.CashAccountID,
                TransactionDate = data.CustodyDate,
                Direction = CashDirection.Out,
                Amount = data.Amount,
                Category = CashTransactionCategory.CustodyOut,
                PartyType = data.EmployeeID.HasValue ? PartyType.Employee : PartyType.Other,
                PartyID = data.EmployeeID,
                PartyName = employeeName,
                Reference = custody.CustodyNumber,
                Description = $"Custody issued {custody.CustodyNumber}",
                SourceType = "Custody",
                SourceID = custody.CustodyID,
                CreatedByUserID = data.UserID
            };

            await _unitOfWork.Repository<CashTransaction>().AddAsync(transaction);
            await _unitOfWork.SaveChangesAsync();

            custody.CashTransactionID = transaction.CashTransactionID;
            await _unitOfWork.Repository<Custody>().UpdateAsync(custody);
            await _unitOfWork.SaveChangesAsync();

            return custody.CustodyID;
        }
    }

    public record CreateCustodySettlementCommandData
    {
        public int CustodyID { get; set; }
        public int LabID { get; set; }
        public decimal AmountSpent { get; set; }
        public decimal AmountReturned { get; set; }
        public int? ExpenseCategoryID { get; set; }
        public int? CashAccountID { get; set; }
        public DateTime SettlementDate { get; set; } = DateTime.UtcNow;
        public string? Notes { get; set; }
        public int? UserID { get; set; }
    }

    public record CreateCustodySettlementCommand(CreateCustodySettlementCommandData Data) : IRequest<int>;

    public class CreateCustodySettlementCommandHandler : IRequestHandler<CreateCustodySettlementCommand, int>
    {
        private readonly IUnitOfWork _unitOfWork;

        public CreateCustodySettlementCommandHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<int> Handle(CreateCustodySettlementCommand request, CancellationToken cancellationToken)
        {
            var data = request.Data;

            var custody = await _unitOfWork.Repository<Custody>().GetByIdAsync(data.CustodyID);
            if (custody == null || custody.LabID != data.LabID)
                throw new NotFoundException(nameof(Custody), data.CustodyID);
            if (custody.Status == CustodyStatus.Cancelled || custody.Status == CustodyStatus.Closed)
                throw new ValidationException(new[] { "This custody is already closed or cancelled." });
            if (data.AmountSpent < 0 || data.AmountReturned < 0)
                throw new ValidationException(new[] { "Settlement amounts cannot be negative." });
            if (data.AmountSpent == 0 && data.AmountReturned == 0)
                throw new ValidationException(new[] { "A settlement must spend or return an amount." });

            var existing = (await _unitOfWork.Repository<CustodySettlement>()
                .FindAsync(s => s.CustodyID == custody.CustodyID)).ToList();
            var remaining = custody.Amount - existing.Sum(s => s.AmountSpent + s.AmountReturned);

            if (data.AmountSpent + data.AmountReturned > remaining)
                throw new ValidationException(new[]
                {
                    $"Settlement exceeds the remaining custody balance ({remaining:0.00})."
                });

            ExpenseCategory? category = null;
            if (data.AmountSpent > 0)
            {
                if (!data.ExpenseCategoryID.HasValue)
                    throw new ValidationException(new[] { "An expense category is required when spending from custody." });
                category = await _unitOfWork.Repository<ExpenseCategory>().GetByIdAsync(data.ExpenseCategoryID.Value);
                if (category == null || category.LabID != custody.LabID)
                    throw new NotFoundException(nameof(ExpenseCategory), data.ExpenseCategoryID.Value);
            }

            CashAccount? returnAccount = null;
            if (data.AmountReturned > 0)
            {
                var accountId = data.CashAccountID ?? custody.CashAccountID;
                returnAccount = await _unitOfWork.Repository<CashAccount>().GetByIdAsync(accountId);
                if (returnAccount == null || returnAccount.LabID != custody.LabID)
                    throw new NotFoundException(nameof(CashAccount), accountId);
            }

            var settlement = new CustodySettlement
            {
                CustodyID = custody.CustodyID,
                LabID = custody.LabID,
                AmountSpent = data.AmountSpent,
                AmountReturned = data.AmountReturned,
                ExpenseCategoryID = data.AmountSpent > 0 ? data.ExpenseCategoryID : null,
                CashAccountID = returnAccount?.CashAccountID,
                SettlementDate = data.SettlementDate,
                Notes = data.Notes
            };

            await _unitOfWork.Repository<CustodySettlement>().AddAsync(settlement);
            await _unitOfWork.SaveChangesAsync();

            // Returned cash goes back into the ledger.
            if (data.AmountReturned > 0 && returnAccount != null)
            {
                var transaction = new CashTransaction
                {
                    LabID = custody.LabID,
                    CashAccountID = returnAccount.CashAccountID,
                    TransactionDate = data.SettlementDate,
                    Direction = CashDirection.In,
                    Amount = data.AmountReturned,
                    Category = CashTransactionCategory.CustodyReturn,
                    PartyType = custody.EmployeeID.HasValue ? PartyType.Employee : PartyType.Other,
                    PartyID = custody.EmployeeID,
                    Reference = custody.CustodyNumber,
                    Description = $"Custody return {custody.CustodyNumber}",
                    SourceType = "CustodySettlement",
                    SourceID = settlement.SettlementID,
                    CreatedByUserID = data.UserID
                };

                await _unitOfWork.Repository<CashTransaction>().AddAsync(transaction);
                await _unitOfWork.SaveChangesAsync();

                settlement.CashTransactionID = transaction.CashTransactionID;
                await _unitOfWork.Repository<CustodySettlement>().UpdateAsync(settlement);
            }

            // Spent cash becomes an expense linked to the custody, WITHOUT a new cash
            // movement: the money left the account when the custody was created.
            if (data.AmountSpent > 0 && category != null)
            {
                var expenseYear = data.SettlementDate.Year;
                var expenseNumber = await DocumentNumberGenerator.NextAsync(
                    _unitOfWork, custody.LabID, "EXP", $"EXP-{expenseYear}", expenseYear);

                await _unitOfWork.Repository<Expense>().AddAsync(new Expense
                {
                    LabID = custody.LabID,
                    ExpenseNumber = expenseNumber,
                    ExpenseCategoryID = category.ExpenseCategoryID,
                    Amount = data.AmountSpent,
                    CashAccountID = custody.CashAccountID,
                    CustodyID = custody.CustodyID,
                    ExpenseDate = data.SettlementDate,
                    Reference = custody.CustodyNumber,
                    Notes = data.Notes ?? $"Custody settlement {custody.CustodyNumber}",
                    Status = ExpenseStatus.Paid
                });
            }

            var newRemaining = remaining - (data.AmountSpent + data.AmountReturned);
            custody.Status = newRemaining <= 0.0001m ? CustodyStatus.Closed : CustodyStatus.PartiallySettled;
            custody.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.Repository<Custody>().UpdateAsync(custody);
            await _unitOfWork.SaveChangesAsync();

            return settlement.SettlementID;
        }
    }

    public record CancelCustodyCommand(int CustodyID, int LabID, int? UserID = null) : IRequest<bool>;

    public class CancelCustodyCommandHandler : IRequestHandler<CancelCustodyCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;

        public CancelCustodyCommandHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<bool> Handle(CancelCustodyCommand request, CancellationToken cancellationToken)
        {
            var custody = await _unitOfWork.Repository<Custody>().GetByIdAsync(request.CustodyID);
            if (custody == null || custody.LabID != request.LabID)
                throw new NotFoundException(nameof(Custody), request.CustodyID);
            if (custody.Status == CustodyStatus.Cancelled) return false;

            var hasSettlements = await _unitOfWork.Repository<CustodySettlement>()
                .ExistsAsync(s => s.CustodyID == custody.CustodyID);
            if (hasSettlements)
                throw new ValidationException(new[] { "A custody with settlements cannot be cancelled." });

            if (custody.CashTransactionID.HasValue)
            {
                var original = await _unitOfWork.Repository<CashTransaction>()
                    .GetByIdAsync(custody.CashTransactionID.Value);

                if (original != null)
                {
                    await _unitOfWork.Repository<CashTransaction>().AddAsync(new CashTransaction
                    {
                        LabID = original.LabID,
                        CashAccountID = original.CashAccountID,
                        TransactionDate = DateTime.UtcNow,
                        Direction = CashDirection.In,
                        Amount = original.Amount,
                        Category = CashTransactionCategory.Adjustment,
                        PartyType = original.PartyType,
                        PartyID = original.PartyID,
                        PartyName = original.PartyName,
                        Reference = custody.CustodyNumber,
                        Description = $"Cancellation of custody {custody.CustodyNumber}",
                        SourceType = "CustodyCancel",
                        SourceID = custody.CustodyID,
                        CreatedByUserID = request.UserID
                    });
                }
            }

            custody.Status = CustodyStatus.Cancelled;
            custody.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.Repository<Custody>().UpdateAsync(custody);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }

    // ============================ Queries ============================

    public record GetCustodyListQuery(
        int LabID,
        string? Status = null,
        int? EmployeeID = null,
        string? SearchTerm = null,
        int Page = 1,
        int PageSize = 25) : IRequest<IEnumerable<CustodyDto>>;

    public class GetCustodyListQueryHandler : IRequestHandler<GetCustodyListQuery, IEnumerable<CustodyDto>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetCustodyListQueryHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<IEnumerable<CustodyDto>> Handle(GetCustodyListQuery request, CancellationToken cancellationToken)
        {
            var custodies = (await _unitOfWork.Repository<Custody>()
                .FindAsync(c => c.LabID == request.LabID)).ToList();
            IEnumerable<Custody> query = custodies;

            if (!string.IsNullOrWhiteSpace(request.Status) &&
                Enum.TryParse<CustodyStatus>(request.Status, true, out var status))
                query = query.Where(c => c.Status == status);

            if (request.EmployeeID.HasValue)
                query = query.Where(c => c.EmployeeID == request.EmployeeID.Value);

            var employees = await EmployeeNameResolver.GetNamesAsync(_unitOfWork, request.LabID);
            var accounts = (await _unitOfWork.Repository<CashAccount>().GetAllAsync())
                .ToDictionary(a => a.CashAccountID, a => a.Name);
            var settlements = (await _unitOfWork.Repository<CustodySettlement>()
                .FindAsync(s => s.LabID == request.LabID)).ToList();
            var categories = (await _unitOfWork.Repository<ExpenseCategory>().GetAllAsync())
                .ToDictionary(c => c.ExpenseCategoryID, c => c.Name);

            // Search has to run before paging, otherwise only the current page is searched.
            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                var term = request.SearchTerm.Trim().ToLowerInvariant();
                query = query.Where(c =>
                    (c.CustodyNumber ?? string.Empty).ToLowerInvariant().Contains(term) ||
                    (c.Purpose ?? string.Empty).ToLowerInvariant().Contains(term) ||
                    (c.EmployeeID.HasValue && employees.TryGetValue(c.EmployeeID.Value, out var n) &&
                        n.ToLowerInvariant().Contains(term)));
            }

            var pageItems = query
                .OrderByDescending(c => c.CustodyDate)
                .ThenByDescending(c => c.CustodyID)
                .Skip((request.Page - 1) * request.PageSize)
                .Take(request.PageSize)
                .ToList();

            return pageItems.Select(c => MapCustody(c, employees, accounts, settlements, categories)).ToList();
        }

        internal static CustodyDto MapCustody(
            Custody c,
            Dictionary<int, string> employees,
            Dictionary<int, string> accounts,
            List<CustodySettlement> settlements,
            Dictionary<int, string> categories)
        {
            var lines = settlements.Where(s => s.CustodyID == c.CustodyID).ToList();
            var spent = lines.Sum(s => s.AmountSpent);
            var returned = lines.Sum(s => s.AmountReturned);

            return new CustodyDto
            {
                CustodyID = c.CustodyID,
                CustodyNumber = c.CustodyNumber,
                EmployeeID = c.EmployeeID,
                EmployeeName = c.EmployeeID.HasValue && employees.TryGetValue(c.EmployeeID.Value, out var name)
                    ? name
                    : string.Empty,
                Amount = c.Amount,
                Purpose = c.Purpose,
                Status = c.Status.ToString(),
                CashAccountID = c.CashAccountID,
                CashAccountName = accounts.TryGetValue(c.CashAccountID, out var accountName) ? accountName : string.Empty,
                CashTransactionID = c.CashTransactionID,
                CustodyDate = c.CustodyDate.ToString("yyyy-MM-dd"),
                Notes = c.Notes,
                TotalSpent = spent,
                TotalReturned = returned,
                Remaining = c.Status == CustodyStatus.Cancelled ? 0 : c.Amount - spent - returned,
                Settlements = lines
                    .OrderByDescending(s => s.SettlementDate)
                    .Select(s => new CustodySettlementDto
                    {
                        SettlementID = s.SettlementID,
                        CustodyID = s.CustodyID,
                        AmountSpent = s.AmountSpent,
                        AmountReturned = s.AmountReturned,
                        ExpenseCategoryID = s.ExpenseCategoryID,
                        ExpenseCategoryName = s.ExpenseCategoryID.HasValue &&
                            categories.TryGetValue(s.ExpenseCategoryID.Value, out var cn) ? cn : null,
                        CashAccountID = s.CashAccountID,
                        CashAccountName = s.CashAccountID.HasValue &&
                            accounts.TryGetValue(s.CashAccountID.Value, out var sn) ? sn : null,
                        CashTransactionID = s.CashTransactionID,
                        SettlementDate = s.SettlementDate.ToString("yyyy-MM-dd"),
                        Notes = s.Notes
                    })
                    .ToList()
            };
        }
    }

    public record GetCustodyByIdQuery(int CustodyID, int LabID) : IRequest<CustodyDto?>;

    public class GetCustodyByIdQueryHandler : IRequestHandler<GetCustodyByIdQuery, CustodyDto?>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetCustodyByIdQueryHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<CustodyDto?> Handle(GetCustodyByIdQuery request, CancellationToken cancellationToken)
        {
            var custody = await _unitOfWork.Repository<Custody>().GetByIdAsync(request.CustodyID);
            if (custody == null || custody.LabID != request.LabID) return null;

            var employees = await EmployeeNameResolver.GetNamesAsync(_unitOfWork, custody.LabID);
            var accounts = (await _unitOfWork.Repository<CashAccount>().GetAllAsync())
                .ToDictionary(a => a.CashAccountID, a => a.Name);
            var settlements = (await _unitOfWork.Repository<CustodySettlement>()
                .FindAsync(s => s.CustodyID == custody.CustodyID)).ToList();
            var categories = (await _unitOfWork.Repository<ExpenseCategory>().GetAllAsync())
                .ToDictionary(c => c.ExpenseCategoryID, c => c.Name);

            return GetCustodyListQueryHandler.MapCustody(custody, employees, accounts, settlements, categories);
        }
    }

    public record GetCustodyEmployeesQuery(int LabID) : IRequest<IEnumerable<CustodyEmployeeDto>>;

    public class GetCustodyEmployeesQueryHandler : IRequestHandler<GetCustodyEmployeesQuery, IEnumerable<CustodyEmployeeDto>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetCustodyEmployeesQueryHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        public async Task<IEnumerable<CustodyEmployeeDto>> Handle(GetCustodyEmployeesQuery request, CancellationToken cancellationToken)
        {
            var names = await EmployeeNameResolver.GetNamesAsync(_unitOfWork, request.LabID);
            return names
                .OrderBy(n => n.Value)
                .Select(n => new CustodyEmployeeDto { EmployeeID = n.Key, EmployeeName = n.Value })
                .ToList();
        }
    }
}
