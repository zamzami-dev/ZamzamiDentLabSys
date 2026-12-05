using System.Collections.Generic;

namespace Application.DTOs
{
    public class CustodyDto
    {
        public int CustodyID { get; set; }
        public string CustodyNumber { get; set; } = string.Empty;
        public int? EmployeeID { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string? Purpose { get; set; }
        public string Status { get; set; } = string.Empty;
        public int CashAccountID { get; set; }
        public string CashAccountName { get; set; } = string.Empty;
        public int? CashTransactionID { get; set; }
        public string CustodyDate { get; set; } = string.Empty;
        public string? Notes { get; set; }
        public decimal TotalSpent { get; set; }
        public decimal TotalReturned { get; set; }
        public decimal Remaining { get; set; }
        public List<CustodySettlementDto> Settlements { get; set; } = new();
    }

    public class CustodySettlementDto
    {
        public int SettlementID { get; set; }
        public int CustodyID { get; set; }
        public decimal AmountSpent { get; set; }
        public decimal AmountReturned { get; set; }
        public int? ExpenseCategoryID { get; set; }
        public string? ExpenseCategoryName { get; set; }
        public int? CashAccountID { get; set; }
        public string? CashAccountName { get; set; }
        public int? CashTransactionID { get; set; }
        public string SettlementDate { get; set; } = string.Empty;
        public string? Notes { get; set; }
    }

    public class CustodyEmployeeDto
    {
        public int EmployeeID { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
    }
}
