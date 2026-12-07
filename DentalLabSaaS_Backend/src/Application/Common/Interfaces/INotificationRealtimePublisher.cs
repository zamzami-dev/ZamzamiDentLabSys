using Application.DTOs;
using System.Threading.Tasks;

namespace Application.Common.Interfaces
{
    /// <summary>
    /// ينشر أحداث الإشعارات لحظياً إلى اتصالات المستخدم (SignalR).
    /// </summary>
    public interface INotificationRealtimePublisher
    {
        Task PublishAsync(int userId, NotificationDto notification);
        Task PublishReadAsync(int userId, int notificationId, int unreadCount);
        Task PublishAllReadAsync(int userId);
    }
}
