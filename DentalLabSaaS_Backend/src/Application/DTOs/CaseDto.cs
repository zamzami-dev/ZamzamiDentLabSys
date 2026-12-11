using Domain.Enums;
using System;
using System.Collections.Generic;

namespace Application.DTOs
{
    public class CaseDto
    {
        public int CaseID { get; set; }
        public string CaseNumber { get; set; } = string.Empty;
        public int ClinicID { get; set; }
        public int DentistID { get; set; }
        public int? PatientID { get; set; }
        public string? PatientNameFree { get; set; }
        public string ClinicName { get; set; } = string.Empty;
        public string? ClinicNameAr { get; set; }
        public string DentistName { get; set; } = string.Empty;
        public string? DentistNameAr { get; set; }
        public string? PatientName { get; set; }
        public string? PatientNameAr { get; set; }
        public DateTime ReceivedDate { get; set; }
        public DateTime? TrialDate { get; set; }
        public DateTime DueDate { get; set; }
        public DateTime? DeliveredDate { get; set; }
        public string Priority { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string? ClinicalNotes { get; set; }
        public string? SpecialInstructions { get; set; }
        public string? ImpressionType { get; set; }
        public decimal TotalPrice { get; set; }
        public decimal TotalCost { get; set; }
        public decimal ProfitMargin { get; set; }
        public int? CaseTypeID { get; set; }
        public string? CaseTypeName { get; set; }
        public string? CaseTypeNameAr { get; set; }
        public decimal? TechnicianWageCap { get; set; }
        public decimal TechnicianWageTotal { get; set; }
        public decimal TechnicianWageAccrued { get; set; }
        public bool TrialRequired { get; set; }
        public string TrialStatus { get; set; } = string.Empty;
        public int CurrentTrialRound { get; set; }
        public int? CaseRequestID { get; set; }
        public string? RequestNumber { get; set; }
        public List<CaseItemDto> Items { get; set; } = new();
        public List<CaseStepDto> Steps { get; set; } = new();
        public List<CaseStageLogDto> StageLogs { get; set; } = new();
        public List<CaseTrialDto> Trials { get; set; } = new();
        public List<CaseEventDto> Events { get; set; } = new();
    }

    public class CaseItemDto
    {
        public int ItemID { get; set; }
        public int ProductID { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string? ProductNameAr { get; set; }
        public int? CategoryID { get; set; }
        public string? CategoryName { get; set; }
        public string? CategoryNameAr { get; set; }
        public string ToothNumbers { get; set; } = string.Empty;
        public int? ShadeID { get; set; }
        public string? ShadeCode { get; set; }
        public string? ShadeNote { get; set; }
        public byte Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal LineTotal { get; set; }
        public string? Notes { get; set; }
    }

    public class CaseStepDto
    {
        public int StepID { get; set; }
        public int? ItemID { get; set; }
        public int StageTypeID { get; set; }
        public string? ProductName { get; set; }
        public string? ProductNameAr { get; set; }
        public string StageName { get; set; } = string.Empty;
        public string? StageNameAr { get; set; }
        public int? TechnicianID { get; set; }
        public string? TechnicianName { get; set; }
        public string? TechnicianNameAr { get; set; }
        public DateTime? AssignedAt { get; set; }
        public int? AssignedByUserID { get; set; }
        public string? AssignedByName { get; set; }
        public DateTime? DueAt { get; set; }
        public int AttemptNumber { get; set; }
        public int SortOrder { get; set; }
        public string Status { get; set; } = string.Empty;
        public string Phase { get; set; } = string.Empty;
        public DateTime? StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public int? DurationMinutes { get; set; }
        public decimal LaborCost { get; set; }
        public bool? QCPassed { get; set; }
        public bool IsQCStage { get; set; }
        public string? Remarks { get; set; }
    }

