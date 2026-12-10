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

    // ---- P1 financial & operational reports ----

    public class ProfitabilityReportDto
    {
        public ProfitabilityKpisDto Kpis { get; set; } = new();
        public List<ProfitabilityGroupRowDto> Groups { get; set; } = new();
        public List<CaseProfitReportDto> Rows { get; set; } = new();
    }

    public class ProfitabilityKpisDto
    {
        public int CaseCount { get; set; }
        public decimal Revenue { get; set; }
        public decimal MaterialCost { get; set; }
        public decimal LaborCost { get; set; }
        public decimal TotalCost { get; set; }
        public decimal Profit { get; set; }
        public double Margin { get; set; }
    }

    public class ProfitabilityGroupRowDto
    {
        public string GroupKey { get; set; } = string.Empty;
        public int CaseCount { get; set; }
        public decimal Revenue { get; set; }
        public decimal MaterialCost { get; set; }
        public decimal LaborCost { get; set; }
        public decimal TotalCost { get; set; }
        public decimal Profit { get; set; }
        public double Margin { get; set; }
    }

    public class ObligationsReportDto
    {
        public DateTime AsOf { get; set; }
        public ObligationsKpisDto Kpis { get; set; } = new();
        public List<ObligationCategoryDto> Categories { get; set; } = new();
        public List<ObligationBucketDto> Buckets { get; set; } = new();
        public List<ObligationRowDto> Rows { get; set; } = new();
    }

    public class ObligationsKpisDto
    {
        public decimal TotalPayables { get; set; }
        public decimal TotalReceivables { get; set; }
        public decimal OverduePayables { get; set; }
        public decimal OverdueReceivables { get; set; }
        public decimal DueNext30Days { get; set; }
    }

    public class ObligationCategoryDto
    {
        public string Category { get; set; } = string.Empty;
        public string Direction { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public int Count { get; set; }
    }

    public class ObligationBucketDto
    {
        public string Key { get; set; } = string.Empty;
        public decimal Payables { get; set; }
        public decimal Receivables { get; set; }
    }

    public class ObligationRowDto
    {
        public string Category { get; set; } = string.Empty;
        public string Direction { get; set; } = string.Empty;
        public string Reference { get; set; } = string.Empty;
        public string PartyName { get; set; } = string.Empty;
        public DateTime? DueDate { get; set; }
        public int DaysOverdue { get; set; }
        public string Bucket { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    public class InventoryUsageReportDto
    {
        public InventoryUsageKpisDto Kpis { get; set; } = new();
        public List<InventoryUsageRowDto> Rows { get; set; } = new();
        public List<InventoryUsageTrendDto> Trend { get; set; } = new();
    }

    public class InventoryUsageKpisDto
    {
        public decimal TotalConsumedCost { get; set; }
        public decimal TotalInQty { get; set; }
        public decimal TotalOutQty { get; set; }
        public int MaterialsTracked { get; set; }
        public int LowStockCount { get; set; }
        public decimal StockValue { get; set; }
    }

    public class InventoryUsageRowDto
    {
        public int MaterialID { get; set; }
        public string MaterialName { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public decimal InQty { get; set; }
        public decimal OutQty { get; set; }
        public decimal ReturnQty { get; set; }
        public decimal ScrapQty { get; set; }
        public decimal AdjustQty { get; set; }
        public decimal ConsumptionCost { get; set; }
        public decimal CurrentQty { get; set; }
        public decimal MinStockLevel { get; set; }
        public bool IsLow { get; set; }
    }

    public class InventoryUsageTrendDto
    {
        public string Period { get; set; } = string.Empty;
        public decimal ConsumptionCost { get; set; }
        public decimal OutQty { get; set; }
    }

    public class ProcurementReportDto
    {
        public ProcurementKpisDto Kpis { get; set; } = new();
        public List<ProcurementSupplierRowDto> Suppliers { get; set; } = new();
        public List<ProcurementTrendDto> Trend { get; set; } = new();
        public List<ProcurementPurchaseRowDto> Rows { get; set; } = new();
    }

    public class ProcurementKpisDto
    {
        public int PurchaseCount { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal Outstanding { get; set; }
        public int OpenCount { get; set; }
        public int OverdueCount { get; set; }
        public double AvgLeadTimeDays { get; set; }
    }

    public class ProcurementSupplierRowDto
    {
        public int SupplierID { get; set; }
        public string SupplierName { get; set; } = string.Empty;
        public int PurchaseCount { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal Outstanding { get; set; }
        public int OpenCount { get; set; }
        public int OverdueCount { get; set; }
        public double AvgLeadTimeDays { get; set; }
    }

    public class ProcurementTrendDto
    {
        public string Period { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
        public int Count { get; set; }
    }

    public class ProcurementPurchaseRowDto
    {
        public int PurchaseID { get; set; }
        public string PurchaseNumber { get; set; } = string.Empty;
        public string SupplierName { get; set; } = string.Empty;
        public DateTime PurchaseDate { get; set; }
        public DateTime? DueDate { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal AmountPaid { get; set; }
        public decimal Balance { get; set; }
        public string Status { get; set; } = string.Empty;
        public string PaymentStatus { get; set; } = string.Empty;
        public DateTime? ReceivedAt { get; set; }
        public int? LeadTimeDays { get; set; }
        public bool IsOverdue { get; set; }
    }

    public class CollectionsReportDto
    {
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        public CollectionsKpisDto Kpis { get; set; } = new();
        public List<CollectionsMethodRowDto> Methods { get; set; } = new();
        public List<CollectionsClinicRowDto> Clinics { get; set; } = new();
        public List<CollectionsTrendDto> Trend { get; set; } = new();
        public List<CollectionRowDto> Rows { get; set; } = new();
    }

    public class CollectionsKpisDto
    {
        public decimal TotalCollected { get; set; }
        public int PaymentCount { get; set; }
        public decimal AvgPayment { get; set; }
        public int ClinicsPaid { get; set; }
        public int MethodsUsed { get; set; }
    }

    public class CollectionsMethodRowDto
    {
        public string Method { get; set; } = string.Empty;
        public int Count { get; set; }
        public decimal Amount { get; set; }
        public double Share { get; set; }
    }

    public class CollectionsClinicRowDto
    {
        public int ClinicID { get; set; }
        public string ClinicName { get; set; } = string.Empty;
        public int Count { get; set; }
        public decimal Amount { get; set; }
    }

    public class CollectionsTrendDto
    {
        public string Period { get; set; } = string.Empty;
        public int Count { get; set; }
        public decimal Amount { get; set; }
    }

    public class CollectionRowDto
    {
        public int PaymentID { get; set; }
        public DateTime PaymentDate { get; set; }
        public string ClinicName { get; set; } = string.Empty;
        public string InvoiceNumber { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string Method { get; set; } = string.Empty;
        public string? Reference { get; set; }
    }

    public class CaseRequestsReportDto
    {
        public CaseRequestsKpisDto Kpis { get; set; } = new();
        public List<CaseRequestTrendDto> Trend { get; set; } = new();
        public List<CaseRequestRowDto> Rows { get; set; } = new();
    }

    public class CaseRequestsKpisDto
    {
        public int TotalRequests { get; set; }
        public int Pending { get; set; }
        public int Accepted { get; set; }
        public int Rejected { get; set; }
        public int Cancelled { get; set; }
        public int Converted { get; set; }
        public double ConversionRate { get; set; }
        public double AvgResponseHours { get; set; }
    }

    public class CaseRequestTrendDto
    {
        public string Period { get; set; } = string.Empty;
        public int Submitted { get; set; }
        public int Accepted { get; set; }
        public int Rejected { get; set; }
    }

    public class CaseRequestRowDto
    {
        public int CaseRequestID { get; set; }
        public string RequestNumber { get; set; } = string.Empty;
        public string ClinicName { get; set; } = string.Empty;
        public string DentistName { get; set; } = string.Empty;
        public DateTime SubmittedAt { get; set; }
        public DateTime DueDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime? ReviewedAt { get; set; }
        public double? ResponseHours { get; set; }
        public bool Converted { get; set; }
        public string? CaseNumber { get; set; }
        public string? RejectionReason { get; set; }
    }

    public class CustodyReportDto
    {
        public DateTime AsOf { get; set; }
        public CustodyKpisDto Kpis { get; set; } = new();
        public List<CustodyRowDto> Rows { get; set; } = new();
    }

    public class CustodyKpisDto
    {
        public int TotalCustodies { get; set; }
        public int OpenCustodies { get; set; }
        public int OverdueSettlements { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal SettledAmount { get; set; }
        public decimal Outstanding { get; set; }
        public decimal OverSettled { get; set; }
    }

    public class CustodyRowDto
    {
        public int CustodyID { get; set; }
        public string CustodyNumber { get; set; } = string.Empty;
        public string HolderName { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public decimal SettledAmount { get; set; }
        public decimal Outstanding { get; set; }
        public DateTime CustodyDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public int DaysOpen { get; set; }
        public DateTime? LastSettlementDate { get; set; }
    }

    // ---- P2 compliance & audit reports ----

    public class AuditReportDto
    {
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        public AuditKpisDto Kpis { get; set; } = new();
        public List<AuditBreakdownDto> Tables { get; set; } = new();
        public List<AuditBreakdownDto> Actions { get; set; } = new();
        public List<AuditUserBreakdownDto> Users { get; set; } = new();
        public List<AuditTrendDto> Trend { get; set; } = new();
        public List<AuditRowDto> Rows { get; set; } = new();
    }

    public class AuditKpisDto
    {
        public int TotalChanges { get; set; }
        public int Inserts { get; set; }
        public int Updates { get; set; }
        public int Deletes { get; set; }
        public int PriceChanges { get; set; }
        public int DistinctUsers { get; set; }
        public int DistinctTables { get; set; }
    }

    public class AuditBreakdownDto
    {
        public string Key { get; set; } = string.Empty;
        public int Count { get; set; }
    }

    public class AuditUserBreakdownDto
    {
        public int? UserID { get; set; }
        public string UserName { get; set; } = string.Empty;
        public int Count { get; set; }
        public int Deletes { get; set; }
    }

    public class AuditTrendDto
    {
        public string Period { get; set; } = string.Empty;
        public int Inserts { get; set; }
        public int Updates { get; set; }
        public int Deletes { get; set; }
    }

    public class AuditRowDto
    {
        public long LogID { get; set; }
        public string TableName { get; set; } = string.Empty;
        public int RecordID { get; set; }
        public string Action { get; set; } = string.Empty;
        public int? ChangedByUserID { get; set; }
        public string? ChangedByUserName { get; set; }
        public DateTime ChangedAt { get; set; }
        public List<string> ChangedFields { get; set; } = new();
        public int FieldCount { get; set; }
        public bool IsPriceChange { get; set; }
        public bool IsDeletion { get; set; }
    }

    public class UserActivityReportDto
    {
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        public UserActivityKpisDto Kpis { get; set; } = new();
        public List<UserActivityRoleRowDto> Roles { get; set; } = new();
        public List<UserActivityTrendDto> Trend { get; set; } = new();
        public List<UserActivityRowDto> Rows { get; set; } = new();
    }

    public class UserActivityKpisDto
    {
        public int TotalUsers { get; set; }
        public int ActiveUsers { get; set; }
        public int InactiveUsers { get; set; }
        public int NeverLoggedIn { get; set; }
        public int LoggedInInPeriod { get; set; }
        public int UsersWithActivity { get; set; }
        public int DormantUsers { get; set; }
        public int AuditEvents { get; set; }
    }

    public class UserActivityRoleRowDto
    {
        public int RoleID { get; set; }
        public string RoleName { get; set; } = string.Empty;
        public int Users { get; set; }
        public int ActiveUsers { get; set; }
        public int AuditEvents { get; set; }
    }

    public class UserActivityTrendDto
    {
        public string Period { get; set; } = string.Empty;
        public int AuditEvents { get; set; }
        public int ActiveUsers { get; set; }
    }

    public class UserActivityRowDto
    {
        public int UserID { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string RoleName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public DateTime? LastLogin { get; set; }
        public DateTime? LastActivityAt { get; set; }
        public int AuditEvents { get; set; }
        public int Sessions { get; set; }
        public int? DaysSinceLogin { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    public class NotificationHealthReportDto
    {
        public DateTime GeneratedAt { get; set; }
        public NotificationHealthKpisDto Kpis { get; set; } = new();
        public List<NotificationTypeRowDto> Types { get; set; } = new();
        public List<NotificationRuleRowDto> Rules { get; set; } = new();
        public List<NotificationHealthTrendDto> Trend { get; set; } = new();
    }

    public class NotificationHealthKpisDto
    {
        public int TotalNotifications { get; set; }
        public int Unread { get; set; }
        public int Read { get; set; }
        public double UnreadRate { get; set; }
        public int Last30Days { get; set; }
        public int StaleUnread { get; set; }
        public int ActiveRules { get; set; }
        public int InactiveRules { get; set; }
        public int RulesWithoutTargets { get; set; }
    }

    public class NotificationTypeRowDto
    {
        public string Type { get; set; } = string.Empty;
        public int Total { get; set; }
        public int Unread { get; set; }
        public int Read { get; set; }
        public DateTime? LastSentAt { get; set; }
    }

    public class NotificationRuleRowDto
    {
        public int RuleID { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public bool IsCritical { get; set; }
        public string Channels { get; set; } = string.Empty;
        public int TargetCount { get; set; }
        public int NotificationCount { get; set; }
        public int UnreadCount { get; set; }
        public DateTime? LastSentAt { get; set; }
    }

    public class NotificationHealthTrendDto
    {
        public string Period { get; set; } = string.Empty;
        public int Sent { get; set; }
        public int Read { get; set; }
    }

    public class DataQualityReportDto
    {
        public DateTime GeneratedAt { get; set; }
        public DataQualityKpisDto Kpis { get; set; } = new();
        public List<DataQualityCheckDto> Checks { get; set; } = new();
        public List<DataQualityIssueDto> Rows { get; set; } = new();
    }

    public class DataQualityKpisDto
    {
        public int TotalIssues { get; set; }
        public int Critical { get; set; }
        public int Warning { get; set; }
        public int Info { get; set; }
        public int PassedChecks { get; set; }
        public int TotalChecks { get; set; }
    }

    public class DataQualityCheckDto
    {
        public string Key { get; set; } = string.Empty;
        public string Severity { get; set; } = string.Empty;
        public int Count { get; set; }
    }

    public class DataQualityIssueDto
    {
        public string Key { get; set; } = string.Empty;
        public string Severity { get; set; } = string.Empty;
        public string Area { get; set; } = string.Empty;
        public string EntityType { get; set; } = string.Empty;
        public int EntityID { get; set; }
        public string Reference { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime? DetectedAt { get; set; }
    }

    public class SalaryAccrualReportDto
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public SalaryAccrualKpisDto Kpis { get; set; } = new();
        public List<SalaryAccrualRowDto> Technicians { get; set; } = new();
        public List<SalaryAccrualTrendDto> Trend { get; set; } = new();
    }

    public class SalaryAccrualKpisDto
    {
        public int LogCount { get; set; }
        public int PendingLogCount { get; set; }
        public int AccruedLogCount { get; set; }
        public decimal PendingAmount { get; set; }
        public decimal AccruedAmount { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal Outstanding { get; set; }
        public int TechnicianCount { get; set; }
    }

    public class SalaryAccrualRowDto
    {
        public int TechnicianID { get; set; }
        public string Name { get; set; } = string.Empty;
        public int LogCount { get; set; }
        public int PendingLogCount { get; set; }
        public decimal PendingAmount { get; set; }
        public decimal AccruedAmount { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal Variance { get; set; }
    }

    public class SalaryAccrualTrendDto
    {
        public string Period { get; set; } = string.Empty;
        public decimal AccruedAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public int LogCount { get; set; }
    }

    public class WarrantyImpactReportDto
    {
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        public WarrantyImpactKpisDto Kpis { get; set; } = new();
        public List<WarrantyPolicyRowDto> Policies { get; set; } = new();
        public List<WarrantyImpactTrendDto> Trend { get; set; } = new();
        public List<WarrantyReworkRowDto> Rows { get; set; } = new();
    }

    public class WarrantyImpactKpisDto
    {
        public int Policies { get; set; }
        public int CoveredReworks { get; set; }
        public int UncoveredReworks { get; set; }
        public double CoverageRate { get; set; }
        public decimal CoveredCost { get; set; }
        public decimal UncoveredCost { get; set; }
        public decimal TotalReworkCost { get; set; }
        public int AffectedCases { get; set; }
    }

    public class WarrantyPolicyRowDto
    {
        public int PolicyID { get; set; }
        public int? ProductID { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public byte WarrantyMonths { get; set; }
        public string? CoverageDetails { get; set; }
        public int ReworkCount { get; set; }
        public int CoveredCount { get; set; }
        public decimal CoveredCost { get; set; }
        public decimal UncoveredCost { get; set; }
    }

    public class WarrantyImpactTrendDto
    {
        public string Period { get; set; } = string.Empty;
        public int Covered { get; set; }
        public int Uncovered { get; set; }
        public decimal CoveredCost { get; set; }
    }

    public class WarrantyReworkRowDto
    {
        public int ReworkID { get; set; }
        public string CaseNumber { get; set; } = string.Empty;
        public string ClinicName { get; set; } = string.Empty;
        public string? ProductName { get; set; }
        public DateTime RequestDate { get; set; }
        public string Reason { get; set; } = string.Empty;
        public string? FaultSide { get; set; }
        public bool IsCoveredByWarranty { get; set; }
        public decimal ReworkCost { get; set; }
        public string Status { get; set; } = string.Empty;
        public byte? WarrantyMonths { get; set; }
    }
}