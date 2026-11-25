using System;
using System.Collections.Generic;

namespace Application.DTOs
{
    public class DashboardReportDto
    {
        public int TotalCases { get; set; }
        public int NewCasesToday { get; set; }
        public int CompletedCasesToday { get; set; }
        public int PendingCases { get; set; }
        public int InProgressCases { get; set; }
        public int ReadyCases { get; set; }
        public int OverdueCases { get; set; }
        public decimal TodayRevenue { get; set; }
        public decimal MonthRevenue { get; set; }
        public decimal OutstandingBalance { get; set; }
        public decimal TotalInventoryValue { get; set; }
        public int LowStockCount { get; set; }
        public int TotalClinics { get; set; }
        public int TotalDentists { get; set; }
        public int TotalPatients { get; set; }
        public int PendingInvoices { get; set; }
        public int CompletedCases { get; set; }
        public List<StatusCountDto> StatusBreakdown { get; set; } = new();
        public List<CaseListDto> RecentCases { get; set; } = new();
        public List<InvoiceListDto> OverdueInvoices { get; set; } = new();
        public List<StockAlertDto> StockAlerts { get; set; } = new();
    }

    public class StatusCountDto
    {
        public string Status { get; set; } = string.Empty;
        public int Count { get; set; }
    }

    public class RevenueReportDto
    {
        public string Period { get; set; } = string.Empty;
        public decimal Revenue { get; set; }
        public decimal Cost { get; set; }
        public decimal Profit { get; set; }
        public decimal ProfitMargin { get; set; }
        public int CaseCount { get; set; }
    }

    public class ClinicARReportDto
    {
        public int ClinicID { get; set; }
        public string ClinicName { get; set; } = string.Empty;
        public string PaymentTerms { get; set; } = string.Empty;
        public int TotalInvoices { get; set; }
        public decimal TotalBilled { get; set; }
        public decimal TotalPaid { get; set; }
        public decimal OutstandingBalance { get; set; }
        public decimal OverdueAmount { get; set; }
        public DateTime? LatestDueDate { get; set; }
    }

    public class CaseProfitReportDto
    {
        public int CaseID { get; set; }
        public string CaseNumber { get; set; } = string.Empty;
        public string ClinicName { get; set; } = string.Empty;
        public string DentistName { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime ReceivedDate { get; set; }
        public DateTime DueDate { get; set; }
        public decimal TotalPrice { get; set; }
        public decimal MaterialCost { get; set; }
        public decimal LaborCost { get; set; }
        public decimal TotalCost { get; set; }
        public decimal ProfitMargin { get; set; }
    }
}