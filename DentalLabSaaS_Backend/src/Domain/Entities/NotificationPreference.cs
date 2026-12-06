using Domain.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>تفضيلات الإشعارات لكل مستخدم.</summary>
    public class NotificationPreference : AuditableEntity
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int NotificationPreferenceID { get; set; }
        public int UserID { get; set; }
        public NotificationType Type { get; set; }
        public bool InAppEnabled { get; set; } = true;
        public bool EmailEnabled { get; set; } = false;

        public User User { get; set; } = null!;
    }
}
