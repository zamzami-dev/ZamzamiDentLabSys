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

    // ---- P0 monitoring reports ----

    public class CaseAgingReportDto
    {
        public CaseAgingKpisDto Kpis { get; set; } = new();
        public List<AgingBucketDto> Buckets { get; set; } = new();
        public List<CaseAgingRowDto> Rows { get; set; } = new();
    }

    public class CaseAgingKpisDto
    {
        public int TotalCases { get; set; }
        public int Wip { get; set; }
        public int Overdue { get; set; }
        public int DueToday { get; set; }
        public int Delivered { get; set; }
        public double AvgAgeDays { get; set; }
        public double AvgOverdueDays { get; set; }
        public double OnTimeRate { get; set; }
    }

    public class AgingBucketDto
    {
        /// <summary>0to3, 4to7, 8to14, 15to30, over30.</summary>
        public string Key { get; set; } = string.Empty;
        public int Count { get; set; }
    }

    public class CaseAgingRowDto
    {
        public int CaseID { get; set; }
        public string CaseNumber { get; set; } = string.Empty;
        public string ClinicName { get; set; } = string.Empty;
        public string DentistName { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string Priority { get; set; } = string.Empty;
        public string CurrentStage { get; set; } = string.Empty;
        public string CurrentTechnician { get; set; } = string.Empty;
        public DateTime ReceivedDate { get; set; }
        public DateTime DueDate { get; set; }
        public DateTime? DeliveredDate { get; set; }
        public int DaysInPipeline { get; set; }
        public int DaysOverdue { get; set; }
    }

    public class ArAgingReportDto
    {
        public ArAgingKpisDto Kpis { get; set; } = new();
        public List<ArAgingRowDto> Rows { get; set; } = new();
    }

    public class ArAgingKpisDto
    {
        public decimal TotalOutstanding { get; set; }
        public decimal OverdueAmount { get; set; }
        public decimal Over90Amount { get; set; }
        public int ClinicsWithBalance { get; set; }
        public double OverdueShare { get; set; }
    }

    public class ArAgingRowDto
    {
        public int ClinicID { get; set; }
        public string ClinicName { get; set; } = string.Empty;
        public decimal Current { get; set; }
        public decimal Days1To30 { get; set; }
        public decimal Days31To60 { get; set; }
        public decimal Days61To90 { get; set; }
        public decimal Over90 { get; set; }
        public decimal TotalOutstanding { get; set; }
        public decimal OverdueAmount { get; set; }
        public DateTime? OldestDueDate { get; set; }
    }

    public class ReworkReportDto
    {
        public ReworkKpisDto Kpis { get; set; } = new();
        public List<ReworkGroupRowDto> Groups { get; set; } = new();
        public List<ReworkRowDto> Rows { get; set; } = new();
    }

    public class ReworkKpisDto
    {
        public int TotalReworks { get; set; }
        public double ReworkRate { get; set; }
        public decimal TotalCost { get; set; }
        public decimal WarrantyCoveredCost { get; set; }
        public int PendingReworks { get; set; }
    }

    public class ReworkGroupRowDto
    {
        public string GroupKey { get; set; } = string.Empty;
        public int Count { get; set; }
        public decimal Cost { get; set; }
        public double Share { get; set; }
    }

    public class ReworkRowDto
    {
        public int ReworkID { get; set; }
        public int CaseID { get; set; }
        public string CaseNumber { get; set; } = string.Empty;
        public string ClinicName { get; set; } = string.Empty;
        public string TechnicianName { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
        public string FaultSide { get; set; } = string.Empty;
        public DateTime RequestDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public decimal ReworkCost { get; set; }
        public bool IsCoveredByWarranty { get; set; }
    }

    public class QcReportDto
    {
        public QcKpisDto Kpis { get; set; } = new();
        public List<QcTechnicianRowDto> Rows { get; set; } = new();
        public List<QcTrendDto> Trend { get; set; } = new();
    }

    public class QcKpisDto
    {
        public int Inspected { get; set; }
        public int Passed { get; set; }
        public int Failed { get; set; }
        public double PassRate { get; set; }
        public double AvgDurationHours { get; set; }
    }

    public class QcTechnicianRowDto
    {
        public int? TechnicianID { get; set; }
        public string TechnicianName { get; set; } = string.Empty;
        public int Inspected { get; set; }
        public int Passed { get; set; }
        public int Failed { get; set; }
        public double PassRate { get; set; }
        public double AvgDurationHours { get; set; }
        public DateTime? LastFailureAt { get; set; }
    }

    public class QcTrendDto
    {
        public string Period { get; set; } = string.Empty;
        public int Inspected { get; set; }
        public int Passed { get; set; }
        public int Failed { get; set; }
        public double PassRate { get; set; }
    }

    public class WorkloadReportDto
    {
        public int TotalOpenSteps { get; set; }
        public int TotalOverdueSteps { get; set; }
        public List<WorkloadRowDto> Rows { get; set; } = new();
    }

    public class WorkloadRowDto
    {
        public int TechnicianID { get; set; }
        public string TechnicianName { get; set; } = string.Empty;
        public string Specialization { get; set; } = string.Empty;
        public int DailyCapacity { get; set; }
        public int OpenSteps { get; set; }
        public int OverdueSteps { get; set; }
        public int DueToday { get; set; }
        public double AvgOpenDays { get; set; }
        public int OldestOpenDays { get; set; }
        public double Utilization { get; set; }
    }

    public class OpsKpiReportDto
    {
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        public int Received { get; set; }
        public int Delivered { get; set; }
        public int Cancelled { get; set; }
        public int Wip { get; set; }
        public int OnTimeDelivered { get; set; }
        public int LateDelivered { get; set; }
        public double OnTimeRate { get; set; }
        public double AvgTurnaroundDays { get; set; }
        public double ReworkRate { get; set; }
        public double QcPassRate { get; set; }
        public double CancellationRate { get; set; }
        public List<OpsKpiTrendDto> Trend { get; set; } = new();
    }

    public class OpsKpiTrendDto
    {
        public string Period { get; set; } = string.Empty;
        public int Received { get; set; }
        public int Delivered { get; set; }
        public double OnTimeRate { get; set; }
        public double AvgTurnaroundDays { get; set; }
    }
}