using System;

namespace Application.DTOs
{
    public class WorkStageDto
    {
        public int StageTypeID { get; set; }
        public string StageName { get; set; } = string.Empty;
        public string? StageNameAr { get; set; }
        public short? DefaultDuration { get; set; }
        public byte SortOrder { get; set; }
        public bool IsQCStage { get; set; }
        public string Phase { get; set; } = string.Empty;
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
        public string? LabNameAr { get; set; }
        public string OwnerName { get; set; } = string.Empty;
        public string? OwnerNameAr { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? Address { get; set; }
        public string? AddressAr { get; set; }
        public string? Country { get; set; }
        public string? CountryAr { get; set; }
        public string? City { get; set; }
        public string? CityAr { get; set; }
        public string Currency { get; set; } = "YER";
        public int TrialSlaDays { get; set; } = 3;
        public string? LogoURL { get; set; }
        public string? PrintHeaderText { get; set; }
        public string? PrintHeaderTextAr { get; set; }
        public string? PrintFooterText { get; set; }
        public string? PrintFooterTextAr { get; set; }
        public bool PrintShowLogo { get; set; }
        public bool PrintShowLabName { get; set; }
        public bool PrintShowAddress { get; set; }
        public bool PrintShowPhone { get; set; }
        public bool PrintShowEmail { get; set; }
        public bool PrintShowDate { get; set; }
        public bool PrintShowUserName { get; set; }
        public bool PrintShowPageNumbers { get; set; }
        public string PrintPaperSize { get; set; } = "A4";
        public string PrintOrientation { get; set; } = "Portrait";
        public string SubscriptionPlan { get; set; } = string.Empty;
        public DateTime? SubscriptionExpiry { get; set; }
        public bool IsActive { get; set; }
    }

    public class UpdateLabSettingsCommand
    {
        public string LabName { get; set; } = string.Empty;
        public string? LabNameAr { get; set; }
        public string OwnerName { get; set; } = string.Empty;
        public string? OwnerNameAr { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? Address { get; set; }
        public string? AddressAr { get; set; }
        public string? Country { get; set; }
        public string? CountryAr { get; set; }
        public string? City { get; set; }
        public string? CityAr { get; set; }
        public string? Currency { get; set; }
        public int TrialSlaDays { get; set; } = 3;
        public string? PrintHeaderText { get; set; }
        public string? PrintHeaderTextAr { get; set; }
        public string? PrintFooterText { get; set; }
        public string? PrintFooterTextAr { get; set; }
        public bool PrintShowLogo { get; set; } = true;
        public bool PrintShowLabName { get; set; } = true;
        public bool PrintShowAddress { get; set; } = true;
        public bool PrintShowPhone { get; set; } = true;
        public bool PrintShowEmail { get; set; } = true;
        public bool PrintShowDate { get; set; } = true;
        public bool PrintShowUserName { get; set; } = true;
        public bool PrintShowPageNumbers { get; set; } = true;
        public string PrintPaperSize { get; set; } = "A4";
        public string PrintOrientation { get; set; } = "Portrait";
    }
}
