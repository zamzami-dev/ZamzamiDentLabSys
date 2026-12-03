using Application.Common.Exceptions;
using Application.Common.Security;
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

namespace Application.Features.Roles
{
    public record GetRolesListQuery : IRequest<List<RoleDto>>;

    public class GetRolesListQueryHandler : IRequestHandler<GetRolesListQuery, List<RoleDto>>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IUserRepository _userRepository;
        private readonly ICurrentUserService _currentUser;

        public GetRolesListQueryHandler(IUnitOfWork unitOfWork, IUserRepository userRepository, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _userRepository = userRepository;
            _currentUser = currentUser;
        }

        public async Task<List<RoleDto>> Handle(GetRolesListQuery request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();

            var roles = (await _unitOfWork.Repository<Role>().FindAsync(r => !r.IsDeleted))
                .OrderBy(r => r.Name)
                .ToList();

            var users = (await _userRepository.GetByLabAsync(labId)).ToList();
            var userCounts = users
                .GroupBy(u => u.RoleId)
                .ToDictionary(g => g.Key, g => g.Count());

            var permissionMap = await _userRepository.GetAllRolePermissionsAsync();

            return roles.Select(role => new RoleDto
            {
                RoleID = role.Id,
                Name = role.Name ?? string.Empty,
                IsActive = role.IsActive,
                UserCount = userCounts.TryGetValue(role.Id, out var count) ? count : 0,
                Permissions = permissionMap.TryGetValue(role.Id, out var permissions)
                    ? permissions.OrderBy(p => p).ToList()
                    : new List<string>()
            }).ToList();
        }
    }

    public record GetPermissionCatalogQuery : IRequest<List<PermissionGroupDto>>;

    public class GetPermissionCatalogQueryHandler : IRequestHandler<GetPermissionCatalogQuery, List<PermissionGroupDto>>
    {
        public Task<List<PermissionGroupDto>> Handle(GetPermissionCatalogQuery request, CancellationToken cancellationToken)
        {
            var groups = PermissionCatalog.Groups
                .Select(group => new PermissionGroupDto
                {
                    Module = group.Module,
                    Permissions = group.Permissions
                        .Select(p => new PermissionDto { Module = p.Module, Action = p.Action, Key = p.Key })
                        .ToList()
                })
                .ToList();

            return Task.FromResult(groups);
        }
    }

    public record CreateRoleCommand(CreateRoleCommandData Data) : IRequest<int>;

    public class CreateRoleCommandData
    {
        public string Name { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
        public List<string> Permissions { get; set; } = new();
    }

    public class CreateRoleCommandHandler : IRequestHandler<CreateRoleCommand, int>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IUserRepository _userRepository;

        public CreateRoleCommandHandler(IUnitOfWork unitOfWork, IUserRepository userRepository)
        {
            _unitOfWork = unitOfWork;
            _userRepository = userRepository;
        }

        public async Task<int> Handle(CreateRoleCommand request, CancellationToken cancellationToken)
        {
            var data = request.Data;
            var name = (data.Name ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(name))
                throw Validation("Name", "Role name is required.");
            if (name.Length > 256)
                throw Validation("Name", "Role name cannot exceed 256 characters.");

            var normalized = name.ToUpperInvariant();
            var existing = await _unitOfWork.Repository<Role>()
                .FindAsync(r => !r.IsDeleted && r.NormalizedName == normalized);
            if (existing.Any())
                throw Validation("Name", "A role with this name already exists.");

            var permissions = NormalizePermissions(data.Permissions, name);

            var now = DateTime.UtcNow;
            var role = new Role
            {
                Name = name,
                NormalizedName = normalized,
                ConcurrencyStamp = Guid.NewGuid().ToString(),
                IsActive = data.IsActive,
                CreatedAt = now,
                UpdatedAt = now
            };

            await _unitOfWork.Repository<Role>().AddAsync(role);
            await _unitOfWork.SaveChangesAsync();

            await _userRepository.ReplaceRolePermissionsAsync(role.Id, permissions);
            await _unitOfWork.SaveChangesAsync();

            return role.Id;
        }

        internal static List<string> NormalizePermissions(IEnumerable<string>? requested, string roleName)
        {
            if (string.Equals(roleName, UserRole.SysAdmin.ToString(), StringComparison.OrdinalIgnoreCase))
                return new List<string> { PermissionCatalog.FullAccess };

            var list = requested?.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p.Trim()).Distinct().ToList()
                ?? new List<string>();

            var invalid = list.Where(p => !PermissionCatalog.IsValid(p)).ToList();
            if (invalid.Count > 0)
                throw Validation("Permissions", $"Unknown permission(s): {string.Join(", ", invalid)}.");

            return PermissionCatalog.Normalize(list);
        }

        internal static ValidationException Validation(string property, string message) =>
            new(new[] { new ValidationFailure(property, message) });
    }

    public record UpdateRoleCommand(UpdateRoleCommandData Data) : IRequest<bool>;

    public class UpdateRoleCommandData : CreateRoleCommandData
    {
        public int RoleID { get; set; }
    }

    public class UpdateRoleCommandHandler : IRequestHandler<UpdateRoleCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IUserRepository _userRepository;

        public UpdateRoleCommandHandler(IUnitOfWork unitOfWork, IUserRepository userRepository)
        {
            _unitOfWork = unitOfWork;
            _userRepository = userRepository;
        }

        public async Task<bool> Handle(UpdateRoleCommand request, CancellationToken cancellationToken)
        {
            var data = request.Data;
            var role = await _unitOfWork.Repository<Role>().GetByIdAsync(data.RoleID);
            if (role == null || role.IsDeleted)
                throw new NotFoundException(nameof(Role), data.RoleID);

            var name = (data.Name ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(name))
                throw CreateRoleCommandHandler.Validation("Name", "Role name is required.");
            if (name.Length > 256)
                throw CreateRoleCommandHandler.Validation("Name", "Role name cannot exceed 256 characters.");

            var originalName = role.Name ?? string.Empty;
            if (!string.Equals(originalName, name, StringComparison.OrdinalIgnoreCase) && IsBuiltIn(originalName))
                throw CreateRoleCommandHandler.Validation("Name", "Built-in roles cannot be renamed.");

            var normalized = name.ToUpperInvariant();
            if (!string.Equals(role.NormalizedName, normalized, StringComparison.OrdinalIgnoreCase))
            {
                var existing = await _unitOfWork.Repository<Role>()
                    .FindAsync(r => !r.IsDeleted && r.Id != role.Id && r.NormalizedName == normalized);
                if (existing.Any())
                    throw CreateRoleCommandHandler.Validation("Name", "A role with this name already exists.");
            }

            var permissions = CreateRoleCommandHandler.NormalizePermissions(data.Permissions, originalName);

            role.Name = name;
            role.NormalizedName = normalized;
            role.IsActive = data.IsActive;
            role.UpdatedAt = DateTime.UtcNow;

            await _userRepository.ReplaceRolePermissionsAsync(role.Id, permissions);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        internal static bool IsBuiltIn(string name) =>
            Enum.TryParse<UserRole>(name, ignoreCase: true, out _);
    }

    public record DeleteRoleCommand(int RoleID) : IRequest<bool>;

    public class DeleteRoleCommandHandler : IRequestHandler<DeleteRoleCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IUserRepository _userRepository;

        public DeleteRoleCommandHandler(IUnitOfWork unitOfWork, IUserRepository userRepository)
        {
            _unitOfWork = unitOfWork;
            _userRepository = userRepository;
        }

        public async Task<bool> Handle(DeleteRoleCommand request, CancellationToken cancellationToken)
        {
            var role = await _unitOfWork.Repository<Role>().GetByIdAsync(request.RoleID);
            if (role == null || role.IsDeleted)
                throw new NotFoundException(nameof(Role), request.RoleID);

            if (UpdateRoleCommandHandler.IsBuiltIn(role.Name ?? string.Empty))
                throw CreateRoleCommandHandler.Validation("RoleID", "Built-in roles cannot be deleted.");

            var usersInRole = await _unitOfWork.Repository<User>()
                .CountAsync(u => u.RoleId == role.Id && !u.IsDeleted);
            if (usersInRole > 0)
                throw CreateRoleCommandHandler.Validation("RoleID", "Cannot delete a role that is assigned to users.");

            await _userRepository.ReplaceRolePermissionsAsync(role.Id, Array.Empty<string>());

            role.IsDeleted = true;
            role.IsActive = false;
            role.DeletedAt = DateTime.UtcNow;
            role.UpdatedAt = DateTime.UtcNow;

            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }
}
