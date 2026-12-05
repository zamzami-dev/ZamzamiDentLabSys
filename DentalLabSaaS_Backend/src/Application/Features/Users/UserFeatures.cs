using Application.Common.Exceptions;
using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using FluentValidation.Results;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Users
{
    public record GetUsersListQuery(string? SearchTerm = null) : IRequest<List<UserListDto>>;

    public class GetUsersListQueryHandler : IRequestHandler<GetUsersListQuery, List<UserListDto>>
    {
        private readonly IUserRepository _userRepository;
        private readonly ICurrentUserService _currentUser;

        public GetUsersListQueryHandler(IUserRepository userRepository, ICurrentUserService currentUser)
        {
            _userRepository = userRepository;
            _currentUser = currentUser;
        }

        public async Task<List<UserListDto>> Handle(GetUsersListQuery request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var users = (await _userRepository.GetByLabAsync(labId)).ToList();

            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                var term = request.SearchTerm.Trim().ToLowerInvariant();
                users = users
                    .Where(u => (u.UserName ?? string.Empty).ToLowerInvariant().Contains(term)
                        || u.FullName.ToLowerInvariant().Contains(term)
                        || (u.Email ?? string.Empty).ToLowerInvariant().Contains(term))
                    .ToList();
            }

            return users.Select(u => new UserListDto
            {
                UserID = u.Id,
                Username = u.UserName ?? string.Empty,
                FullName = u.FullName,
                Email = u.Email ?? string.Empty,
                RoleId = u.RoleId,
                RoleName = GetRoleName(u),
                LabID = u.LabID,
                LabName = u.Lab?.LabName ?? string.Empty,
                IsActive = u.IsActive,
                LastLogin = u.LastLogin,
                CreatedAt = u.CreatedAt,
                LinkedEntityID = u.LinkedEntityID,
                LinkedEntityType = u.LinkedEntityType,
                MonthlySalary = u.MonthlySalary
            }).ToList();
        }

        internal static string GetRoleName(User user)
        {
            if (!string.IsNullOrWhiteSpace(user.Role?.Name))
                return user.Role!.Name!;

            return Enum.IsDefined(typeof(UserRole), user.RoleId)
                ? ((UserRole)user.RoleId).ToString()
                : "Unknown";
        }
    }

    public record CreateUserCommand(CreateUserCommandData Data) : IRequest<int>;

    public class CreateUserCommandData
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string? Email { get; set; }
        public int RoleId { get; set; }
        public bool IsActive { get; set; } = true;
        public int? LinkedEntityID { get; set; }
        public string? LinkedEntityType { get; set; }
        public decimal MonthlySalary { get; set; }
    }

    public class CreateUserCommandHandler : IRequestHandler<CreateUserCommand, int>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IUserRepository _userRepository;
        private readonly ICurrentUserService _currentUser;

        public CreateUserCommandHandler(IUnitOfWork unitOfWork, IUserRepository userRepository, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _userRepository = userRepository;
            _currentUser = currentUser;
        }

        public async Task<int> Handle(CreateUserCommand request, CancellationToken cancellationToken)
        {
            var data = request.Data;
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var currentUserId = _currentUser.UserId ?? throw new ForbiddenAccessException();
            var current = await _userRepository.GetByIdWithRoleAsync(currentUserId)
                ?? throw new ForbiddenAccessException();

            var username = (data.Username ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(username))
                throw Validation("Username", "Username is required.");
            if (username.Length > 80)
                throw Validation("Username", "Username cannot exceed 80 characters.");

            if (string.IsNullOrWhiteSpace(data.Password) || data.Password.Length < 6)
                throw Validation("Password", "Password must be at least 6 characters.");

            if (string.IsNullOrWhiteSpace(data.FullName))
                throw Validation("FullName", "Full name is required.");

            if (!await _userRepository.IsUsernameUniqueAsync(labId, username))
                throw Validation("Username", "This username is already taken.");

            var role = await _unitOfWork.Repository<Role>().GetByIdAsync(data.RoleId);
            if (role == null || role.IsDeleted)
                throw Validation("RoleId", "The selected role does not exist.");

            if (IsSysAdminRole(role) && !IsSysAdmin(current))
                throw new ForbiddenAccessException();

            var now = DateTime.UtcNow;
            var email = string.IsNullOrWhiteSpace(data.Email) ? null : data.Email.Trim();

            var user = new User
            {
                LabID = labId,
                UserName = username,
                NormalizedUserName = username.ToUpperInvariant(),
                Email = email,
                NormalizedEmail = email?.ToUpperInvariant(),
                EmailConfirmed = true,
                FullName = data.FullName.Trim(),
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(data.Password),
                SecurityStamp = Guid.NewGuid().ToString(),
                ConcurrencyStamp = Guid.NewGuid().ToString(),
                RoleId = role.Id,
                IsActive = data.IsActive,
                LinkedEntityID = data.LinkedEntityID,
                LinkedEntityType = data.LinkedEntityType,
                MonthlySalary = data.MonthlySalary,
                CreatedAt = now,
                UpdatedAt = now
            };

            await _userRepository.AddAsync(user);
            await _unitOfWork.SaveChangesAsync();
            return user.Id;
        }

        internal static bool IsSysAdminRole(Role role) =>
            string.Equals(role.Name, UserRole.SysAdmin.ToString(), StringComparison.OrdinalIgnoreCase);

        internal static bool IsAdminRole(Role? role) =>
            role != null && (string.Equals(role.Name, UserRole.LabAdmin.ToString(), StringComparison.OrdinalIgnoreCase)
                || IsSysAdminRole(role));

        internal static bool IsSysAdmin(User user) =>
            string.Equals(user.Role?.Name, UserRole.SysAdmin.ToString(), StringComparison.OrdinalIgnoreCase);

        internal static ValidationException Validation(string property, string message) =>
            new(new[] { new ValidationFailure(property, message) });
    }

    public record UpdateUserCommand(UpdateUserCommandData Data) : IRequest<bool>;

    public class UpdateUserCommandData
    {
        public int UserID { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? Email { get; set; }
        public int RoleId { get; set; }
        public bool IsActive { get; set; }
        public string? NewPassword { get; set; }
        public int? LinkedEntityID { get; set; }
        public string? LinkedEntityType { get; set; }
        public decimal MonthlySalary { get; set; }
    }

    public class UpdateUserCommandHandler : IRequestHandler<UpdateUserCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IUserRepository _userRepository;
        private readonly ICurrentUserService _currentUser;

        public UpdateUserCommandHandler(IUnitOfWork unitOfWork, IUserRepository userRepository, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _userRepository = userRepository;
            _currentUser = currentUser;
        }

        public async Task<bool> Handle(UpdateUserCommand request, CancellationToken cancellationToken)
        {
            var data = request.Data;
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var currentUserId = _currentUser.UserId ?? throw new ForbiddenAccessException();

            var target = await _userRepository.GetByIdWithRoleAsync(data.UserID);
            if (target == null || target.LabID != labId)
                throw new NotFoundException(nameof(User), data.UserID);

            var current = await _userRepository.GetByIdWithRoleAsync(currentUserId)
                ?? throw new ForbiddenAccessException();

            if (string.IsNullOrWhiteSpace(data.FullName))
                throw CreateUserCommandHandler.Validation("FullName", "Full name is required.");

            var role = await _unitOfWork.Repository<Role>().GetByIdAsync(data.RoleId);
            if (role == null || role.IsDeleted)
                throw CreateUserCommandHandler.Validation("RoleId", "The selected role does not exist.");

            if (CreateUserCommandHandler.IsSysAdminRole(role) && !CreateUserCommandHandler.IsSysAdmin(current))
                throw new ForbiddenAccessException();

            if (target.Id == currentUserId && !data.IsActive)
                throw CreateUserCommandHandler.Validation("IsActive", "You cannot deactivate your own account.");

            var currentRole = await _unitOfWork.Repository<Role>().GetByIdAsync(target.RoleId);
            if (CreateUserCommandHandler.IsAdminRole(currentRole)
                && !CreateUserCommandHandler.IsAdminRole(role)
                && !await HasOtherActiveAdminAsync(labId, target.Id))
            {
                throw CreateUserCommandHandler.Validation("RoleId", "At least one active administrator must remain.");
            }

            var now = DateTime.UtcNow;
            var email = string.IsNullOrWhiteSpace(data.Email) ? null : data.Email.Trim();

            target.FullName = data.FullName.Trim();
            target.Email = email;
            target.NormalizedEmail = email?.ToUpperInvariant();
            target.RoleId = role.Id;
            target.IsActive = data.IsActive;
            target.LinkedEntityID = data.LinkedEntityID;
            target.LinkedEntityType = data.LinkedEntityType;
            target.MonthlySalary = data.MonthlySalary;
            target.UpdatedAt = now;

            if (!string.IsNullOrWhiteSpace(data.NewPassword))
            {
                if (data.NewPassword.Length < 6)
                    throw CreateUserCommandHandler.Validation("NewPassword", "Password must be at least 6 characters.");

                target.PasswordHash = BCrypt.Net.BCrypt.HashPassword(data.NewPassword);
                target.SecurityStamp = Guid.NewGuid().ToString();
            }

            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        private async Task<bool> HasOtherActiveAdminAsync(int labId, int excludeUserId)
        {
            var adminRoleIds = (await _unitOfWork.Repository<Role>().FindAsync(r => !r.IsDeleted &&
                    (r.Name == nameof(UserRole.LabAdmin) || r.Name == nameof(UserRole.SysAdmin))))
                .Select(r => r.Id)
                .ToHashSet();

            if (adminRoleIds.Count == 0) return false;

            var users = await _userRepository.FindAsync(u =>
                u.LabID == labId && u.Id != excludeUserId && u.IsActive && !u.IsDeleted);

            return users.Any(u => adminRoleIds.Contains(u.RoleId));
        }
    }

    public record DeleteUserCommand(int UserID) : IRequest<bool>;

    public class DeleteUserCommandHandler : IRequestHandler<DeleteUserCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IUserRepository _userRepository;
        private readonly ICurrentUserService _currentUser;

        public DeleteUserCommandHandler(IUnitOfWork unitOfWork, IUserRepository userRepository, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _userRepository = userRepository;
            _currentUser = currentUser;
        }

        public async Task<bool> Handle(DeleteUserCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var currentUserId = _currentUser.UserId ?? throw new ForbiddenAccessException();

            var target = await _userRepository.GetByIdWithRoleAsync(request.UserID);
            if (target == null || target.LabID != labId)
                throw new NotFoundException(nameof(User), request.UserID);

            if (target.Id == currentUserId)
                throw CreateUserCommandHandler.Validation("UserID", "You cannot delete your own account.");

            var targetRole = await _unitOfWork.Repository<Role>().GetByIdAsync(target.RoleId);
            if (CreateUserCommandHandler.IsAdminRole(targetRole)
                && !await HasOtherActiveAdminAsync(labId, target.Id))
            {
                throw CreateUserCommandHandler.Validation("UserID", "At least one active administrator must remain.");
            }

            var now = DateTime.UtcNow;
            target.IsDeleted = true;
            target.IsActive = false;
            target.DeletedAt = now;
            target.UpdatedAt = now;

            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        private async Task<bool> HasOtherActiveAdminAsync(int labId, int excludeUserId)
        {
            var adminRoleIds = (await _unitOfWork.Repository<Role>().FindAsync(r => !r.IsDeleted &&
                    (r.Name == nameof(UserRole.LabAdmin) || r.Name == nameof(UserRole.SysAdmin))))
                .Select(r => r.Id)
                .ToHashSet();

            if (adminRoleIds.Count == 0) return false;

            var users = await _userRepository.FindAsync(u =>
                u.LabID == labId && u.Id != excludeUserId && u.IsActive && !u.IsDeleted);

            return users.Any(u => adminRoleIds.Contains(u.RoleId));
        }
    }
}
