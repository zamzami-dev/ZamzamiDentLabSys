namespace Domain.Enums
{
    /// <summary>نوع المصروف - Category of expense.</summary>
    public enum ExpenseCategoryType
    {
        Rent = 1,
        Utilities = 2,
        Supplies = 3,
        Travel = 4,
        Equipment = 5,
        Other = 6
    }

    /// <summary>حالة المصروف - Expense status.</summary>
    public enum ExpenseStatus
    {
        Pending = 1,
        Approved = 2,
        Rejected = 3,
        Paid = 4,
        Cancelled = 5
    }

    /// <summary>نوع العهد - Type of custody.</summary>
    public enum CustodyType
    {
        Cash = 1,
        Materials = 2,
        Equipment = 3
    }

    /// <summary>حالة العهد - Custody status.</summary>
    public enum CustodyStatus
    {
        Active = 1,
        Settled = 2,
        Returned = 3
    }

    /// <summary>نوع_payment الموظف - Employee payment type.</summary>
    public enum SalaryPaymentType
    {
        BaseSalary = 1,
        Allowance = 2,
        Deduction = 3,
        Bonus = 4,
        Overtime = 5
    }

    /// <summary>حالة Payment الرواتب - Salary payment status.</summary>
    public enum SalaryPaymentStatus
    {
        Pending = 1,
        Paid = 2,
        Settled = 3,
        Cancelled = 4
    }

    /// <summary>نوع السند - Document type for vouchers.</summary>
    public enum VoucherType
    {
        Receipt = 1,
        Payment = 2
    }

    /// <summary>حالة السند - Voucher status.</summary>
    public enum VoucherStatus
    {
        Draft = 1,
        Posted = 2,
        Cancelled = 3
    }
}