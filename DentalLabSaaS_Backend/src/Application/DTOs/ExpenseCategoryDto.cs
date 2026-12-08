using Domain.Enums;

namespace Application.DTOs
{
    public class ExpenseCategoryDto
    {
        public int ExpenseCategoryID { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? NameAr { get; set; }
        public string Type { get; set; } = string.Empty;
        public decimal DefaultAmount { get; set; }
        public bool IsActive { get; set; }
    }

    public class ExpenseDto
    {
        public int ExpenseID { get; set; }
        public string ExpenseNumber { get; set; } = string.Empty;
        public string Reference { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string Date { get; set; } = string.Empty;
        public int ExpenseCategoryID { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public int? SupplierID { get; set; }
        public string SupplierName { get; set; } = string.Empty;
        public int CashAccountID { get; set; }
        public string CashAccountName { get; set; } = string.Empty;
        public string? Notes { get; set; }
        public decimal CurrentBalance { get; set; }
    }

    public class CreateExpenseCategoryCommandData
    {
        public string Name { get; set; } = string.Empty;
        public string? NameAr { get; set; }
        public Domain.Enums.ExpenseCategoryType Type { get; set; } = Domain.Enums.ExpenseCategoryType.Other;
        public decimal DefaultAmount { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class UpdateExpenseCategoryCommandData : CreateExpenseCategoryCommandData
    {
        public int ExpenseCategoryID { get; set; }
    }

    public class UpdateExpenseCommandData
    {
        public int ExpenseID { get; set; }
        public int LabID { get; set; }
        public string Reference { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public int ExpenseCategoryID { get; set; }
        public int? SupplierID { get; set; }
        public int CashAccountID { get; set; }
        public string? Notes { get; set; }
        public DateTime ExpenseDate { get; set; }
        public int? UserID { get; set; }
    }
}