using Domain.Enums;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>تسوية العهد - Custody settlement (partial or full return).</summary>
    public class CustodySettlement : AuditableEntity
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int SettlementID { get; set; }
        public int CustodyID { get; set; }
        public int LabID { get; set; }
        public decimal AmountSpent { get; set; }
        public decimal AmountReturned { get; set; }
        public int? ExpenseCategoryID { get; set; }
        public decimal? CashAccountID { get; set; }
        public decimal? CashTransactionID { get; set; }
        public string? Notes { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime SettlementDate { get; set; } = DateTime.UtcNow;

        // Navigation Properties
        public Custody Custody { get; set; } = null!;
        public ExpenseCategory? ExpenseCategory { get; set; }
        public decimal? CashAccountIDNavigation { get; set; }
        public CashTransaction? CashTransaction { get; set; }
    }
}