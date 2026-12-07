using Domain.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// جمهور قاعدة إشعار: الكل، دور محدد، مستخدم محدد، أو صلاحية.
    /// </summary>
    public class NotificationRuleTarget
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int NotificationRuleTargetID { get; set; }
        public int NotificationRuleID { get; set; }
        public NotificationAudienceType TargetType { get; set; }
        public int? RoleID { get; set; }
        public int? UserID { get; set; }
        public string? PermissionKey { get; set; }

        public NotificationRule Rule { get; set; } = null!;
        public Role? Role { get; set; }
        public User? User { get; set; }
    }
}
