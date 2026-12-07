using Application.Common.Exceptions;
using Application.Common.Security;
using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Notifications
{
    // ---------------------------------------------------------------------
    // Notification rules (admin)
    // ---------------------------------------------------------------------

    public record GetNotificationRulesQuery(int LabID) : IRequest<List<NotificationRuleDto>>;

    public class GetNotificationRulesQueryHandler
        : IRequestHandler<GetNotificationRulesQuery, List<NotificationRuleDto>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetNotificationRulesQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<List<NotificationRuleDto>> Handle(
            GetNotificationRulesQuery request, CancellationToken cancellationToken)
        {
            var rules = (await _unitOfWork.Repository<NotificationRule>()
                    .FindAsync(r => r.LabID == request.LabID))
                .OrderBy(r => r.Type)
                .ThenBy(r => r.Name)
                .ToList();

            if (rules.Count == 0)
                return new List<NotificationRuleDto>();

            var ruleIds = rules.Select(r => r.NotificationRuleID).ToList();
            var targets = (await _unitOfWork.Repository<NotificationRuleTarget>()
                    .FindAsync(t => ruleIds.Contains(t.NotificationRuleID)))
                .ToList();

            var roleIds = targets.Where(t => t.RoleID.HasValue)
                .Select(t => t.RoleID!.Value).Distinct().ToList();
            var userIds = targets.Where(t => t.UserID.HasValue)
                .Select(t => t.UserID!.Value).Distinct().ToList();

            var roles = (await _unitOfWork.Repository<Role>()
                    .FindAsync(r => roleIds.Contains(r.Id)))
                .ToDictionary(r => r.Id, r => r.Name ?? string.Empty);
            var users = (await _unitOfWork.Repository<User>()
                    .FindAsync(u => userIds.Contains(u.Id)))
                .ToDictionary(u => u.Id, u => u.FullName);

            string DisplayName(NotificationRuleTarget target) => target.TargetType switch
            {
                NotificationAudienceType.All => "All users",
                NotificationAudienceType.Role => roles.TryGetValue(target.RoleID ?? 0, out var roleName)
                    ? roleName : "Role",
                NotificationAudienceType.User => users.TryGetValue(target.UserID ?? 0, out var userName)
                    ? userName : "User",
                NotificationAudienceType.Permission => target.PermissionKey ?? "Permission",
                _ => string.Empty
            };

            return rules.Select(rule => new NotificationRuleDto
            {
                NotificationRuleID = rule.NotificationRuleID,
                Type = rule.Type.ToString(),
                Name = rule.Name,
                IsActive = rule.IsActive,
                InAppEnabled = rule.InAppEnabled,
                EmailEnabled = rule.EmailEnabled,
                SmsEnabled = rule.SmsEnabled,
                WhatsAppEnabled = rule.WhatsAppEnabled,
                IsCritical = rule.IsCritical,
                Targets = targets
                    .Where(t => t.NotificationRuleID == rule.NotificationRuleID)
                    .Select(t => new NotificationRuleTargetDto
                    {
                        TargetType = t.TargetType.ToString(),
                        RoleID = t.RoleID,
                        UserID = t.UserID,
                        PermissionKey = t.PermissionKey,
                        DisplayName = DisplayName(t)
                    })
                    .ToList()
            }).ToList();
        }
    }

    public record GetNotificationRuleMetaQuery(int LabID) : IRequest<NotificationRuleMetaDto>;

    public class GetNotificationRuleMetaQueryHandler
        : IRequestHandler<GetNotificationRuleMetaQuery, NotificationRuleMetaDto>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetNotificationRuleMetaQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<NotificationRuleMetaDto> Handle(
            GetNotificationRuleMetaQuery request, CancellationToken cancellationToken)
        {
            var roles = (await _unitOfWork.Repository<Role>()
                    .FindAsync(r => !r.IsDeleted))
                .OrderBy(r => r.Name)
                .Select(r => new NotificationRuleRoleDto
                {
                    RoleID = r.Id,
                    Name = r.Name ?? string.Empty
                })
                .ToList();

            var roleNames = roles.ToDictionary(r => r.RoleID, r => r.Name);
            var users = (await _unitOfWork.Repository<User>()
                    .FindAsync(u => u.LabID == request.LabID && u.IsActive && !u.IsDeleted))
                .OrderBy(u => u.FullName)
                .Select(u => new NotificationRuleUserDto
                {
                    UserID = u.Id,
                    FullName = u.FullName,
                    RoleName = roleNames.TryGetValue(u.RoleId, out var roleName) ? roleName : null
                })
                .ToList();

            return new NotificationRuleMetaDto
            {
                Roles = roles,
                Users = users,
                Permissions = PermissionCatalog.AllKeys.OrderBy(p => p).ToList()
            };
        }
    }

    public record CreateNotificationRuleCommand(NotificationRulePayload Data) : IRequest<int>;

    public class CreateNotificationRuleCommandHandler
        : IRequestHandler<CreateNotificationRuleCommand, int>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public CreateNotificationRuleCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<int> Handle(CreateNotificationRuleCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var data = request.Data;
            await ValidateAsync(_unitOfWork, labId, data);

            var rule = new NotificationRule
            {
                LabID = labId,
                Type = data.Type,
                Name = string.IsNullOrWhiteSpace(data.Name) ? null : data.Name.Trim(),
                IsActive = data.IsActive,
                InAppEnabled = data.InAppEnabled,
                EmailEnabled = data.EmailEnabled,
                SmsEnabled = data.SmsEnabled,
                WhatsAppEnabled = data.WhatsAppEnabled,
                IsCritical = data.IsCritical
            };

            await _unitOfWork.Repository<NotificationRule>().AddAsync(rule);
            await _unitOfWork.SaveChangesAsync();

            foreach (var target in BuildTargets(rule.NotificationRuleID, data.Targets))
                await _unitOfWork.Repository<NotificationRuleTarget>().AddAsync(target);

            await _unitOfWork.SaveChangesAsync();
            return rule.NotificationRuleID;
        }

        internal static async Task ValidateAsync(IUnitOfWork unitOfWork, int labId, NotificationRulePayload data)
        {
            if (!Enum.IsDefined(typeof(NotificationType), data.Type))
                throw new ValidationException(new[] { "Unknown notification type." });

            if (data.Targets == null || data.Targets.Count == 0)
                throw new ValidationException(new[] { "At least one audience target is required." });

            var seen = new HashSet<string>();
            foreach (var target in data.Targets)
            {
                if (!Enum.IsDefined(typeof(NotificationAudienceType), target.TargetType))
                    throw new ValidationException(new[] { "Unknown audience type." });

                switch (target.TargetType)
                {
                    case NotificationAudienceType.Role:
                        if (!target.RoleID.HasValue ||
                            !await unitOfWork.Repository<Role>().ExistsAsync(r => r.Id == target.RoleID.Value && !r.IsDeleted))
                            throw new ValidationException(new[] { "Selected role was not found." });
                        break;
                    case NotificationAudienceType.User:
                        if (!target.UserID.HasValue ||
                            !await unitOfWork.Repository<User>().ExistsAsync(u =>
                                u.Id == target.UserID.Value && u.LabID == labId && !u.IsDeleted))
                            throw new ValidationException(new[] { "Selected user was not found in this lab." });
                        break;
                    case NotificationAudienceType.Permission:
                        if (string.IsNullOrWhiteSpace(target.PermissionKey) ||
                            !PermissionCatalog.IsValid(target.PermissionKey))
                            throw new ValidationException(new[] { "Unknown permission key." });
                        break;
                }

                var key = $"{target.TargetType}:{target.RoleID}:{target.UserID}:{target.PermissionKey}";
                if (!seen.Add(key))
                    throw new ValidationException(new[] { "Duplicate audience target." });
            }
        }

        internal static IEnumerable<NotificationRuleTarget> BuildTargets(
            int ruleId, IEnumerable<NotificationRuleTargetPayload> targets) =>
            targets.Select(target => new NotificationRuleTarget
            {
                NotificationRuleID = ruleId,
                TargetType = target.TargetType,
                RoleID = target.TargetType == NotificationAudienceType.Role ? target.RoleID : null,
                UserID = target.TargetType == NotificationAudienceType.User ? target.UserID : null,
                PermissionKey = target.TargetType == NotificationAudienceType.Permission
                    ? target.PermissionKey?.Trim()
                    : null
            });
    }

    public record UpdateNotificationRuleCommand(int NotificationRuleID, NotificationRulePayload Data) : IRequest<bool>;

    public class UpdateNotificationRuleCommandHandler
        : IRequestHandler<UpdateNotificationRuleCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public UpdateNotificationRuleCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<bool> Handle(UpdateNotificationRuleCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var rule = await _unitOfWork.Repository<NotificationRule>().GetByIdAsync(request.NotificationRuleID);
            if (rule == null || rule.LabID != labId)
                throw new NotFoundException(nameof(NotificationRule), request.NotificationRuleID);

            var data = request.Data;
            await CreateNotificationRuleCommandHandler.ValidateAsync(_unitOfWork, labId, data);

            rule.Type = data.Type;
            rule.Name = string.IsNullOrWhiteSpace(data.Name) ? null : data.Name.Trim();
            rule.IsActive = data.IsActive;
            rule.InAppEnabled = data.InAppEnabled;
            rule.EmailEnabled = data.EmailEnabled;
            rule.SmsEnabled = data.SmsEnabled;
            rule.WhatsAppEnabled = data.WhatsAppEnabled;
            rule.IsCritical = data.IsCritical;

            var existing = await _unitOfWork.Repository<NotificationRuleTarget>()
                .FindAsync(t => t.NotificationRuleID == rule.NotificationRuleID);
            foreach (var target in existing)
                await _unitOfWork.Repository<NotificationRuleTarget>().DeleteAsync(target);

            foreach (var target in CreateNotificationRuleCommandHandler.BuildTargets(rule.NotificationRuleID, data.Targets))
                await _unitOfWork.Repository<NotificationRuleTarget>().AddAsync(target);

            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }

    public record DeleteNotificationRuleCommand(int NotificationRuleID) : IRequest<bool>;

    public class DeleteNotificationRuleCommandHandler
        : IRequestHandler<DeleteNotificationRuleCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public DeleteNotificationRuleCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<bool> Handle(DeleteNotificationRuleCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var rule = await _unitOfWork.Repository<NotificationRule>().GetByIdAsync(request.NotificationRuleID);
            if (rule == null || rule.LabID != labId)
                throw new NotFoundException(nameof(NotificationRule), request.NotificationRuleID);

            var targets = await _unitOfWork.Repository<NotificationRuleTarget>()
                .FindAsync(t => t.NotificationRuleID == rule.NotificationRuleID);
            foreach (var target in targets)
                await _unitOfWork.Repository<NotificationRuleTarget>().DeleteAsync(target);

            await _unitOfWork.Repository<NotificationRule>().DeleteAsync(rule);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }
}
