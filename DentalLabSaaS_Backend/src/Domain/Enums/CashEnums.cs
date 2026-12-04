namespace Domain.Enums
{
    /// <summary>نوع حساب الخزينة - Cash account type.</summary>
    public enum CashAccountType
    {
        Cash = 1,
        Bank = 2
    }

    /// <summary>اتجاه الحركة النقدية - Cash movement direction.</summary>
    public enum CashDirection
    {
        In = 1,
        Out = 2
    }

    /// <summary>تصنيف الحركة النقدية - Reason category of a cash movement.</summary>
    public enum CashTransactionCategory
    {
        InvoicePayment = 1,
        PurchasePayment = 2,
        Expense = 3,
        Salary = 4,
        ReceiptVoucher = 5,
        PaymentVoucher = 6,
        CustodyOut = 7,
        CustodyReturn = 8,
        Transfer = 9,
        Adjustment = 10
    }

    /// <summary>نوع الطرف المرتبط بالحركة - Party linked to a cash movement.</summary>
    public enum PartyType
    {
        Clinic = 1,
        Supplier = 2,
        Employee = 3,
        Other = 4
    }
}
