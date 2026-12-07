using Domain.Enums;
using System;
using System.Collections.Generic;

namespace Application.DTOs
{
    public class InvoiceDto
    {
        public int InvoiceID { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public int ClinicID { get; set; }
        public string ClinicName { get; set; } = string.Empty;
        public string? ClinicContactPerson { get; set; }
        public string? ClinicPhone { get; set; }
        public string? ClinicEmail { get; set; }
        public string? ClinicAddress { get; set; }
        public string? ClinicTaxNumber { get; set; }
        public string? Notes { get; set; }
        public DateTime InvoiceDate { get; set; }
        public DateTime DueDate { get; set; }
        public decimal SubTotal { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal AmountPaid { get; set; }
        public decimal Balance { get; set; }
        public string Status { get; set; } = string.Empty;
        public List<InvoiceLineDto> Lines { get; set; } = new();
    }

    public class InvoiceLineDto
    {
        public int LineID { get; set; }
        public string Description { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal DiscountPct { get; set; }
        public decimal LineTotal { get; set; }
    }

    public class CreateInvoiceCommand
    {
        public int ClinicID { get; set; }
        public DateTime DueDate { get; set; }
        public DateTime? PeriodStart { get; set; }
        public DateTime? PeriodEnd { get; set; }
        public decimal DiscountAmount { get; set; } = 0;
        public decimal TaxAmount { get; set; } = 0;
        public string? Notes { get; set; }
        public List<CreateInvoiceLineCommand> Lines { get; set; } = new();
    }

    public class CreateInvoiceLineCommand
    {
        public int? CaseID { get; set; }
        public int? ItemID { get; set; }
        public string Description { get; set; } = string.Empty;
        public decimal Quantity { get; set; } = 1;
        public decimal UnitPrice { get; set; } = 0;
        public decimal DiscountPct { get; set; } = 0;
    }

    public class InvoiceListDto
    {
        public int InvoiceID { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public string ClinicName { get; set; } = string.Empty;
        public DateTime InvoiceDate { get; set; }
        public DateTime DueDate { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal Balance { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    public class PaymentDto
    {
        public int PaymentID { get; set; }
        public DateTime PaymentDate { get; set; }
        public decimal Amount { get; set; }
        public string Method { get; set; } = string.Empty;
        public string? Reference { get; set; }
        public string? Notes { get; set; }
    }

    public class CreatePaymentCommand
    {
        public int InvoiceID { get; set; }
        public decimal Amount { get; set; }
        public PaymentMethod Method { get; set; } = PaymentMethod.Cash;
        public string? Reference { get; set; }
        public string? Notes { get; set; }
        public int? CashAccountID { get; set; }
    }
}