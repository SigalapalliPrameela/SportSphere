
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using SportSphere.Data;
using SportSphere.Models;

namespace SportSphere.Hubs
{
    [Authorize]
    public class MatchScoringHub : Hub
    {
        private readonly SportSphereContext _context;

        public MatchScoringHub(SportSphereContext context)
        {
            _context = context;
        }

        // Allow authenticated users to watch an active match.
        public async Task JoinMatch(int matchId)
        {
            if (matchId <= 0)
            {
                throw new HubException("Invalid match ID.");
            }

            // Verify that the requested match exists
            // and is available for live viewing.
            var canWatchMatch = await _context.Matches
                .AsNoTracking()
                .AnyAsync(m =>
                    m.Id == matchId &&
                    (m.Status == MatchStatus.Scheduled ||
                     m.Status == MatchStatus.InProgress));

            if (!canWatchMatch)
            {
                throw new HubException(
                    "This match is unavailable for live viewing.");
            }

            await Groups.AddToGroupAsync(
                Context.ConnectionId,
                $"Match_{matchId}");
        }

        // Allow a connected user to leave the match group.
        public async Task LeaveMatch(int matchId)
        {
            if (matchId <= 0)
            {
                return;
            }

            await Groups.RemoveFromGroupAsync(
                Context.ConnectionId,
                $"Match_{matchId}");
        }
    }
}
