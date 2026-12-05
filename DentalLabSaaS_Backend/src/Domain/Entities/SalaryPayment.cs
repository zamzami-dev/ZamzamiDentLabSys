using Domain.Enums;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>Payment الرواتب - Employee salary payment.</summary>
    public class SalaryPayment : AuditableEntity, ISoftDelete
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int SalaryPaymentID { get; set; }
        public int LabID { get; set; }
        public string SalaryNumber { get; set; } = string.Empty;
        public int EmployeeID { get; set; }
        public EmployeeType EmployeeType { get; set; } = EmployeeType.Technician;
        public SalaryPaymentType PaymentType { get; set; } = SalaryPaymentType.BaseSalary;
        public int PeriodYear { get; set; }
        public int PeriodMonth { get; set; }
        public decimal BasicSalary { get; set; }
        public decimal Allowances { get; set; }
        public decimal Deductions { get; set; }
        public decimal NetAmount { get; set; }
        public SalaryPaymentStatus Status { get; set; } = SalaryPaymentStatus.Pending;
        public DateTime PaymentDate { get; set; } = DateTime.UtcNow;
        public int CashAccountID { get; set; }
        public int? CashTransactionID { get; set; }
        public string? Notes { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime? DeletedAt { get; set; }

        // Navigation Properties
        public Lab Lab { get; set; } = null!;
        public CashAccount? CashAccount { get; set; }
        public CashTransaction? CashTransaction { get; set; }
    }
}