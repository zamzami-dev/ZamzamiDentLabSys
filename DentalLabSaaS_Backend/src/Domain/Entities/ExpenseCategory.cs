using Domain.Enums;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>تصنيف مصروف - Expense category for grouping expenses.</summary>
    public class ExpenseCategory : AuditableEntity, ISoftDelete
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int ExpenseCategoryID { get; set; }
        public int LabID { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? NameAr { get; set; }
        public ExpenseCategoryType Type { get; set; } = ExpenseCategoryType.Other;
        public decimal DefaultAmount { get; set; }
        public bool IsActive { get; set; } = true;
        public bool IsDeleted { get; set; }
        public DateTime? DeletedAt { get; set; }

        // Navigation Properties
        public Lab Lab { get; set; } = null!;
        public ICollection<Expense> Expenses { get; set; } = new List<Expense>();
    }
}