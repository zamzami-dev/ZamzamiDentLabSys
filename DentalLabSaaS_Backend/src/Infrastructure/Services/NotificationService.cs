using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using System.Linq;
using System.Threading.Tasks;

namespace Infrastructure.Services
{
    public class NotificationService : INotificationService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IDateTimeService _dateTime;

        public NotificationService(IUnitOfWork unitOfWork, IDateTimeService dateTime)
        {
            _unitOfWork = unitOfWork;
            _dateTime = dateTime;
        }

        public async Task SendNotificationAsync(int labId, int? userId, NotificationType type, string title, string body, string? relatedEntity = null, int? relatedId = null)
        {
            // Respect an explicit in-app opt-out before persisting the notification.
            if (userId.HasValue)
            {
                var preference = (await _unitOfWork.Repository<NotificationPreference>()
                    .FindAsync(p => p.UserID == userId.Value && p.Type == type))
                    .FirstOrDefault();
                if (preference != null && !preference.InAppEnabled)
                    return;
            }

            var notification = new Notification
            {
                LabID = labId,
                UserID = userId,
                Type = type,
                Title = title,
                Body = body,
                RelatedEntity = relatedEntity,
                RelatedID = relatedId,
                CreatedAt = _dateTime.Now
            };

            await _unitOfWork.Repository<Notification>().AddAsync(notification);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task<bool> MarkAsReadAsync(int notificationId, int? labId = null, int? userId = null)
        {
            var notification = await _unitOfWork.Repository<Notification>().GetByIdAsync(notificationId);
            if (notification == null) return false;

            if (labId.HasValue && notification.LabID.HasValue && notification.LabID.Value != labId.Value)
                return false;
            if (notification.UserID.HasValue && userId.HasValue && notification.UserID.Value != userId.Value)
                return false;

            if (!notification.IsRead)
            {
                notification.IsRead = true;
                await _unitOfWork.SaveChangesAsync();
            }
            return true;
        }

        public async Task<int> MarkAllAsReadAsync(int labId, int userId)
        {
            var notifications = (await _unitOfWork.Repository<Notification>()
                    .FindAsync(n => n.LabID == labId && !n.IsRead &&
                                    (n.UserID == null || n.UserID == userId)))
                .ToList();

            foreach (var notification in notifications)
            {
                notification.IsRead = true;
            }
            if (notifications.Count > 0)
                await _unitOfWork.SaveChangesAsync();
            return notifications.Count;
        }
    }
}