    public class CreateCaseCommand
    {
        public int ClinicID { get; set; }
        public int DentistID { get; set; }
        public int? PatientID { get; set; }
        public string? PatientNameFree { get; set; }
        public DateTime? ReceivedDate { get; set; }
        public DateTime? TrialDate { get; set; }
        public DateTime DueDate { get; set; }
        public Priority Priority { get; set; } = Priority.Normal;
        public string? ClinicalNotes { get; set; }
        public string? SpecialInstructions { get; set; }
        public string? ImpressionType { get; set; }
        public int? CaseTypeID { get; set; }
        public decimal? TechnicianWageCap { get; set; }
        public List<CreateCaseItemCommand> Items { get; set; } = new();
    }

    public class CreateCaseItemCommand
    {
        public int ProductID { get; set; }
        public string ToothNumbers { get; set; } = string.Empty;
        public int? ShadeID { get; set; }
        public string? ShadeNote { get; set; }
        public byte Quantity { get; set; } = 1;
        public decimal UnitPrice { get; set; }
        public string? Notes { get; set; }
    }

    public class UpdateCaseStatusCommand
    {
        public UpdateCaseStatusCommand() { }

        public UpdateCaseStatusCommand(int id, CaseStatus status, string? remarks)
        {
            Id = id;
            Status1 = status;
            Remarks = remarks;
            CaseID = id;
            Status = status;
        }

        public int CaseID { get; set; }
        public CaseStatus Status { get; set; }
        public string? Remarks { get; set; }
        public int Id { get; }
        public CaseStatus Status1 { get; }
    }

    public class CaseListDto
    {
        public int CaseID { get; set; }
        public string CaseNumber { get; set; } = string.Empty;
        public string ClinicName { get; set; } = string.Empty;
        public string? ClinicNameAr { get; set; }
        public string DentistName { get; set; } = string.Empty;
        public string? DentistNameAr { get; set; }
        public string? PatientName { get; set; }
        public string? PatientNameAr { get; set; }
        public string? ProductName { get; set; }
        public string? ProductNameAr { get; set; }
        public string Status { get; set; } = string.Empty;
        public string Priority { get; set; } = string.Empty;
        public DateTime ReceivedDate { get; set; }
        public DateTime? TrialDate { get; set; }
        public DateTime DueDate { get; set; }
        public DateTime? DeliveredDate { get; set; }
        public int ItemCount { get; set; }
        public decimal TotalPrice { get; set; }
    }

    public class CaseDashboardDto
    {
        public int TotalCases { get; set; }
        public int PendingCases { get; set; }
        public int InProgressCases { get; set; }
        public int ReadyCases { get; set; }
        public int OverdueCases { get; set; }
        public decimal TodayRevenue { get; set; }
        public List<CaseListDto> RecentCases { get; set; } = new();
    }

    public class CaseStageLogDto
    {
        public int StageLogID { get; set; }
        public int? CaseStepID { get; set; }
        public int? CaseItemID { get; set; }
        public string? ProductName { get; set; }
        public string? ProductNameAr { get; set; }
        public int StageTypeID { get; set; }
        public string StageName { get; set; } = string.Empty;
        public string? StageNameAr { get; set; }
        public int TechnicianID { get; set; }
        public string TechnicianName { get; set; } = string.Empty;
        public string? TechnicianNameAr { get; set; }
        public int? CaseTypeID { get; set; }
        public int? PolicyID { get; set; }
        public string WageType { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public string Basis { get; set; } = string.Empty;
        public decimal BaseAmount { get; set; }
        public decimal Quantity { get; set; }
        public decimal Rate { get; set; }
        public decimal CalculatedAmount { get; set; }
        public bool IsRework { get; set; }
        public string? FaultSide { get; set; }
        public decimal ReworkFactor { get; set; }
        public decimal FinalAmount { get; set; }
        public string AccrualStatus { get; set; } = string.Empty;
        public System.DateTime? AccruedAt { get; set; }
    }
}