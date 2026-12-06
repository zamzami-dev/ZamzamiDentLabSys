using Domain.Enums;
using System.Threading.Tasks;

namespace Domain.Interfaces.Services
{
    public interface INotificationService
    {
        Task SendNotificationAsync(int labId, int? userId, NotificationType type, string title, string body, string? relatedEntity = null, int? relatedId = null);

        /// <summary>Marks one notification as read, enforcing lab and user ownership.</summary>
        Task<bool> MarkAsReadAsync(int notificationId, int? labId = null, int? userId = null);

        /// <summary>Marks every notification visible to the user (own + lab-wide) as read.</summary>
        Task<int> MarkAllAsReadAsync(int labId, int userId);
    }
}