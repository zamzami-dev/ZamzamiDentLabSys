using Domain.Enums;

namespace Application.DTOs
{
    public class SalaryPaymentDto
    {
        public int SalaryPaymentID { get; set; }
        public string SalaryNumber { get; set; } = string.Empty;
        public int EmployeeID { get; set; }
        public string EmployeeType { get; set; } = string.Empty;
        public string EmployeeName { get; set; } = string.Empty;
        public string PaymentType { get; set; } = string.Empty;
        public int PeriodYear { get; set; }
        public int PeriodMonth { get; set; }
        public decimal BasicSalary { get; set; }
        public decimal Allowances { get; set; }
        public decimal Deductions { get; set; }
        public decimal NetAmount { get; set; }
        public string PaymentDate { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string Notes { get; set; } = string.Empty;
    }

    /// <summary>Selectable employee for the salary module (technician or user).</summary>
    public class SalaryEmployeeDto
    {
        public EmployeeType EmployeeType { get; set; }
        public int EmployeeID { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public decimal MonthlySalary { get; set; }
        public bool IsActive { get; set; }
    }
}
