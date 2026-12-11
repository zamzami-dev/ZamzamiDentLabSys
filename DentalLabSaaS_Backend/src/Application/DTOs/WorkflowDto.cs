using System;

namespace Application.DTOs
{
    /// <summary>
    /// A single production stage shown in the technician "My Work" queue.
    /// One row per stage, not per case.
    /// </summary>
    public class MyWorkItemDto
    {
        public int CaseID { get; set; }
        public string CaseNumber { get; set; } = string.Empty;
        public string? PatientName { get; set; }
        public string? PatientNameAr { get; set; }
        public string? ProductName { get; set; }
        public string? ProductNameAr { get; set; }
        public string? ToothNumbers { get; set; }
        public string? ShadeCode { get; set; }
        public string Priority { get; set; } = string.Empty;
        public DateTime DueDate { get; set; }
        public string CaseStatus { get; set; } = string.Empty;

        public int StepID { get; set; }
        public int? ItemID { get; set; }
        public int StageTypeID { get; set; }
        public string StageName { get; set; } = string.Empty;
        public string? StageNameAr { get; set; }
        public string Phase { get; set; } = string.Empty;
        public int SortOrder { get; set; }
        public string Status { get; set; } = string.Empty;
        public int AttemptNumber { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public DateTime? DueAt { get; set; }
        public string? Remarks { get; set; }

        public int? TechnicianID { get; set; }
        public string? TechnicianName { get; set; }
        public string? TechnicianNameAr { get; set; }
        public bool IsAssignedToMe { get; set; }
        public bool CanStart { get; set; }
        public bool IsOverdue { get; set; }

        public bool PreviousStageDone { get; set; }
        public string? PreviousStageName { get; set; }
        public string? PreviousStageNameAr { get; set; }

        public bool TrialRequired { get; set; }
        public string TrialStatus { get; set; } = string.Empty;
        public string? SpecialInstructions { get; set; }
        public string? ClinicalNotes { get; set; }
    }

    public class AssignCaseStepCommandData
    {
        public int TechnicianID { get; set; }
        public DateTime? DueAt { get; set; }
        public string? Remarks { get; set; }
    }

    public class CaseTrialDto
    {
        public int TrialID { get; set; }
        public int CaseID { get; set; }
        public string CaseNumber { get; set; } = string.Empty;
        public int RoundNumber { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime SentAt { get; set; }
        public int? SentByUserID { get; set; }
        public string? SentByUserName { get; set; }
        public DateTime? ResponseDueAt { get; set; }
        public DateTime? DecisionAt { get; set; }
        public int? DecisionByUserID { get; set; }
        public string? DecisionByUserName { get; set; }
        public string? DecisionNotes { get; set; }
        public int? ReworkRequestID { get; set; }
        public bool IsOverdue { get; set; }

        public string? PatientName { get; set; }
        public string? PatientNameAr { get; set; }
        public string? ProductName { get; set; }
        public string? ProductNameAr { get; set; }
        public string? ToothNumbers { get; set; }
        public string? ShadeCode { get; set; }
        public string Priority { get; set; } = string.Empty;
    }

    public class CaseEventDto
    {
        public int EventID { get; set; }
        public int CaseID { get; set; }
        public int? CaseStepID { get; set; }
        public string? StageName { get; set; }
        public string? StageNameAr { get; set; }
        public int? CaseTrialID { get; set; }
        public int? ReworkID { get; set; }
        public string EventType { get; set; } = string.Empty;
        public string? FromStatus { get; set; }
        public string? ToStatus { get; set; }
        public int? PerformedByUserID { get; set; }
        public string? PerformedByUserName { get; set; }
        public DateTime PerformedAt { get; set; }
        public string? Remarks { get; set; }
    }
}
