using Domain.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// الحالات وأوامر العمل - Cases / Job Orders
    /// </summary>
    public class Case : AuditableEntity, ISoftDelete
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int CaseID { get; set; }
        public int LabID { get; set; }
        public string CaseNumber { get; set; } = string.Empty;
        public int ClinicID { get; set; }
        public int DentistID { get; set; }
        public int? PatientID { get; set; }
        public string? PatientNameFree { get; set; }
        public DateTime ReceivedDate { get; set; } = DateTime.Now;
        public DateTime? TrialDate { get; set; }
        public DateTime DueDate { get; set; }
        public DateTime? DeliveredDate { get; set; }
        public Priority Priority { get; set; } = Priority.Normal;
        public CaseStatus Status { get; set; } = CaseStatus.Received;
        public string? ClinicalNotes { get; set; }
        public string? SpecialInstructions { get; set; }
        public string? PanImageURL { get; set; }
        public string? ImpressionType { get; set; }
        public decimal TotalPrice { get; set; } = 0;
        public decimal TotalCost { get; set; } = 0;
        public int? CaseTypeID { get; set; }
        /// <summary>سقف أقصى لتراكم أجور الفنيين على هذه الحالة (اختياري).</summary>
        public decimal? TechnicianWageCap { get; set; }
        /// <summary>Whether this case needs a dentist trial before final delivery.</summary>
        public bool TrialRequired { get; set; } = false;
        /// <summary>Current trial lifecycle state; remains NotRequired for legacy cases.</summary>
        public TrialStatus TrialStatus { get; set; } = TrialStatus.NotRequired;
        /// <summary>Highest trial round number created for this case (0 = none yet).</summary>
        public int CurrentTrialRound { get; set; } = 0;
        public decimal ProfitMargin => TotalPrice > 0 ? Math.Round((TotalPrice - TotalCost) / TotalPrice * 100, 2) : 0;
        public int? CreatedByUserID { get; set; }
        public bool IsDeleted { get; set; } = false;
        public DateTime? DeletedAt { get; set; }

        // Navigation Properties
        public Lab Lab { get; set; } = null!;
        public Clinic Clinic { get; set; } = null!;
        public Dentist Dentist { get; set; } = null!;
        public Patient? Patient { get; set; }
        public User? CreatedByUser { get; set; }
        public CaseType? CaseType { get; set; }
        public ICollection<CaseItem> CaseItems { get; set; } = new List<CaseItem>();
        public ICollection<CaseStep> CaseSteps { get; set; } = new List<CaseStep>();
        public ICollection<CaseStageLog> StageLogs { get; set; } = new List<CaseStageLog>();
        public ICollection<InventoryMovement> InventoryMovements { get; set; } = new List<InventoryMovement>();
        public ICollection<ReworkRequest> ReworkRequests { get; set; } = new List<ReworkRequest>();
        public ICollection<CaseTrial> CaseTrials { get; set; } = new List<CaseTrial>();
        public ICollection<CaseEvent> CaseEvents { get; set; } = new List<CaseEvent>();
    }
}
