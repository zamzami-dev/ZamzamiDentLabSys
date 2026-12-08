using System;
using System.Collections.Generic;

namespace Application.DTOs
{
    public class CaseTypeDto
    {
        public int CaseTypeID { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? NameAr { get; set; }
        public string? Code { get; set; }
        public string? Description { get; set; }
        public bool IsActive { get; set; }
        public int CaseCount { get; set; }
    }

    public class CaseTypePayload
    {
        public string Name { get; set; } = string.Empty;
        public string? NameAr { get; set; }
        public string? Code { get; set; }
        public string? Description { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class TechnicianPricingPolicyDto
    {
        public int PolicyID { get; set; }
        public int? TechnicianID { get; set; }
        public string? TechnicianName { get; set; }
        public int? ProductCategoryID { get; set; }
        public string? ProductCategoryName { get; set; }
        public int? ProductID { get; set; }
        public string? ProductName { get; set; }
        public int StageTypeID { get; set; }
        public string StageName { get; set; } = string.Empty;
        public string WageType { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public string Basis { get; set; } = string.Empty;
        public decimal Rate { get; set; }
        public DateTime? EffectiveFrom { get; set; }
        public DateTime? EffectiveTo { get; set; }
        public bool IsActive { get; set; }
        public string? Notes { get; set; }
        /// <summary>مستوى الأولوية: 1..6 من الأعم إلى الأخص.</summary>
        public int Priority { get; set; }
    }

    public class TechnicianPricingPolicyPayload
    {
        public int? TechnicianID { get; set; }
        public int? ProductCategoryID { get; set; }
        public int? ProductID { get; set; }
        public int StageTypeID { get; set; }
        public Domain.Enums.WageType WageType { get; set; } = Domain.Enums.WageType.Percentage;
        public Domain.Enums.PricingUnit Unit { get; set; } = Domain.Enums.PricingUnit.PerCase;
        public Domain.Enums.PricingBasis Basis { get; set; } = Domain.Enums.PricingBasis.NetInvoice;
        public decimal Rate { get; set; }
        public DateTime? EffectiveFrom { get; set; }
        public DateTime? EffectiveTo { get; set; }
        public bool IsActive { get; set; } = true;
        public string? Notes { get; set; }
    }

    public class PricingPreviewRequest
    {
        public int CaseID { get; set; }
        public int? CaseItemID { get; set; }
        public int TechnicianID { get; set; }
        public int StageTypeID { get; set; }
        public bool IsRework { get; set; }
        public Domain.Enums.FaultSide? FaultSide { get; set; }
        public decimal? ReworkFactor { get; set; }
    }

    public class PricingPreviewDto
    {
        public int? PolicyID { get; set; }
        public string PolicyLevel { get; set; } = string.Empty;
        public int? CaseItemID { get; set; }
        public string? ProductName { get; set; }
        public string? ProductCategoryName { get; set; }
        public string WageType { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public string Basis { get; set; } = string.Empty;
        public decimal BaseAmount { get; set; }
        public decimal Quantity { get; set; }
        public decimal Rate { get; set; }
        public decimal CalculatedAmount { get; set; }
        public decimal ReworkFactor { get; set; }
        public decimal FinalAmount { get; set; }
        public decimal AlreadyAllocated { get; set; }
        public decimal? CaseCap { get; set; }
    }

    public class CaseWageSummaryDto
    {
        public int CaseID { get; set; }
        public decimal? CaseCap { get; set; }
        public decimal PendingTotal { get; set; }
        public decimal AccruedTotal { get; set; }
        public decimal GrandTotal { get; set; }
        public List<CaseStageLogDto> Logs { get; set; } = new();
    }
}
