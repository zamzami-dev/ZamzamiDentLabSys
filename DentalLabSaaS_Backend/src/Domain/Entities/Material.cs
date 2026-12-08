using Domain.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// المواد - Materials
    /// </summary>
    public class Material : AuditableEntity, ISoftDelete
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int MaterialID { get; set; }
        public int LabID { get; set; }
        public int? SupplierID { get; set; }
        public string MaterialName { get; set; } = string.Empty;
        public string? MaterialNameAr { get; set; }
        public MaterialType MaterialType { get; set; } = MaterialType.Other;
        public int? UnitID { get; set; }
        public string Unit { get; set; } = string.Empty;
        public decimal QtyOnHand { get; set; } = 0;
        public decimal MinStockLevel { get; set; } = 0;
        public decimal ReorderQty { get; set; } = 0;
        public decimal UnitCost { get; set; } = 0;
        public bool IsActive { get; set; } = true;
        public DateTime? LastRestockedAt { get; set; }
        public bool IsDeleted { get; set; } = false;
        public DateTime? DeletedAt { get; set; }

        // Navigation Properties
        public Lab Lab { get; set; } = null!;
        public Supplier? Supplier { get; set; }
        public MeasurementUnit? UnitEntity { get; set; }
        public ICollection<InventoryMovement> InventoryMovements { get; set; } = new List<InventoryMovement>();
        public ICollection<ProductMaterial> ProductMaterials { get; set; } = new List<ProductMaterial>();
        public ICollection<PurchaseItem> PurchaseItems { get; set; } = new List<PurchaseItem>();
    }
}
