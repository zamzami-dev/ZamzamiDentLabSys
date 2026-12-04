using Application.Common.Exceptions;
using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using FluentValidation.Results;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Application.Features.Cash
{
    /// <summary>
    /// Helpers for the single cash ledger. All balances are derived from
    /// <see cref="CashTransaction"/> rows plus each account's opening balance.
    /// </summary>
    public static class CashLedger
    {
        public static decimal CalculateBalance(CashAccount account, IEnumerable<CashTransaction> transactions)
        {
            var inflows = transactions.Where(t => t.Direction == CashDirection.In).Sum(t => t.Amount);
            var outflows = transactions.Where(t => t.Direction == CashDirection.Out).Sum(t => t.Amount);
            return account.OpeningBalance + inflows - outflows;
        }

        public static async Task<Dictionary<int, decimal>> GetBalancesAsync(IUnitOfWork unitOfWork, int labId)
        {
            var accounts = (await unitOfWork.Repository<CashAccount>().FindAsync(a => a.LabID == labId)).ToList();
            var transactions = (await unitOfWork.Repository<CashTransaction>().FindAsync(t => t.LabID == labId)).ToList();

            return accounts.ToDictionary(
                a => a.CashAccountID,
                a => CalculateBalance(a, transactions.Where(t => t.CashAccountID == a.CashAccountID)));
        }

        /// <summary>
        /// Returns the cash account that should receive an invoice payment. When an explicit
        /// account is supplied it must belong to the lab; otherwise cash methods map to the
        /// cash account and every other method maps to the bank account. A default account is
        /// created if the lab has none yet.
        /// </summary>
        public static async Task<CashAccount> ResolvePaymentAccountAsync(
            IUnitOfWork unitOfWork,
            int labId,
            PaymentMethod method,
            int? requestedAccountId)
        {
            var accounts = (await unitOfWork.Repository<CashAccount>()
                .FindAsync(a => a.LabID == labId && a.IsActive)).ToList();

            if (requestedAccountId.HasValue)
            {
                var requested = accounts.FirstOrDefault(a => a.CashAccountID == requestedAccountId.Value);
                if (requested == null)
                {
                    throw new ValidationException(new[]
                    {
                        new ValidationFailure("CashAccountID", "The selected cash account does not belong to this lab.")
                    });
                }
                return requested;
            }

            var type = method == PaymentMethod.Cash ? CashAccountType.Cash : CashAccountType.Bank;
            var account = accounts.FirstOrDefault(a => a.Type == type) ?? accounts.FirstOrDefault();
            if (account != null) return account;

            account = new CashAccount
            {
                LabID = labId,
                Name = type == CashAccountType.Cash ? "Main Cash" : "Main Bank",
                Type = type,
                OpeningBalance = 0,
                IsActive = true
            };
            await unitOfWork.Repository<CashAccount>().AddAsync(account);
            await unitOfWork.SaveChangesAsync();
            return account;
        }
    }
}
