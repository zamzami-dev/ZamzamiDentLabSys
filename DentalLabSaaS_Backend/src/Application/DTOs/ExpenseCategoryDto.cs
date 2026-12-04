using Domain.Enums;

namespace Application.DTOs
{
    public class ExpenseCategoryDto
    {
        public int ExpenseCategoryID { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public decimal DefaultAmount { get; set; }
        public bool IsActive { get; set; }
    }

    public class ExpenseDto
    {
        public int ExpenseID { get; set; }
        public string Reference { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string Date { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string SupplierName { get; set; } = string.Empty;
        public decimal CurrentBalance { get; set; }
    }
}