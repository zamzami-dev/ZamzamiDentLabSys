using System;
using System.Collections.Generic;

namespace Application.DTOs
{
    /// <summary>User row returned by the user-management screen.</summary>
    public class UserListDto
    {
        public int UserID { get; set; }
        public string Username { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int RoleId { get; set; }
        public string RoleName { get; set; } = string.Empty;
        public int LabID { get; set; }
        public string LabName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public DateTime? LastLogin { get; set; }
        public DateTime CreatedAt { get; set; }
        public int? LinkedEntityID { get; set; }
        public string? LinkedEntityType { get; set; }
        public decimal MonthlySalary { get; set; }
    }

    /// <summary>Role row, including the permission keys assigned to it.</summary>
    public class RoleDto
    {
        public int RoleID { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public int UserCount { get; set; }
        public List<string> Permissions { get; set; } = new();
    }

    public class PermissionDto
    {
        public string Module { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public string Key { get; set; } = string.Empty;
    }

    public class PermissionGroupDto
    {
        public string Module { get; set; } = string.Empty;
        public List<PermissionDto> Permissions { get; set; } = new();
    }
}
