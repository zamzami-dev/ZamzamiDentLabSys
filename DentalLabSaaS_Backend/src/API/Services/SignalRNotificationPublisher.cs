using API.Hubs;
using Application.Common.Interfaces;
using Application.DTOs;
using Microsoft.AspNetCore.SignalR;
using System.Threading.Tasks;

namespace API.Services
{
    public class SignalRNotificationPublisher : INotificationRealtimePublisher
    {
        private readonly IHubContext<NotificationHub> _hub;

        public SignalRNotificationPublisher(IHubContext<NotificationHub> hub)
        {
            _hub = hub;
        }

        public Task PublishAsync(int userId, NotificationDto notification) =>
            _hub.Clients.User(userId.ToString()).SendAsync("notification", notification);

        public Task PublishReadAsync(int userId, int notificationId, int unreadCount) =>
            _hub.Clients.User(userId.ToString())
                .SendAsync("notificationRead", new { notificationId, unreadCount });

        public Task PublishAllReadAsync(int userId) =>
            _hub.Clients.User(userId.ToString()).SendAsync("allRead");
    }
}
