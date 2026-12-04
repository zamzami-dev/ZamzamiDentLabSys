using Domain.Enums;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>Payment المورد - Payment to supplier from purchase.</summary>
    public class PurchasePayment : AuditableEntity, ISoftDelete
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int PurchasePaymentID { get; set; }
        public int PurchaseID { get; set; }
        public int LabID { get; set; }
        public decimal Amount { get; set; }
        public int Method { get; set; } // PaymentMethod enum
        public string? Reference { get; set; }
        public decimal CashAccountID { get; set; }
        public decimal? CashTransactionID { get; set; }
        public DateTime PaymentDate { get; set; } = DateTime.UtcNow;
        public bool IsDeleted { get; set; }
        public DateTime? DeletedAt { get; set; }

        // Navigation Properties
        public Lab Lab { get; set; } = null!;
        public decimal? CashAccountIDNavigation { get; set; }
        public CashAccount? CashAccount { get; set; }
        public CashTransaction? CashTransaction { get; set; }
    }
}