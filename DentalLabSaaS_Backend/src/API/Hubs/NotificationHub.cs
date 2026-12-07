using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using System.Threading.Tasks;

namespace API.Hubs
{
    /// <summary>
    /// قناة الإشعارات اللحظية. كل اتصال ينضم لمجموعة المختبر والدور،
    /// بينما تُوجَّه الإشعارات الشخصية عبر Clients.User(userId).
    /// </summary>
    [Authorize]
    public class NotificationHub : Hub
    {
        public override async Task OnConnectedAsync()
        {
            var labId = Context.User?.FindFirst("LabId")?.Value;
            var roleId = Context.User?.FindFirst("RoleId")?.Value;

            if (!string.IsNullOrWhiteSpace(labId))
                await Groups.AddToGroupAsync(Context.ConnectionId, $"lab:{labId}");
            if (!string.IsNullOrWhiteSpace(roleId))
                await Groups.AddToGroupAsync(Context.ConnectionId, $"role:{roleId}");

            await base.OnConnectedAsync();
        }
    }
}
