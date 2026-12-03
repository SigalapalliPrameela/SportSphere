using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using SportSphere.Data;
using SportSphere.Models;
using SportSphere.Hubs;


namespace SportSphere.Services
{
    public class TournamentNotificationService
    {

        private readonly SportSphereContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IHubContext<TournamentNotificationHub> _hubContext;
        private readonly ILogger<TournamentNotificationService> _logger;

        public TournamentNotificationService(
            SportSphereContext context,
            UserManager<IdentityUser> userManager,
            IHubContext<TournamentNotificationHub> hubContext,
            ILogger<TournamentNotificationService> logger)
        {
            _context = context;
            _userManager = userManager;
            _hubContext = hubContext;
            _logger = logger;
        }


        public async Task NotifyTournamentApplicationSubmittedAsync(
            int applicationId,
            string clubName,
            string teamName,
            string tournamentName)
        {
            // Find all Admin users.
            var admins = await _userManager.GetUsersInRoleAsync("Admin");

            if (admins.Count == 0)
            {
                return;
            }

            var createdOnUtc = DateTime.UtcNow;

            const string title = "New Tournament Application";

            var message =
                $"{clubName} submitted {teamName} for {tournamentName}.";

            // Create an individual notification for every Admin.
            var notifications = admins.Select(admin => new Notification
            {
                RecipientUserId = admin.Id,
                Title = title,
                Message = message,
                Type = "TournamentApplicationSubmitted",
                CreatedOnUtc = createdOnUtc,
                RelatedApplicationId = applicationId,
                IsRead = false
            }).ToList();

            _context.Notifications.AddRange(notifications);

            // Persist notifications before attempting real-time delivery.
            await _context.SaveChangesAsync();

            // Notify all currently connected Admin clients.
            try
            {
                await _hubContext.Clients
                    .Group("Admins")
                    .SendAsync("ReceiveNotification", new
                    {
                        Title = title,
                        Message = message,
                        Type = "TournamentApplicationSubmitted",
                        RelatedApplicationId = applicationId,
                        CreatedOnUtc = createdOnUtc
                    });
            }
            catch (Exception ex)
            {
                // The notifications are already saved.
                // Admins can still retrieve them when they reconnect.
                _logger.LogWarning(
                    ex,
                    "Could not deliver the real-time tournament notification.");
            }
        }
    }


}
