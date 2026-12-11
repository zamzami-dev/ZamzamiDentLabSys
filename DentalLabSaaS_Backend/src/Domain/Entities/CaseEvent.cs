using Domain.Enums;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// Unified case timeline: assignment, production, QC, rework and trial events.
    /// </summary>
    public class CaseEvent : AuditableEntity
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int EventID { get; set; }
        public int LabID { get; set; }
        public int CaseID { get; set; }
        public int? CaseStepID { get; set; }
        public int? CaseTrialID { get; set; }
        public int? ReworkID { get; set; }
        public CaseEventType EventType { get; set; }
        public string? FromStatus { get; set; }
        public string? ToStatus { get; set; }
        public int? PerformedByUserID { get; set; }
        public DateTime PerformedAt { get; set; } = DateTime.UtcNow;
        public string? Remarks { get; set; }

        // Navigation Properties
        public Lab Lab { get; set; } = null!;
        public Case Case { get; set; } = null!;
        public CaseStep? CaseStep { get; set; }
        public CaseTrial? CaseTrial { get; set; }
        public ReworkRequest? ReworkRequest { get; set; }
        public User? PerformedByUser { get; set; }
    }
}
