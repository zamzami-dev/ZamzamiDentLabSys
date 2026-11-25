using Domain.Entities;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entities
{
public class InvoiceLine : IEquatable<InvoiceLine>
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int LineID { get; set; }

    [Required]
    public int? InvoiceID { get; set; }

    // حقول تقبل قيمة NULL بناءً على مواصفات الجدول
    public int? CaseID { get; set; }
    public int? ItemID { get; set; }

    [Required]
    [StringLength(300)]
    public string Description { get; set; } = string.Empty;

    [Required]
    [Column(TypeName = "decimal(8, 2)")]
    public decimal Quantity { get; set; } = 1.00m; // القيمة الافتراضية

    [Required]
    [Column(TypeName = "decimal(10, 2)")]
    public decimal UnitPrice { get; set; } = 0.00m; // القيمة الافتراضية

    [Required]
    [Column(TypeName = "decimal(5, 2)")]
    public decimal DiscountPct { get; set; } = 0.00m; // القيمة الافتراضية

    // حقل محسوب ومخزن في قاعدة البيانات (للقراءة فقط في الكود)
    // The initial migration created this as a regular (non-computed) column,
    // so the value is maintained by the application instead of the database.
    [Column(TypeName = "decimal(18, 2)")]
    public decimal LineTotal { get; set; }

    [Required]
    public byte SortOrder { get; set; } = 1; // القيمة الافتراضية (tinyint يقابله byte)

    // --- علاقات الـ Navigation Properties ---

    [ForeignKey(nameof(InvoiceID))]
    public virtual Invoice? Invoice { get; set; } = null!;

    [ForeignKey(nameof(CaseID))]
    public virtual Case? Case { get; set; }

    [ForeignKey(nameof(ItemID))]
    public virtual CaseItem? CaseItem { get; set; }

    // --- دالة المقارنة Equals بناءً على الـ Primary Key ---
    public bool Equals(InvoiceLine? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;
        if (LineID == 0 || other.LineID == 0) return false;
        return LineID == other.LineID;
    }

    public override bool Equals(object? obj) => Equals(obj as InvoiceLine);
    public override int GetHashCode() => LineID == 0 ? base.GetHashCode() : LineID.GetHashCode();
}
}
