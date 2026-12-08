using Domain.Enums;
using System;
using System.Collections.Generic;

namespace Application.DTOs
{
    public class CashAccountDto
    {
        public int CashAccountID { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? NameAr { get; set; }
        public string Type { get; set; } = string.Empty;
        public decimal OpeningBalance { get; set; }
        public decimal CurrentBalance { get; set; }
        public bool IsActive { get; set; }
        public int TransactionCount { get; set; }
    }

    public class CreateCashAccountCommandData
    {
        public string Name { get; set; } = string.Empty;
        public string? NameAr { get; set; }
        public CashAccountType Type { get; set; } = CashAccountType.Cash;
        public decimal OpeningBalance { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class UpdateCashAccountCommandData
    {
        public int CashAccountID { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? NameAr { get; set; }
        public CashAccountType Type { get; set; } = CashAccountType.Cash;
        public decimal OpeningBalance { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class CashTransactionDto
    {
        public int CashTransactionID { get; set; }
        public int CashAccountID { get; set; }
        public string CashAccountName { get; set; } = string.Empty;
        public DateTime TransactionDate { get; set; }
        public string Direction { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string Category { get; set; } = string.Empty;
        public string? PartyType { get; set; }
        public int? PartyID { get; set; }
        public string? PartyName { get; set; }
        public string? Reference { get; set; }
        public string? Description { get; set; }
        public string? SourceType { get; set; }
        public int? SourceID { get; set; }
        public Guid? TransferGroupID { get; set; }
        public int? CreatedByUserID { get; set; }
        public string? CreatedByUserName { get; set; }
    }

    public class CreateTransferCommandData
    {
        public int FromCashAccountID { get; set; }
        public int ToCashAccountID { get; set; }
        public decimal Amount { get; set; }
        public DateTime? Date { get; set; }
        public string? Description { get; set; }
        public string? Reference { get; set; }
    }

    public class CashSummaryDto
    {
        public decimal TotalCash { get; set; }
        public decimal TotalBank { get; set; }
        public decimal Total { get; set; }
        public List<CashAccountDto> Accounts { get; set; } = new();
    }
}
