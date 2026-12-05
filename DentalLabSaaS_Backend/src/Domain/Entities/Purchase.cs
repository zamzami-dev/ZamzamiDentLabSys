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
    public class Purchase : AuditableEntity, ISoftDelete
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int PurchaseID { get; set; }
        public int LabID { get; set; }
        public string PurchaseNumber { get; set; } = string.Empty;
        public int SupplierID { get; set; }
        public DateTime PurchaseDate { get; set; } = DateTime.Now;
        public DateTime? DueDate { get; set; }
        public string? InvoiceNumber { get; set; }
        public decimal SubTotal { get; set; } = 0;
        public decimal TaxAmount { get; set; } = 0;
        public decimal TotalAmount => SubTotal + TaxAmount;
        public decimal AmountPaid { get; set; } = 0;
        public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Unpaid;
        public PurchaseStatus Status { get; set; } = PurchaseStatus.Draft;
        public DateTime? ReceivedAt { get; set; }
        public int? ReceivedByUserID { get; set; }
        public string? Notes { get; set; }
        public int? CreatedByUserID { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime? DeletedAt { get; set; }

        // Navigation Properties
        public Lab Lab { get; set; } = null!;
        public Supplier Supplier { get; set; } = null!;
        public ICollection<PurchaseItem> PurchaseItems { get; set; } = new List<PurchaseItem>();
        public ICollection<PurchasePayment> PurchasePayments { get; set; } = new List<PurchasePayment>();
        public ICollection<InventoryMovement> InventoryMovements { get; set; } = new List<InventoryMovement>();
    }
}
