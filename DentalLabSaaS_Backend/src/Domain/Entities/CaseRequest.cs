using Domain.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// طلبات الحالات المقدمة من الأطباء/العيادات - Case Requests
    /// </summary>
    public class CaseRequest : AuditableEntity, ISoftDelete
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int CaseRequestID { get; set; }
        public int LabID { get; set; }
        public string RequestNumber { get; set; } = string.Empty;
        public int ClinicID { get; set; }
        public int DentistID { get; set; }
        public int? PatientID { get; set; }
        public string? PatientNameFree { get; set; }
        public int RequestedByUserID { get; set; }
        public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
        public DateTime DueDate { get; set; }
        public Priority Priority { get; set; } = Priority.Normal;
        public string? ImpressionType { get; set; }
        public string? ClinicalNotes { get; set; }
        public string? SpecialInstructions { get; set; }
        public CaseRequestStatus Status { get; set; } = CaseRequestStatus.Submitted;
        public string? RejectionReason { get; set; }
        public int? ReviewedByUserID { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public int? CaseID { get; set; }
        public bool IsDeleted { get; set; } = false;
        public DateTime? DeletedAt { get; set; }

        // Navigation Properties
        public Lab Lab { get; set; } = null!;
        public Clinic Clinic { get; set; } = null!;
        public Dentist Dentist { get; set; } = null!;
        public Patient? Patient { get; set; }
        public User? RequestedByUser { get; set; }
        public User? ReviewedByUser { get; set; }
        public Case? Case { get; set; }
        public ICollection<CaseRequestItem> Items { get; set; } = new List<CaseRequestItem>();
        public ICollection<CaseRequestAttachment> Attachments { get; set; } = new List<CaseRequestAttachment>();
    }
}
