using Domain.Enums;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// المدفوعات - Payments
    /// </summary>
    public class Payment : AuditableEntity
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int PaymentID { get; set; }
        public int LabID { get; set; }
        public int? InvoiceID { get; set; }
        public DateTime PaymentDate { get; set; } = DateTime.Now;
        public decimal Amount { get; set; }
        public PaymentMethod Method { get; set; } = PaymentMethod.Cash;
        public string? Reference { get; set; }
        public string? Notes { get; set; }
        public int? ReceivedByUserID { get; set; }
        public int? CashAccountID { get; set; }

        // Navigation Properties
        public Lab Lab { get; set; } = null!;
        public Invoice? Invoice { get; set; } = null!;
        public User? ReceivedByUser { get; set; }
        public CashAccount? CashAccount { get; set; }
    }
}
