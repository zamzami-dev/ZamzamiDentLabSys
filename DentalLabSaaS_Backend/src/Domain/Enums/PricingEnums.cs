namespace Domain.Enums
{
    /// <summary>طريقة احتساب أجر الفني: نسبة مئوية أو مبلغ ثابت.</summary>
    public enum WageType
    {
        Percentage = 1,
        FixedAmount = 2
    }

    /// <summary>وحدة القياس: لكل سن أو لكل حالة.</summary>
    public enum PricingUnit
    {
        PerTooth = 1,
        PerCase = 2
    }

    /// <summary>وعاء النسبة: صافي الفاتورة بعد الخصم أو سعر القائمة.</summary>
    public enum PricingBasis
    {
        NetInvoice = 1,
        ListPrice = 2
    }

    /// <summary>حالة ترحيل أجر الفني لحسابه.</summary>
    public enum WageAccrualStatus
    {
        Pending = 1,
        Accrued = 2,
        Reversed = 3
    }
}
