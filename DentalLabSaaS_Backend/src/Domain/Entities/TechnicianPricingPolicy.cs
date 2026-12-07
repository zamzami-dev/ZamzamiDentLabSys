using Domain.Enums;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// سياسة تسعير أجر الفني.
    /// الأولوية من الأخص إلى الأعم: (فني + منتج + مرحلة) ← (فني + تصنيف + مرحلة) ← (فني + مرحلة)
    /// ← (منتج + مرحلة) ← (تصنيف + مرحلة) ← (المرحلة الافتراضية).
    /// </summary>
    public class TechnicianPricingPolicy : AuditableEntity, ISoftDelete
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int PolicyID { get; set; }
        public int LabID { get; set; }

        /// <summary>عند تركه فارغًا تكون السياسة افتراضية للمرحلة.</summary>
        public int? TechnicianID { get; set; }

        /// <summary>تُحدد هي أو المنتج (وليس الاثنان) لتضييق نطاق السياسة على تصنيف منتجات.</summary>
        public int? ProductCategoryID { get; set; }

        /// <summary>تُحدد هي أو التصنيف (وليس الاثنان) لتضييق نطاق السياسة على منتج واحد.</summary>
        public int? ProductID { get; set; }

        public int StageTypeID { get; set; }

        public WageType WageType { get; set; } = WageType.Percentage;
        public PricingUnit Unit { get; set; } = PricingUnit.PerCase;
        public PricingBasis Basis { get; set; } = PricingBasis.NetInvoice;

        /// <summary>النسبة المئوية (0-100) أو المبلغ الثابت حسب نوع الأجر.</summary>
        public decimal Rate { get; set; }

        public DateTime? EffectiveFrom { get; set; }
        public DateTime? EffectiveTo { get; set; }
        public bool IsActive { get; set; } = true;
        public string? Notes { get; set; }
        public bool IsDeleted { get; set; } = false;
        public DateTime? DeletedAt { get; set; }

        public Lab Lab { get; set; } = null!;
        public Technician? Technician { get; set; }
        public ProductCategory? ProductCategory { get; set; }
        public Product? Product { get; set; }
        public WorkStageType StageType { get; set; } = null!;
    }
}
