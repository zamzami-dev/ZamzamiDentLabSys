using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// Join between a rework request and the case stages it reopens.
    /// </summary>
    public class ReworkRequestStep : AuditableEntity
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int ReworkRequestStepID { get; set; }
        public int ReworkID { get; set; }
        public int CaseStepID { get; set; }

        // Navigation Properties
        public ReworkRequest ReworkRequest { get; set; } = null!;
        public CaseStep CaseStep { get; set; } = null!;
    }
}
