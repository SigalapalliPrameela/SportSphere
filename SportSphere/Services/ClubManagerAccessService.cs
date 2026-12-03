
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using SportSphere.Data;

namespace SportSphere.Services
{
    public class ClubManagerAccessService
    {
        private readonly SportSphereContext _context;

        public ClubManagerAccessService(SportSphereContext context)
        {
            _context = context;
        }

        public async Task<int?> GetActiveClubIdAsync(
            ClaimsPrincipal user)
        {
            var userId = user.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return null;
            }

            return await _context.ClubManagers
                .Where(cm =>
                    cm.UserId == userId &&
                    cm.IsActive &&
                    cm.DeactivatedOnUtc == null)
                .Select(cm => (int?)cm.ClubId)
                .SingleOrDefaultAsync();
        }
    }
}
