using System;
using System.Collections.Generic;

namespace Application.DTOs
{
    public class PurchaseLineDto
    {
        public int PurchaseItemID { get; set; }
        public int MaterialID { get; set; }
        public string MaterialName { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public decimal Qty { get; set; }
        public decimal UnitCost { get; set; }
        public decimal LineTotal { get; set; }
    }

    public class PurchaseListItemDto
    {
        public int PurchaseID { get; set; }
        public string PurchaseNumber { get; set; } = string.Empty;
        public int SupplierID { get; set; }
        public string SupplierName { get; set; } = string.Empty;
        public string PurchaseDate { get; set; } = string.Empty;
        public string? DueDate { get; set; }
        public string? InvoiceNumber { get; set; }
        public decimal SubTotal { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal AmountPaid { get; set; }
        public decimal Balance { get; set; }
        public string PaymentStatus { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public int ItemCount { get; set; }
    }

    public class PurchaseDetailDto : PurchaseListItemDto
    {
        public string? Notes { get; set; }
        public string? ReceivedAt { get; set; }
        public List<PurchaseLineDto> Items { get; set; } = new();
    }

    public class PurchasePaymentDto
    {
        public int PurchasePaymentID { get; set; }
        public int PurchaseID { get; set; }
        public decimal Amount { get; set; }
        public int Method { get; set; }
        public string? Reference { get; set; }
        public int CashAccountID { get; set; }
        public string CashAccountName { get; set; } = string.Empty;
        public int? CashTransactionID { get; set; }
        public string PaymentDate { get; set; } = string.Empty;
    }

    public class SupplierStatementLineDto
    {
        public int PurchaseID { get; set; }
        public string PurchaseNumber { get; set; } = string.Empty;
        public string PurchaseDate { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
        public decimal AmountPaid { get; set; }
        public decimal Balance { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    public class SupplierStatementDto
    {
        public int SupplierID { get; set; }
        public string SupplierName { get; set; } = string.Empty;
        public decimal TotalPurchases { get; set; }
        public decimal TotalPaid { get; set; }
        public decimal Balance { get; set; }
        public List<SupplierStatementLineDto> Purchases { get; set; } = new();
        public List<PurchasePaymentDto> Payments { get; set; } = new();
    }
}
