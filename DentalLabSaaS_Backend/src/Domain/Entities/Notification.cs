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

        // Navigation Properties
        public Lab? Lab { get; set; } = null!;
        public User? User { get; set; }
    }
}
