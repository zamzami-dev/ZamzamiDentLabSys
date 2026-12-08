using Application.DTOs;
using Application.Features.Cases.Queries;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Cash.Queries
{
    public record GetCashAccountsQuery(int LabID, bool ActiveOnly = false) : IRequest<List<CashAccountDto>>;

    public class GetCashAccountsQueryHandler : IRequestHandler<GetCashAccountsQuery, List<CashAccountDto>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetCashAccountsQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<List<CashAccountDto>> Handle(GetCashAccountsQuery request, CancellationToken cancellationToken)
        {
            var accounts = (await _unitOfWork.Repository<CashAccount>()
                .FindAsync(a => a.LabID == request.LabID)).ToList();

            if (request.ActiveOnly)
                accounts = accounts.Where(a => a.IsActive).ToList();

            var transactions = (await _unitOfWork.Repository<CashTransaction>()
                .FindAsync(t => t.LabID == request.LabID)).ToList();

            return accounts
                .OrderBy(a => a.Type)
                .ThenBy(a => a.Name)
                .Select(a =>
                {
                    var accountTransactions = transactions.Where(t => t.CashAccountID == a.CashAccountID).ToList();
                    return new CashAccountDto
                    {
                        CashAccountID = a.CashAccountID,
                        Name = a.Name,
                        NameAr = a.NameAr,
                        Type = a.Type.ToString(),
                        OpeningBalance = a.OpeningBalance,
                        CurrentBalance = CashLedger.CalculateBalance(a, accountTransactions),
                        IsActive = a.IsActive,
                        TransactionCount = accountTransactions.Count
                    };
                })
                .ToList();
        }
    }

    public record GetCashTransactionsQuery(
        int LabID,
        int? AccountID = null,
        string? Category = null,
        DateTime? From = null,
        DateTime? To = null,
        string? SearchTerm = null,
        int Page = 1,
        int PageSize = 25)
        : IRequest<PaginatedList<CashTransactionDto>>;

    public class GetCashTransactionsQueryHandler : IRequestHandler<GetCashTransactionsQuery, PaginatedList<CashTransactionDto>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetCashTransactionsQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<PaginatedList<CashTransactionDto>> Handle(GetCashTransactionsQuery request, CancellationToken cancellationToken)
        {
            // Load lookup dictionaries outside the expression tree
            var accountNames = (await _unitOfWork.Repository<CashAccount>()
                .FindAsync(a => a.LabID == request.LabID))
                .ToDictionary(a => a.CashAccountID, a => a.Name);

            var userNames = (await _unitOfWork.Repository<User>()
                .FindAsync(u => u.LabID == request.LabID))
                .ToDictionary(u => u.Id, u => u.FullName ?? u.UserName ?? string.Empty);

            // Build base query - project only ID and date fields that EF can translate
            var transactions = (await _unitOfWork.Repository<CashTransaction>()
                .FindAsync(t => t.LabID == request.LabID)).AsEnumerable();

            if (request.AccountID.HasValue)
                transactions = transactions.Where(t => t.CashAccountID == request.AccountID.Value);

            if (!string.IsNullOrWhiteSpace(request.Category) &&
                Enum.TryParse<CashTransactionCategory>(request.Category.Trim(), true, out var category))
                transactions = transactions.Where(t => t.Category == category);

            if (request.From.HasValue)
                transactions = transactions.Where(t => t.TransactionDate >= request.From.Value.Date);

            if (request.To.HasValue)
                transactions = transactions.Where(t => t.TransactionDate < request.To.Value.Date.AddDays(1));

            var items = transactions
                .OrderByDescending(t => t.TransactionDate)
                .ThenByDescending(t => t.CashTransactionID)
                .Select(t => new CashTransactionDto
                {
                    CashTransactionID = t.CashTransactionID,
                    CashAccountID = t.CashAccountID,
                    TransactionDate = t.TransactionDate,
                    Direction = t.Direction.ToString(),
                    Amount = t.Amount,
                    Category = t.Category.ToString(),
                    PartyType = t.PartyType?.ToString(),
                    PartyID = t.PartyID,
                    PartyName = t.PartyName,
                    Reference = t.Reference,
                    Description = t.Description,
                    SourceType = t.SourceType,
                    SourceID = t.SourceID,
                    TransferGroupID = t.TransferGroupID,
                    CreatedByUserID = t.CreatedByUserID
                })
                .ToList();

            // Fill in name fields from pre-loaded dictionaries (in-memory, safe)
            // Initialize these once so the compiler knows they're definitely assigned later.
            string? accountName = null;
            string? userName = null;

            foreach (var item in items)
            {
                if (accountNames.TryGetValue(item.CashAccountID, out var tempAname))
                {
                    accountName = tempAname;
                    item.CashAccountName = accountName;
                }

                if (item.CreatedByUserID.HasValue && userNames.TryGetValue(item.CreatedByUserID.Value, out var tempUname))
                {
                    userName = tempUname;
                    item.CreatedByUserName = userName;
                }
            }

            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                var term = request.SearchTerm.Trim().ToLowerInvariant();
                items = items.Where(t =>
                    t.CashAccountName.ToLowerInvariant().Contains(term)
                    || (t.PartyName?.ToLowerInvariant().Contains(term) ?? false)
                    || (t.Reference?.ToLowerInvariant().Contains(term) ?? false)
                    || (t.Description?.ToLowerInvariant().Contains(term) ?? false)).ToList();
            }

            var page = Math.Max(1, request.Page);
            var pageSize = Math.Clamp(request.PageSize, 1, 200);
            var total = items.Count;
            var paged = items.Skip((page - 1) * pageSize).Take(pageSize).ToList();

            return new PaginatedList<CashTransactionDto>(paged, total, page, pageSize);
        }
    }

    public record GetCashSummaryQuery(int LabID) : IRequest<CashSummaryDto>;

    public class GetCashSummaryQueryHandler : IRequestHandler<GetCashSummaryQuery, CashSummaryDto>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetCashSummaryQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<CashSummaryDto> Handle(GetCashSummaryQuery request, CancellationToken cancellationToken)
        {
            var accounts = (await _unitOfWork.Repository<CashAccount>()
                .FindAsync(a => a.LabID == request.LabID && a.IsActive)).ToList();
            var transactions = (await _unitOfWork.Repository<CashTransaction>()
                .FindAsync(t => t.LabID == request.LabID)).ToList();

            var accountDtos = accounts
                .OrderBy(a => a.Type)
                .ThenBy(a => a.Name)
                .Select(a =>
                {
                    var accountTransactions = transactions.Where(t => t.CashAccountID == a.CashAccountID).ToList();
                    return new CashAccountDto
                    {
                        CashAccountID = a.CashAccountID,
                        Name = a.Name,
                        NameAr = a.NameAr,
                        Type = a.Type.ToString(),
                        OpeningBalance = a.OpeningBalance,
                        CurrentBalance = CashLedger.CalculateBalance(a, accountTransactions),
                        IsActive = a.IsActive,
                        TransactionCount = accountTransactions.Count
                    };
                })
                .ToList();

            return new CashSummaryDto
            {
                TotalCash = accountDtos.Where(a => a.Type == "Cash").Sum(a => a.CurrentBalance),
                TotalBank = accountDtos.Where(a => a.Type == "Bank").Sum(a => a.CurrentBalance),
                Total = accountDtos.Sum(a => a.CurrentBalance),
                Accounts = accountDtos
            };
        }
    }
}