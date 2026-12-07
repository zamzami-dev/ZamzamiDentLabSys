using Domain.Enums;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// قاعدة إشعار: تحدد نوع الحدث والجمهور المستهدف والقنوات المسموحة.
    /// </summary>
    public class NotificationRule : AuditableEntity
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int NotificationRuleID { get; set; }
        public int LabID { get; set; }
        public NotificationType Type { get; set; }
        public string? Name { get; set; }
        public bool IsActive { get; set; } = true;
        public bool InAppEnabled { get; set; } = true;
        public bool EmailEnabled { get; set; } = false;
        public bool SmsEnabled { get; set; } = false;
        public bool WhatsAppEnabled { get; set; } = false;
        /// <summary>الإشعارات الحرجة تتجاوز كتم المستخدم للقناة داخل التطبيق.</summary>
        public bool IsCritical { get; set; } = false;

        public Lab Lab { get; set; } = null!;
        public ICollection<NotificationRuleTarget> Targets { get; set; } = new List<NotificationRuleTarget>();
    }
}
