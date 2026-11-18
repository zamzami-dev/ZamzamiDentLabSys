using Domain.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// المشتريات - Purchases
    /// </summary>
    public class Purchase : AuditableEntity
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int PurchaseID { get; set; }
        public int LabID { get; set; }
        public int SupplierID { get; set; }
        public DateTime PurchaseDate { get; set; } = DateTime.Now;
        public string? InvoiceNumber { get; set; }
        public decimal SubTotal { get; set; } = 0;
        public decimal TaxAmount { get; set; } = 0;
        public decimal TotalAmount => SubTotal + TaxAmount;
        public decimal AmountPaid { get; set; } = 0;
        public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Unpaid;
        public string? Notes { get; set; }
        public int? CreatedByUserID { get; set; }

        // Navigation Properties
        public Lab Lab { get; set; } = null!;
        public Supplier Supplier { get; set; } = null!;
        public ICollection<PurchaseItem> PurchaseItems { get; set; } = new List<PurchaseItem>();
        public ICollection<InventoryMovement> InventoryMovements { get; set; } = new List<InventoryMovement>();
    }
}
