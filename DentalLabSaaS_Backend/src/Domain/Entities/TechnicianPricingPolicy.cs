using Domain.Enums;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// سياسة تسعير أجر الفني.
    /// التسلسل الهرمي: (فني + نوع تركيبة + مرحلة) ثم (فني + مرحلة) ثم (مرحلة افتراضية).
    /// </summary>
    public class TechnicianPricingPolicy : AuditableEntity, ISoftDelete
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int PolicyID { get; set; }
        public int LabID { get; set; }

        /// <summary>عند تركه فارغًا تكون السياسة افتراضية للمرحلة.</summary>
        public int? TechnicianID { get; set; }

        /// <summary>عند تركه فارغًا تُطبق السياسة على كل أنواع التركيبات.</summary>
        public int? CaseTypeID { get; set; }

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
        public CaseType? CaseType { get; set; }
        public WorkStageType StageType { get; set; } = null!;
    }
}
