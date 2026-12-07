using Domain.Enums;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// الإشعارات - Notifications
    /// </summary>
    public class Notification : AuditableEntity
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int NotificationID { get; set; }
        public int? LabID { get; set; }
        public int? UserID { get; set; }
        public NotificationType Type { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Body { get; set; }
        public string? RelatedEntity { get; set; }
        public int? RelatedID { get; set; }
        public bool IsRead { get; set; } = false;
        public int? RuleID { get; set; }
        /// <summary>مفتاح قالب قابل للترجمة في الواجهة (مثل caseReady).</summary>
        public string? TemplateKey { get; set; }
        /// <summary>بيانات القالب بصيغة JSON.</summary>
        public string? TemplateData { get; set; }
        /// <summary>مفتاح منع التكرار للأحداث الدورية (CaseDue / InvoiceOverdue).</summary>
        public string? DedupeKey { get; set; }

        // Navigation Properties
        public Lab? Lab { get; set; } = null!;
        public User? User { get; set; }
        public NotificationRule? Rule { get; set; }
    }
}
