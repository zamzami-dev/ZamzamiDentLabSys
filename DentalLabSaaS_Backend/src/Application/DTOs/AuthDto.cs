using Domain.Enums;
using System.Collections.Generic;

namespace Application.DTOs
{
    public class LoginRequest
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public int LabId { get; set; }
    }

    public class LoginResponse
    {
        public string Token { get; set; } = string.Empty;
        public string RefreshToken { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
        public UserDto User { get; set; } = new();
    }

    public class RefreshTokenRequest
    {
        public string RefreshToken { get; set; } = string.Empty;
    }

    public class UserDto
    {
        public int UserID { get; set; }
        public string Username { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int RoleId { get; set; } 
        public string RoleName { get; set; } = string.Empty;
        public int LabID { get; set; }
        public string LabName { get; set; } = string.Empty;
        public int? LinkedEntityID { get; set; }
        public string? LinkedEntityType { get; set; }
        public List<string> Permissions { get; set; } = new();
    }

    public class RegisterUserCommand
    {
        public int LabID { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public UserRole Role { get; set; } = UserRole.Technician;
        public int? LinkedEntityID { get; set; }
        public string? LinkedEntityType { get; set; }
    }

    public class ChangePasswordCommand
    {
        public int UserID { get; set; }
        public string CurrentPassword { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
    }
}