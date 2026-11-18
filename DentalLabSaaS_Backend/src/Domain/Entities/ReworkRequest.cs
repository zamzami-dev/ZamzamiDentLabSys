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
        public int? RequestedBy { get; set; }
        public DateTime RequestDate { get; set; } = DateTime.Now;
        public ReworkReason Reason { get; set; } = ReworkReason.Other;
        public FaultSide? FaultSide { get; set; }
        public bool IsCoveredByWarranty { get; set; } = false;
        public decimal ReworkCost { get; set; } = 0;
        public string? Notes { get; set; }
        public ReworkStatus Status { get; set; } = ReworkStatus.Pending;

        // Navigation Properties
        public Lab Lab { get; set; } = null!;
        public Case OriginalCase { get; set; } = null!;
        public Case? NewCase { get; set; }
        public User? RequestedByUser { get; set; }
    }
}
