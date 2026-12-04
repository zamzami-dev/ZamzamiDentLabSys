using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// بنود طلب الحالة - Case Request Items
    /// </summary>
    public class CaseRequestItem : AuditableEntity
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int CaseRequestItemID { get; set; }
        public int CaseRequestID { get; set; }
        public int ProductID { get; set; }
        public string ToothNumbers { get; set; } = string.Empty;
        public int? ShadeID { get; set; }
        public string? ShadeNote { get; set; }
        public byte Quantity { get; set; } = 1;
        public decimal? UnitPrice { get; set; }
        public string? Notes { get; set; }
        public byte SortOrder { get; set; } = 1;

        // Navigation Properties
        public CaseRequest CaseRequest { get; set; } = null!;
        public Product Product { get; set; } = null!;
        public ShadeGuide? Shade { get; set; }
    }
}
