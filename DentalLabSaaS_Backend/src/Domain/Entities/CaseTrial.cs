using Domain.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// One dentist-trial round for a case. The affected items/teeth are kept in
    /// <see cref="Notes"/> as free text; no attachments are stored.
    /// </summary>
    public class CaseTrial : AuditableEntity
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int TrialID { get; set; }
        public int LabID { get; set; }
        public int CaseID { get; set; }
        public int RoundNumber { get; set; }
        public TrialStatus Status { get; set; } = TrialStatus.SentForTrial;
        public DateTime SentAt { get; set; }
        public int? SentByUserID { get; set; }
        public DateTime? ResponseDueAt { get; set; }
        public DateTime? DecisionAt { get; set; }
        public int? DecisionByUserID { get; set; }
        public string? DecisionNotes { get; set; }
        /// <summary>Rework request created automatically when the dentist asks for changes.</summary>
        public int? ReworkRequestID { get; set; }

        // Navigation Properties
        public Lab Lab { get; set; } = null!;
        public Case Case { get; set; } = null!;
        public User? SentByUser { get; set; }
        public User? DecisionByUser { get; set; }
        public ICollection<CaseEvent> CaseEvents { get; set; } = new List<CaseEvent>();
    }
}
