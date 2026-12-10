using System;
using System.Collections.Generic;

namespace Application.DTOs
{
    public class TechnicianDto
    {
        public int TechnicianID { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string? FirstNameAr { get; set; }
        public string? LastNameAr { get; set; }
        public string FullName => $"{FirstName} {LastName}";
        public string FullNameAr => $"{FirstNameAr} {LastNameAr}".Trim();
        public string? Specialization { get; set; }
        public decimal HourlyRate { get; set; }
        public decimal MonthlySalary { get; set; }
        public int DailyCapacity { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public bool IsActive { get; set; }
        public DateTime? HiredAt { get; set; }
        public int ActiveCases { get; set; }
        public int TotalCases { get; set; }
    }

    /// <summary>
    /// رصيد أجور الفني المستخرج من سجلات تنفيذ المراحل (CaseStageLog).
    /// لا يُخزَّن شيء؛ يُحسب وقت الطلب من الأجور المرحّلة والمعلّقة وغير الملغاة.
    /// </summary>
    public class TechnicianBalanceDto
    {
        public int TechnicianID { get; set; }
        public string TechnicianName { get; set; } = string.Empty;
        public string? Specialization { get; set; }
        public bool IsActive { get; set; }

        /// <summary>أجور محسوبة بنسبة مئوية من قيمة الحالة.</summary>
        public decimal PercentageAmount { get; set; }
        /// <summary>أجور محسوبة بمبلغ ثابت لكل سن/حالة.</summary>
        public decimal FixedAmount { get; set; }
        /// <summary>أجور لم تُرحَّل بعد (AccrualStatus = Pending).</summary>
        public decimal PendingAmount { get; set; }
        /// <summary>أجور مرحّلة ومستحقة (AccrualStatus = Accrued).</summary>
        public decimal AccruedAmount { get; set; }
        /// <summary>أجور ملغاة للعلم فقط (AccrualStatus = Reversed) ولا تدخل في الرصيد.</summary>
        public decimal ReversedAmount { get; set; }
        /// <summary>الرصيد المستحق = Pending + Accrued.</summary>
        public decimal TotalAmount { get; set; }

        public int StageCount { get; set; }
        public int PendingCount { get; set; }
        public int AccruedCount { get; set; }
        public DateTime? LastAccruedAt { get; set; }
    }

    public class TechnicianStatementLineDto
    {
        public int StageLogID { get; set; }
        public int CaseID { get; set; }
        public string CaseNumber { get; set; } = string.Empty;
        public string ClinicName { get; set; } = string.Empty;
        public string StageName { get; set; } = string.Empty;
        public string? ProductName { get; set; }
        /// <summary>Percentage أو FixedAmount.</summary>
        public string WageType { get; set; } = string.Empty;
        /// <summary>Pending أو Accrued أو Reversed.</summary>
        public string AccrualStatus { get; set; } = string.Empty;
        public decimal Rate { get; set; }
        public decimal BaseAmount { get; set; }
        public decimal Quantity { get; set; }
        public decimal CalculatedAmount { get; set; }
        public decimal ReworkFactor { get; set; }
        public decimal FinalAmount { get; set; }
        public bool IsRework { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? AccruedAt { get; set; }
    }

    public class TechnicianStatementDto
    {
        public int TechnicianID { get; set; }
        public string TechnicianName { get; set; } = string.Empty;
        public string? Specialization { get; set; }
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }

        public decimal PercentageAmount { get; set; }
        public decimal FixedAmount { get; set; }
        public decimal PendingAmount { get; set; }
        public decimal AccruedAmount { get; set; }
        public decimal ReversedAmount { get; set; }
        public decimal TotalAmount { get; set; }
        public int LineCount { get; set; }

        public List<TechnicianStatementLineDto> Lines { get; set; } = new List<TechnicianStatementLineDto>();
    }

    public class TechnicianPerformanceDto
    {
        public int TechnicianID { get; set; }
        public string TechnicianName { get; set; } = string.Empty;
        public string? Specialization { get; set; }
        public int TotalSteps { get; set; }
        public int? TotalMinutes { get; set; }
        public decimal TotalLaborCost { get; set; }
        public double? AvgMinutesPerStep { get; set; }
        public int PassedQC { get; set; }
        public int FailedQC { get; set; }
        public double QCPassRate { get; set; }
    }
}