using Domain.Enums;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>مصروف - Expense record.</summary>
    public class Expense : AuditableEntity, ISoftDelete
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int ExpenseID { get; set; }
        public int LabID { get; set; }
        public string ExpenseNumber { get; set; } = string.Empty;
        public int ExpenseCategoryID { get; set; }
        public int? SupplierID { get; set; }
        public decimal Amount { get; set; }
        public int CashAccountID { get; set; }
        public int? CustodyID { get; set; }
        public DateTime ExpenseDate { get; set; } = DateTime.UtcNow;
        public string? Reference { get; set; }
        public string? Notes { get; set; }
        public ExpenseStatus Status { get; set; } = ExpenseStatus.Pending;
        public bool IsDeleted { get; set; }
        public DateTime? DeletedAt { get; set; }

        // Navigation Properties
        public Lab Lab { get; set; } = null!;
        public ExpenseCategory ExpenseCategory { get; set; } = null!;
        public Supplier? Supplier { get; set; }
        public CashAccount? CashAccount { get; set; }
        public Custody? Custody { get; set; }
    }
}