using Domain.Enums;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// أنواع مراحل العمل - Work Stage Types
    /// </summary>
    public class WorkStageType : AuditableEntity
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int StageTypeID { get; set; }
        public int LabID { get; set; }
        public string StageName { get; set; } = string.Empty;
        public string? StageNameAr { get; set; }
        public short? DefaultDuration { get; set; } = 60;
        public byte SortOrder { get; set; } = 1;
        public bool IsQCStage { get; set; } = false;
        /// <summary>Any = no trial gate, PreTrial = required before trial, PostTrial = only after approval.</summary>
        public StagePhase Phase { get; set; } = StagePhase.Any;

        // Navigation Properties
        public Lab Lab { get; set; } = null!;
        public ICollection<CaseStep> CaseSteps { get; set; } = new List<CaseStep>();
    }
}
