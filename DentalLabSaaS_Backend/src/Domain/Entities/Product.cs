using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// المنتجات - Products
    /// </summary>
    public class Product : AuditableEntity, ISoftDelete
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int ProductID { get; set; }
        public int? LabID { get; set; }
        public int? CategoryID { get; set; }
        public int? UnitID { get; set; }
        public string ProductCode { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public string? ProductNameAr { get; set; }
        public string? Material { get; set; }
        public decimal BasePrice { get; set; } = 0;
        public byte TurnaroundDays { get; set; } = 3;
        public bool RequiresShade { get; set; } = true;
        public bool IsActive { get; set; } = true;
        public bool IsDeleted { get; set; } = false;
        public DateTime? DeletedAt { get; set; }

        // Navigation Properties
        public Lab? Lab { get; set; } = null!;
        public ProductCategory? Category { get; set; }
        public MeasurementUnit? UnitEntity { get; set; }
        public ICollection<CaseItem> CaseItems { get; set; } = new List<CaseItem>();
        public ICollection<ProductStage> ProductStages { get; set; } = new List<ProductStage>();
        public ICollection<ProductMaterial> ProductMaterials { get; set; } = new List<ProductMaterial>();
        public ICollection<WarrantyPolicy> WarrantyPolicies { get; set; } = new List<WarrantyPolicy>();
    }
}
