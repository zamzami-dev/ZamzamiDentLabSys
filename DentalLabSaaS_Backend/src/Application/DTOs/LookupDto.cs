using System;

namespace Application.DTOs
{
    public class WorkStageDto
    {
        public int StageTypeID { get; set; }
        public string StageName { get; set; } = string.Empty;
        public short? DefaultDuration { get; set; }
        public byte SortOrder { get; set; }
        public bool IsQCStage { get; set; }
    }

    public class PaymentListDto
    {
        public int PaymentID { get; set; }
        public int? InvoiceID { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public string ClinicName { get; set; } = string.Empty;
        public DateTime PaymentDate { get; set; }
        public decimal Amount { get; set; }
        public string Method { get; set; } = string.Empty;
        public string? Reference { get; set; }
        public string? Notes { get; set; }
        public int? CashAccountID { get; set; }
        public string? CashAccountName { get; set; }
    }

    public class LabSettingsDto
    {
        public int LabID { get; set; }
        public string LabCode { get; set; } = string.Empty;
        public string LabName { get; set; } = string.Empty;
        public string OwnerName { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? Address { get; set; }
        public string? Country { get; set; }
        public string? City { get; set; }
        public string Currency { get; set; } = "SAR";
        public string SubscriptionPlan { get; set; } = string.Empty;
        public DateTime? SubscriptionExpiry { get; set; }
        public bool IsActive { get; set; }
    }

    public class UpdateLabSettingsCommand
    {
        public string LabName { get; set; } = string.Empty;
        public string OwnerName { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? Address { get; set; }
        public string? Country { get; set; }
        public string? City { get; set; }
        public string? Currency { get; set; }
    }
}
