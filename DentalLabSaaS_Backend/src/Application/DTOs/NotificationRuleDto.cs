using Domain.Enums;
using System.Collections.Generic;

namespace Application.DTOs
{
    public class NotificationRuleDto
    {
        public int NotificationRuleID { get; set; }
        public string Type { get; set; } = string.Empty;
        public string? Name { get; set; }
        public bool IsActive { get; set; }
        public bool InAppEnabled { get; set; }
        public bool EmailEnabled { get; set; }
        public bool SmsEnabled { get; set; }
        public bool WhatsAppEnabled { get; set; }
        public bool IsCritical { get; set; }
        public List<NotificationRuleTargetDto> Targets { get; set; } = new();
    }

    public class NotificationRuleTargetDto
    {
        public string TargetType { get; set; } = string.Empty;
        public int? RoleID { get; set; }
        public int? UserID { get; set; }
        public string? PermissionKey { get; set; }
        public string? DisplayName { get; set; }
    }

    public class NotificationRulePayload
    {
        public NotificationType Type { get; set; }
        public string? Name { get; set; }
        public bool IsActive { get; set; } = true;
        public bool InAppEnabled { get; set; } = true;
        public bool EmailEnabled { get; set; }
        public bool SmsEnabled { get; set; }
        public bool WhatsAppEnabled { get; set; }
        public bool IsCritical { get; set; }
        public List<NotificationRuleTargetPayload> Targets { get; set; } = new();
    }

    public class NotificationRuleTargetPayload
    {
        public NotificationAudienceType TargetType { get; set; }
        public int? RoleID { get; set; }
        public int? UserID { get; set; }
        public string? PermissionKey { get; set; }
    }

    public class NotificationRuleMetaDto
    {
        public List<NotificationRuleRoleDto> Roles { get; set; } = new();
        public List<NotificationRuleUserDto> Users { get; set; } = new();
        public List<string> Permissions { get; set; } = new();
    }

    public class NotificationRuleRoleDto
    {
        public int RoleID { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    public class NotificationRuleUserDto
    {
        public int UserID { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? RoleName { get; set; }
    }
}
