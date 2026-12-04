using Domain.Enums;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// حركة نقدية - A single cash movement. This is the single source of truth for
    /// every cash/bank balance. Rows are immutable after posting; corrections are made
    /// by adding an opposite <see cref="CashTransactionCategory.Adjustment"/> movement.
    /// </summary>
    public class CashTransaction : AuditableEntity
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int CashTransactionID { get; set; }
        public int LabID { get; set; }
        public int CashAccountID { get; set; }
        public DateTime TransactionDate { get; set; } = DateTime.UtcNow;
        public CashDirection Direction { get; set; }
        public decimal Amount { get; set; }
        public CashTransactionCategory Category { get; set; }

        public PartyType? PartyType { get; set; }
        public int? PartyID { get; set; }
        public string? PartyName { get; set; }

        public string? Reference { get; set; }
        public string? Description { get; set; }

        /// <summary>Document that produced this movement (e.g. "Payment", "Transfer").</summary>
        public string? SourceType { get; set; }
        public int? SourceID { get; set; }

        /// <summary>Groups the two legs of a transfer.</summary>
        public Guid? TransferGroupID { get; set; }

        public int? CreatedByUserID { get; set; }

        // Navigation Properties
        public Lab Lab { get; set; } = null!;
        public CashAccount CashAccount { get; set; } = null!;
        public User? CreatedByUser { get; set; }
    }
}
