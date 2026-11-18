using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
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

        public async Task MarkAsReadAsync(int notificationId)
        {
            var notification = await _unitOfWork.Repository<Notification>().GetByIdAsync(notificationId);
            if (notification != null)
            {
                notification.IsRead = true;
                await _unitOfWork.SaveChangesAsync();
            }
        }

        public async Task MarkAllAsReadAsync(int userId)
        {
            var notifications = await _unitOfWork.Repository<Notification>()
                .FindAsync(n => n.UserID == userId && !n.IsRead);

            foreach (var notification in notifications)
            {
                notification.IsRead = true;
            }
            await _unitOfWork.SaveChangesAsync();
        }
    }
}