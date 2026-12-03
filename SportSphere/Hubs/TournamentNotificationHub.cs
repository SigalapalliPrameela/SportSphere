using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace SportSphere.Hubs
{
    [Authorize(Roles = "Admin")]
    public class TournamentNotificationHub : Hub
    {
        public override async Task OnConnectedAsync()
        {
            await Groups.AddToGroupAsync(
                Context.ConnectionId, "Admins");

            await base.OnConnectedAsync();
        }
    }
}