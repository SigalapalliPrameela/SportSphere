
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportSphere.Data;
using System.Security.Claims;

namespace SportSphere.Controllers
{
    [Authorize(Roles = "Admin")]
    public class NotificationsController : Controller
    {
        private readonly SportSphereContext _context;

        public NotificationsController(SportSphereContext context)
        {
            _context = context;
        }

        // Get the unread notification count for the logged-in Admin.
        [HttpGet]
        public async Task<IActionResult> UnreadCount()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var count = await _context.Notifications
                .CountAsync(n =>
                    n.RecipientUserId == userId &&
                    !n.IsRead);

            return Json(new { count });
        }

        // Get the latest 20 notifications for the logged-in Admin.
        [HttpGet]
        public async Task<IActionResult> Recent()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var notifications = await _context.Notifications
                .Where(n => n.RecipientUserId == userId && !n.IsRead)
                .OrderByDescending(n => n.CreatedOnUtc)
                .Take(20)
                .Select(n => new
                {
                    n.Id,
                    n.Title,
                    n.Message,
                    n.Type,
                    n.CreatedOnUtc,
                    n.IsRead,
                    n.RelatedApplicationId
                })
                .ToListAsync();

            return Json(notifications);
        }

        // Mark one of the logged-in Admin's notifications as read.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var notification = await _context.Notifications
                .FirstOrDefaultAsync(n =>
                    n.Id == id &&
                    n.RecipientUserId == userId);

            if (notification == null)
                return NotFound();

            if (!notification.IsRead)
            {
                notification.IsRead = true;
                notification.ReadOnUtc = DateTime.UtcNow;

                await _context.SaveChangesAsync();
            }

            return Json(new { success = true });
        }
    }
}
