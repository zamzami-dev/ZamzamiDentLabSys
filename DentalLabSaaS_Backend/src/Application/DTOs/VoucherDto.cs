namespace Application.DTOs
{
    public class VoucherDto
    {
        public int VoucherID { get; set; }
        public string VoucherNumber { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string? Reference { get; set; }
        public string? Description { get; set; }
        public string? Notes { get; set; }
        public string? PartyType { get; set; }
        public int? PartyID { get; set; }
        public string? PartyName { get; set; }
        public int CashAccountID { get; set; }
        public string CashAccountName { get; set; } = string.Empty;
        public int? CashTransactionID { get; set; }
        public string VoucherDate { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
    }
}
