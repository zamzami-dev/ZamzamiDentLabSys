using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// أنواع التركيبات - Case Types (Zirconia, PFM, EMax, ...).
    /// </summary>
    public class CaseType : AuditableEntity, ISoftDelete
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int CaseTypeID { get; set; }
        public int LabID { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Code { get; set; }
        public string? Description { get; set; }
        public bool IsActive { get; set; } = true;
        public bool IsDeleted { get; set; } = false;
        public DateTime? DeletedAt { get; set; }

        public Lab Lab { get; set; } = null!;
        public ICollection<Case> Cases { get; set; } = new List<Case>();
        public ICollection<TechnicianPricingPolicy> PricingPolicies { get; set; } = new List<TechnicianPricingPolicy>();
    }
}
