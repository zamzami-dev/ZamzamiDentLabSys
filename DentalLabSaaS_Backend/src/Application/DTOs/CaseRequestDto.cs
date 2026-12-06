using Domain.Enums;
using System;
using System.Collections.Generic;

namespace Application.DTOs
{
    public class CaseRequestListDto
    {
        public int CaseRequestID { get; set; }
        public string RequestNumber { get; set; } = string.Empty;
        public string ClinicName { get; set; } = string.Empty;
        public string DentistName { get; set; } = string.Empty;
        public string? PatientName { get; set; }
        public string? ProductName { get; set; }
        public string Status { get; set; } = string.Empty;
        public string Priority { get; set; } = string.Empty;
        public DateTime DueDate { get; set; }
        public DateTime SubmittedAt { get; set; }
        public int ItemCount { get; set; }
        public int AttachmentCount { get; set; }
        public string? RejectionReason { get; set; }
        public int? CaseID { get; set; }
        public string? CaseNumber { get; set; }
    }

    public class CaseRequestDto
    {
        public int CaseRequestID { get; set; }
        public string RequestNumber { get; set; } = string.Empty;
        public int ClinicID { get; set; }
        public string ClinicName { get; set; } = string.Empty;
        public int DentistID { get; set; }
        public string DentistName { get; set; } = string.Empty;
        public int? PatientID { get; set; }
        public string? PatientName { get; set; }
        public string RequestedByName { get; set; } = string.Empty;
        public DateTime SubmittedAt { get; set; }
        public DateTime DueDate { get; set; }
        public string Priority { get; set; } = string.Empty;
        public string? ImpressionType { get; set; }
        public string? ClinicalNotes { get; set; }
        public string? SpecialInstructions { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? RejectionReason { get; set; }
        public string? ReviewedByName { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public int? CaseID { get; set; }
        public string? CaseNumber { get; set; }
        public List<CaseRequestItemDto> Items { get; set; } = new();
        public List<CaseRequestAttachmentDto> Attachments { get; set; } = new();
    }

    public class CaseRequestItemDto
    {
        public int CaseRequestItemID { get; set; }
        public int ProductID { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string ToothNumbers { get; set; } = string.Empty;
        public int? ShadeID { get; set; }
        public string? ShadeCode { get; set; }
        public string? ShadeNote { get; set; }
        public byte Quantity { get; set; }
        public decimal? UnitPrice { get; set; }
        public decimal? LineTotal { get; set; }
        public string? Notes { get; set; }
    }

    public class CaseRequestAttachmentDto
    {
        public int AttachmentID { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public long FileSize { get; set; }
        public string Url { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

    public class CaseRequestAcceptResultDto
    {
        public int CaseID { get; set; }
        public string CaseNumber { get; set; } = string.Empty;
    }

    public class CreateCaseRequestCommandData
    {
        public int? ClinicID { get; set; }
        public int? DentistID { get; set; }
        public int? PatientID { get; set; }
        public string? PatientNameFree { get; set; }
        public DateTime DueDate { get; set; }
        public Priority Priority { get; set; } = Priority.Normal;
        public string? ImpressionType { get; set; }
        public string? ClinicalNotes { get; set; }
        public string? SpecialInstructions { get; set; }
        public List<CreateCaseRequestItemData> Items { get; set; } = new();
    }

    public class CreateCaseRequestItemData
    {
        public int ProductID { get; set; }
        public string ToothNumbers { get; set; } = string.Empty;
        public int? ShadeID { get; set; }
        public string? ShadeNote { get; set; }
        public byte Quantity { get; set; } = 1;
        public decimal? UnitPrice { get; set; }
        public string? Notes { get; set; }
    }

    public class RejectCaseRequestCommandData
    {
        public string Reason { get; set; } = string.Empty;
    }

    public class UpdateCaseStepCommandData
    {
        public int Status { get; set; }
        public int? TechnicianID { get; set; }
        public string? Remarks { get; set; }
        public bool? QCPassed { get; set; }
        public bool IsRework { get; set; }
        public Domain.Enums.FaultSide? FaultSide { get; set; }
        public decimal? ReworkFactor { get; set; }
    }
}
