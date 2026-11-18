using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// بنود الحالة - Case Items
    /// </summary>
    public class CaseItem : AuditableEntity
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int ItemID { get; set; }
        public int? CaseID { get; set; }
        public int ProductID { get; set; }
        public string ToothNumbers { get; set; } = string.Empty;
        public int? ShadeID { get; set; }
        public string? ShadeNote { get; set; }
        public byte Quantity { get; set; } = 1;
        public decimal UnitPrice { get; set; } = 0;
        public decimal LineTotal => Quantity * UnitPrice;
        public string? Notes { get; set; }
        public byte SortOrder { get; set; } = 1;

        // Navigation Properties
        public Case? Case { get; set; } = null!;
        public Product Product { get; set; } = null!;
        public ShadeGuide? Shade { get; set; }
        public ICollection<CaseStep> CaseSteps { get; set; } = new List<CaseStep>();
    }
}
