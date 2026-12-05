using System.Collections.Generic;

namespace Application.DTOs
{
    public class BalanceSummaryDto
    {
        public decimal TotalReceivables { get; set; }
        public decimal TotalPayables { get; set; }
        public decimal TotalCash { get; set; }
        public decimal TotalBank { get; set; }
        public decimal TotalCashOnHand { get; set; }
        public decimal TotalCustodyOutstanding { get; set; }
        public decimal TotalSalariesDue { get; set; }
        public decimal NetPosition { get; set; }
    }

    public class ClinicBalanceDto
    {
        public int ClinicID { get; set; }
        public string ClinicName { get; set; } = string.Empty;
        public decimal TotalBilled { get; set; }
        public decimal TotalPaid { get; set; }
        public decimal Balance { get; set; }
        public decimal Current { get; set; }
        public decimal Days31To60 { get; set; }
        public decimal Days61To90 { get; set; }
        public decimal Over90 { get; set; }
    }

    public class SupplierBalanceDto
    {
        public int SupplierID { get; set; }
        public string SupplierName { get; set; } = string.Empty;
        public decimal TotalPurchases { get; set; }
        public decimal TotalPaid { get; set; }
        public decimal Balance { get; set; }
        public decimal Current { get; set; }
        public decimal Days31To60 { get; set; }
        public decimal Days61To90 { get; set; }
        public decimal Over90 { get; set; }
    }

    public class CashBalanceDto
    {
        public int CashAccountID { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public decimal OpeningBalance { get; set; }
        public decimal CurrentBalance { get; set; }
    }

    public class CustodyBalanceDto
    {
        public int CustodyID { get; set; }
        public string CustodyNumber { get; set; } = string.Empty;
        public int? EmployeeID { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public decimal TotalSpent { get; set; }
        public decimal TotalReturned { get; set; }
        public decimal Remaining { get; set; }
        public string Status { get; set; } = string.Empty;
        public string CustodyDate { get; set; } = string.Empty;
    }

    public class SalaryBalanceDto
    {
        public int EmployeeID { get; set; }
        public string EmployeeType { get; set; } = string.Empty;
        public string EmployeeName { get; set; } = string.Empty;
        public int PendingCount { get; set; }
        public decimal TotalDue { get; set; }
    }

    public class BalancesOverviewDto
    {
        public BalanceSummaryDto Summary { get; set; } = new();
        public List<ClinicBalanceDto> Clinics { get; set; } = new();
        public List<SupplierBalanceDto> Suppliers { get; set; } = new();
    }
}
