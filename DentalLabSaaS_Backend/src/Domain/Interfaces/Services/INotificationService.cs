using Domain.Enums;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Domain.Interfaces.Services
{
    public interface INotificationService
    {
        Task SendNotificationAsync(
            int labId,
            int? userId,
            NotificationType type,
            string title,
            string body,
            string? relatedEntity = null,
            int? relatedId = null,
            string? templateKey = null,
            string? templateData = null,
            string? dedupeKey = null,
            IEnumerable<int>? additionalUserIds = null);

        /// <summary>يوزّع إشعاراً وفق قواعد الجمهور ويحفظ نسخة لكل مستخدم.</summary>
        Task DispatchAsync(NotificationDispatch dispatch);

        Task<bool> MarkAsReadAsync(int notificationId, int? labId = null, int? userId = null);
        Task<int> MarkAllAsReadAsync(int labId, int userId);
    }
}
