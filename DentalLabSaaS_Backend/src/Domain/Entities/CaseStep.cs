using Domain.Enums;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// مراحل الإنتاج - Production Steps
    /// </summary>
    public class CaseStep : AuditableEntity
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int StepID { get; set; }
        public int? CaseID { get; set; }
        public int? ItemID { get; set; }
        public int StageTypeID { get; set; }
        public int? TechnicianID { get; set; }
        /// <summary>ترتيب المرحلة داخل البند (1-based) لإعادة الترتيب اليدوي.</summary>
        public int SortOrder { get; set; } = 0;
        public StepStatus Status { get; set; } = StepStatus.Pending;
        public DateTime? StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public int? DurationMinutes => StartedAt.HasValue && CompletedAt.HasValue 
            ? (int)(CompletedAt.Value - StartedAt.Value).TotalMinutes 
            : null;
        public decimal LaborCost => StartedAt.HasValue && CompletedAt.HasValue && TechnicianID.HasValue
            ? CalculateLaborCost()
            : 0;
        public bool? QCPassed { get; set; }
        public string? Remarks { get; set; }

        // Navigation Properties
        public Case? Case { get; set; } = null!;

        [ForeignKey(nameof(ItemID))]
        public CaseItem? CaseItem { get; set; }
        public WorkStageType StageType { get; set; } = null!;
        public Technician? Technician { get; set; }
        public ICollection<CaseStageLog> StageLogs { get; set; } = new List<CaseStageLog>();

        private decimal CalculateLaborCost()
        {
            if (Technician?.HourlyRate == null || DurationMinutes == null) return 0;
            return Math.Round((DurationMinutes.Value / 60.0m) * Technician.HourlyRate, 2);
        }
    }
}
