using Domain.Enums;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// حركات المخزون - Inventory Movements
    /// </summary>
    public class InventoryMovement : AuditableEntity
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int MovementID { get; set; }
        public int? LabID { get; set; }
        public int MaterialID { get; set; }
        public MovementType MovementType { get; set; } = MovementType.OUT;
        public decimal Qty { get; set; }
        public decimal UnitCost { get; set; } = 0;
        public decimal TotalCost => Qty * UnitCost;
        public DateTime MovementDate { get; set; } = DateTime.Now;
        public int? CaseID { get; set; }
        public int? PurchaseID { get; set; }
        public string? Reference { get; set; }
        public string? Notes { get; set; }
        public int? CreatedByUserID { get; set; }

        // Navigation Properties
        public Lab? Lab { get; set; } = null!;
        public Material Material { get; set; } = null!;
        public Case? Case { get; set; }
        public Purchase? Purchase { get; set; }
        public User? CreatedByUser { get; set; }
    }
}
