using Application.Common.Exceptions;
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
    public record GetNotificationsQuery(bool UnreadOnly = false, int Take = 20) : IRequest<List<NotificationDto>>;

    public class GetNotificationsQueryHandler
        : IRequestHandler<GetNotificationsQuery, List<NotificationDto>>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public GetNotificationsQueryHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<List<NotificationDto>> Handle(
            GetNotificationsQuery request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var userId = _currentUser.UserId ?? throw new ForbiddenAccessException();
            var take = Math.Clamp(request.Take, 1, 100);

            var notifications = (await _unitOfWork.Repository<Notification>()
                    .FindAsync(n => n.LabID == labId &&
                                    n.UserID == userId &&
                                    (!request.UnreadOnly || !n.IsRead)))
                .OrderByDescending(n => n.CreatedAt)
                .Take(take)
                .Select(n => new NotificationDto
                {
                    NotificationID = n.NotificationID,
                    Type = n.Type.ToString(),
                    Title = n.Title,
                    Body = n.Body,
                    RelatedEntity = n.RelatedEntity,
                    RelatedID = n.RelatedID,
                    IsRead = n.IsRead,
                    CreatedAt = n.CreatedAt,
                    TemplateKey = n.TemplateKey,
                    TemplateData = n.TemplateData
                })
                .ToList();

            return notifications;
        }
    }

    public record GetUnreadNotificationCountQuery : IRequest<int>;

    public class GetUnreadNotificationCountQueryHandler
        : IRequestHandler<GetUnreadNotificationCountQuery, int>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public GetUnreadNotificationCountQueryHandler(
            IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<int> Handle(GetUnreadNotificationCountQuery request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var userId = _currentUser.UserId ?? throw new ForbiddenAccessException();

            return await _unitOfWork.Repository<Notification>().CountAsync(n =>
                n.LabID == labId && n.UserID == userId && !n.IsRead);
        }
    }

    public record MarkNotificationReadCommand(int NotificationID) : IRequest<bool>;

    public class MarkNotificationReadCommandHandler
        : IRequestHandler<MarkNotificationReadCommand, bool>
    {
        private readonly INotificationService _notification;
        private readonly ICurrentUserService _currentUser;

        public MarkNotificationReadCommandHandler(
            INotificationService notification, ICurrentUserService currentUser)
        {
            _notification = notification;
            _currentUser = currentUser;
        }

        public async Task<bool> Handle(MarkNotificationReadCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var userId = _currentUser.UserId ?? throw new ForbiddenAccessException();

            var updated = await _notification.MarkAsReadAsync(request.NotificationID, labId, userId);
            if (!updated)
                throw new NotFoundException(nameof(Notification), request.NotificationID);
            return true;
        }
    }

    public record MarkAllNotificationsReadCommand : IRequest<int>;

    public class MarkAllNotificationsReadCommandHandler
        : IRequestHandler<MarkAllNotificationsReadCommand, int>
    {
        private readonly INotificationService _notification;
        private readonly ICurrentUserService _currentUser;

        public MarkAllNotificationsReadCommandHandler(
            INotificationService notification, ICurrentUserService currentUser)
        {
            _notification = notification;
            _currentUser = currentUser;
        }

        public async Task<int> Handle(MarkAllNotificationsReadCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var userId = _currentUser.UserId ?? throw new ForbiddenAccessException();
            return await _notification.MarkAllAsReadAsync(labId, userId);
        }
    }

    public record SendTestNotificationCommand : IRequest<bool>;

    public class SendTestNotificationCommandHandler
        : IRequestHandler<SendTestNotificationCommand, bool>
    {
        private readonly INotificationService _notification;
        private readonly ICurrentUserService _currentUser;

        public SendTestNotificationCommandHandler(
            INotificationService notification, ICurrentUserService currentUser)
        {
            _notification = notification;
            _currentUser = currentUser;
        }

        public async Task<bool> Handle(SendTestNotificationCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var userId = _currentUser.UserId ?? throw new ForbiddenAccessException();

            await _notification.DispatchAsync(new Domain.Interfaces.Services.NotificationDispatch
            {
                LabID = labId,
                Type = NotificationType.SystemAlert,
                Title = "إشعار تجريبي",
                Body = "هذا إشعار تجريبي للتأكد من عمل التنبيهات اللحظية.",
                TemplateKey = "test",
                DirectUserID = userId
            });

            return true;
        }
    }

    // ---------------------------------------------------------------------
    // Preferences
    // ---------------------------------------------------------------------

    public record GetNotificationPreferencesQuery : IRequest<List<NotificationPreferenceDto>>;

    public class GetNotificationPreferencesQueryHandler
        : IRequestHandler<GetNotificationPreferencesQuery, List<NotificationPreferenceDto>>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public GetNotificationPreferencesQueryHandler(
            IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<List<NotificationPreferenceDto>> Handle(
            GetNotificationPreferencesQuery request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var userId = _currentUser.UserId ?? throw new ForbiddenAccessException();
            await EnsureUserInLabAsync(_unitOfWork, labId, userId);

            var stored = (await _unitOfWork.Repository<NotificationPreference>()
                    .FindAsync(p => p.UserID == userId))
                .ToDictionary(p => p.Type);

            return Enum.GetValues<NotificationType>()
                .Select(type => stored.TryGetValue(type, out var preference)
                    ? new NotificationPreferenceDto
                    {
                        Type = type.ToString(),
                        InAppEnabled = preference.InAppEnabled,
                        EmailEnabled = preference.EmailEnabled
                    }
                    : new NotificationPreferenceDto
                    {
                        Type = type.ToString(),
                        InAppEnabled = true,
                        EmailEnabled = false
                    })
                .ToList();
        }

        internal static async Task EnsureUserInLabAsync(
            IUnitOfWork unitOfWork, int labId, int userId)
        {
            var user = await unitOfWork.Repository<User>().GetByIdAsync(userId);
            if (user == null || user.IsDeleted || user.LabID != labId)
                throw new ForbiddenAccessException();
        }
    }

    public record UpdateNotificationPreferencesCommand(
        List<NotificationPreferencePayload> Items) : IRequest<List<NotificationPreferenceDto>>;

    public class UpdateNotificationPreferencesCommandHandler
        : IRequestHandler<UpdateNotificationPreferencesCommand, List<NotificationPreferenceDto>>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public UpdateNotificationPreferencesCommandHandler(
            IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<List<NotificationPreferenceDto>> Handle(
            UpdateNotificationPreferencesCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var userId = _currentUser.UserId ?? throw new ForbiddenAccessException();
            await GetNotificationPreferencesQueryHandler.EnsureUserInLabAsync(_unitOfWork, labId, userId);

            var stored = (await _unitOfWork.Repository<NotificationPreference>()
                    .FindAsync(p => p.UserID == userId))
                .ToDictionary(p => p.Type);
            var validTypes = Enum.GetValues<NotificationType>().ToHashSet();

            foreach (var item in request.Items)
            {
                if (!validTypes.Contains(item.Type))
                    throw new ValidationException(new[] { $"Unknown notification type: {item.Type}." });

                if (!stored.TryGetValue(item.Type, out var preference))
                {
                    preference = new NotificationPreference
                    {
                        UserID = userId,
                        Type = item.Type
                    };
                    await _unitOfWork.Repository<NotificationPreference>().AddAsync(preference);
                }

                preference.InAppEnabled = item.InAppEnabled;
                preference.EmailEnabled = item.EmailEnabled;
            }

            await _unitOfWork.SaveChangesAsync();

            var updated = await _unitOfWork.Repository<NotificationPreference>()
                .FindAsync(p => p.UserID == userId);
            return updated
                .OrderBy(p => p.Type)
                .Select(p => new NotificationPreferenceDto
                {
                    Type = p.Type.ToString(),
                    InAppEnabled = p.InAppEnabled,
                    EmailEnabled = p.EmailEnabled
                })
                .ToList();
        }
    }
}
