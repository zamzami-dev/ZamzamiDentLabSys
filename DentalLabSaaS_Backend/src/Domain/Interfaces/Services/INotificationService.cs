using Domain.Enums;
using System.Threading.Tasks;

namespace Domain.Interfaces.Services
{
    public interface INotificationService
    {
        Task SendNotificationAsync(int labId, int? userId, NotificationType type, string title, string body, string? relatedEntity = null, int? relatedId = null);
        Task MarkAsReadAsync(int notificationId);
        Task MarkAllAsReadAsync(int userId);
    }
}