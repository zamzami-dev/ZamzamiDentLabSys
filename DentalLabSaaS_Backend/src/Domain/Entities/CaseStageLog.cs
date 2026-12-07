using Domain.Enums;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// سجل تنفيذ المرحلة وأجر الفني المحسوب.
    /// يُحفظ المبلغ وقت التنفيذ (Snapshot) حتى لا تؤثر تعديلات السياسات اللاحقة على الحالات السابقة.
    /// </summary>
    public class CaseStageLog : AuditableEntity
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int StageLogID { get; set; }
        public int LabID { get; set; }
        public int CaseID { get; set; }
        public int? CaseStepID { get; set; }
        public int? CaseItemID { get; set; }
        public int StageTypeID { get; set; }
        public int TechnicianID { get; set; }
        /// <summary>بيان تاريخي فقط؛ لم يعد يدخل في حساب الأجر.</summary>
        public int? CaseTypeID { get; set; }
        public int? PolicyID { get; set; }

        // Snapshot of the policy used at execution time.
        public WageType WageType { get; set; }
        public PricingUnit Unit { get; set; }
        public PricingBasis Basis { get; set; }
        public decimal BaseAmount { get; set; }
        public decimal Quantity { get; set; }
        public decimal Rate { get; set; }

        /// <summary>الأجر قبل تطبيق عامل الإعادة.</summary>
        public decimal CalculatedAmount { get; set; }

        public bool IsRework { get; set; } = false;
        public FaultSide? FaultSide { get; set; }

        /// <summary>1 = أجر كامل، 0 = بدون أجر، وأي قيمة بينهما = أجر جزئي.</summary>
        public decimal ReworkFactor { get; set; } = 1m;

        /// <summary>الأجر النهائي بعد عامل الإعادة وحد السقف.</summary>
        public decimal FinalAmount { get; set; }

        public WageAccrualStatus AccrualStatus { get; set; } = WageAccrualStatus.Pending;
        public DateTime? AccruedAt { get; set; }
        public string? Notes { get; set; }

        public Lab Lab { get; set; } = null!;
        public Case Case { get; set; } = null!;
        public CaseStep? CaseStep { get; set; }
        public CaseItem? CaseItem { get; set; }
        public WorkStageType StageType { get; set; } = null!;
        public Technician Technician { get; set; } = null!;
        public CaseType? CaseType { get; set; }
        public TechnicianPricingPolicy? Policy { get; set; }
    }
}
