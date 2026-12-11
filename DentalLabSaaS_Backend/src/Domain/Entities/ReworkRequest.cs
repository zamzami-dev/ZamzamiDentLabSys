using Domain.Enums;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// طلبات إعادة العمل - Rework Requests
    /// </summary>
    public class ReworkRequest : AuditableEntity
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int ReworkID { get; set; }
        public int LabID { get; set; }
        public int OriginalCaseID { get; set; }
        public int? NewCaseID { get; set; }
        public int? RequestedByUserID { get; set; }
        public DateTime RequestDate { get; set; } = DateTime.Now;
        public ReworkReason Reason { get; set; } = ReworkReason.Other;
        public FaultSide? FaultSide { get; set; }
        public bool IsCoveredByWarranty { get; set; } = false;
        public decimal ReworkCost { get; set; } = 0;
        public string? Notes { get; set; }
        public ReworkStatus Status { get; set; } = ReworkStatus.Pending;
        /// <summary>Selected stage and every later stage of the same item are reopened.</summary>
        public ReworkScope Scope { get; set; } = ReworkScope.SelectedAndLater;
        public int? ApprovedByUserID { get; set; }
        public DateTime? ApprovedAt { get; set; }
        public string? RejectedReason { get; set; }
        /// <summary>Set when the request originated from a dentist trial change request.</summary>
        public int? SourceTrialID { get; set; }
        public DateTime? DueAt { get; set; }

        // Navigation Properties
        public Lab Lab { get; set; } = null!;
        public Case OriginalCase { get; set; } = null!;
        public Case? NewCase { get; set; }
        public User? RequestedByUser { get; set; }
        public User? ApprovedByUser { get; set; }
        public CaseTrial? SourceTrial { get; set; }
        public ICollection<ReworkRequestStep> Steps { get; set; } = new List<ReworkRequestStep>();
    }
}
