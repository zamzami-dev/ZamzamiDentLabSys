using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>سند القبض/صرف - Voucher receipt or payment record.</summary>
    public class Voucher : AuditableEntity, ISoftDelete
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int VoucherID { get; set; }
        public int LabID { get; set; }
        public string VoucherNumber { get; set; } = string.Empty;
        public string Type { get; set; } = "Payment"; // Payment/Receipt
        public decimal Amount { get; set; }
        public string? Reference { get; set; }
        public string? Description { get; set; }
        public string? Notes { get; set; }
        public string? PartyType { get; set; } // Clinic/Supplier/Employee/Other
        public int? PartyID { get; set; }
        public string? PartyName { get; set; }
        public int CashAccountID { get; set; }
        public int? CashTransactionID { get; set; }
        public DateTime VoucherDate { get; set; } = DateTime.UtcNow;
        public string Status { get; set; } = "Draft"; // Draft/Posted/Cancelled
        public int? CreatedByUserID { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime? DeletedAt { get; set; }

        // Navigation Properties
        public Lab Lab { get; set; } = null!;
        public CashAccount? CashAccount { get; set; }
        public CashTransaction? CashTransaction { get; set; }
    }
}