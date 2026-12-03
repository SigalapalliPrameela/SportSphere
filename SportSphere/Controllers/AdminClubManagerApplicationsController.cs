
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportSphere.Data;
using SportSphere.Models;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;

namespace SportSphere.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminClubManagerApplicationsController : Controller
    {
        private readonly SportSphereContext _context;

        private readonly UserManager<IdentityUser> _userManager;
        public AdminClubManagerApplicationsController(
            SportSphereContext context , UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var applications = await _context.ClubManagerApplications
                .AsNoTracking()
                .Include(a => a.User)
                .Include(a => a.Club)
                .Include(a => a.ProposedSports)
                    .ThenInclude(ps => ps.Sport)
                .Where(a => a.Status == ClubManagerApplicationStatus.Pending)
                .OrderBy(a => a.AppliedOnUtc)
                .ToListAsync();

            return View(applications);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var application = await _context.ClubManagerApplications
                .AsNoTracking()
                .Include(a => a.User)
                .Include(a => a.Club)
                .Include(a => a.ProposedSports)
                    .ThenInclude(ps => ps.Sport)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (application == null)
                return NotFound();

            return View(application);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            // 1. Load the application and its related data.
            var application = await _context.ClubManagerApplications
                .Include(a => a.User)
                .Include(a => a.ProposedSports)
                    .ThenInclude(ps => ps.Sport)
                .Include(a => a.Club)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (application == null)
                return NotFound();

            // 2. Only Pending applications can be approved.
            if (application.Status != ClubManagerApplicationStatus.Pending)
            {
                TempData["ErrorMessage"] =
                    "This application has already been reviewed.";

                return RedirectToAction(nameof(Index));
            }

            // 3. Check whether the applicant already manages a club.
            bool alreadyAssigned = await _context.ClubManagers
                .AnyAsync(cm => cm.UserId == application.UserId && cm.IsActive);

            if (alreadyAssigned ||
                await _userManager.IsInRoleAsync(application.User, "ClubManager"))
            {
                TempData["ErrorMessage"] =
                    "This applicant already has an active ClubManager assignment or role.";

                return RedirectToAction(nameof(Index));
            }

            // The applicant must currently be a NormalUser.
            bool isNormalUser =
                await _userManager.IsInRoleAsync(application.User, "NormalUser");

            if (!isNormalUser)
            {
                TempData["ErrorMessage"] =
                    "Only users with the NormalUser role can be approved as ClubManagers.";

                return RedirectToAction(nameof(Index));
            }

            // 4. Check whether the requested existing club already has a manager.
            if (application.ApplicationType == ClubApplicationType.ExistingClub)
            {
                if (!application.ClubId.HasValue || application.Club == null)
                {
                    TempData["ErrorMessage"] =
                        "The requested club could not be found.";

                    return RedirectToAction(nameof(Index));
                }

                bool clubAlreadyManaged = await _context.ClubManagers
                    .AnyAsync(cm => cm.ClubId == application.ClubId.Value &&
                                    cm.IsActive);

                if (clubAlreadyManaged)
                {
                    TempData["ErrorMessage"] =
                        "This club already has an active manager. Deactivate the existing assignment before approving a replacement.";

                    return RedirectToAction(nameof(Index));
                }
            }
            else if (application.ApplicationType == ClubApplicationType.NewClub)
            {
                // 5. Verify the proposed club information.
                if (string.IsNullOrWhiteSpace(application.ProposedClubName) ||
                    string.IsNullOrWhiteSpace(application.ProposedCity) ||
                    !application.ProposedFoundedYear.HasValue ||
                    application.ProposedSports.Count == 0 ||
                    application.ProposedSports.Any(ps => !ps.Sport.IsActive))
                {
                    TempData["ErrorMessage"] =
                        "The proposed club information or selected sports are invalid.";

                    return RedirectToAction(nameof(Details), new { id });
                }
            }
            else
            {
                TempData["ErrorMessage"] = "Invalid application type.";
                return RedirectToAction(nameof(Index));
            }

            // 6. Get the authenticated Admin's ID.
            var reviewerId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(reviewerId))
                return Challenge();

            // 7. Start a database transaction.
            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {

                // 8. Assign the ClubManager role through Identity.
                var roleResult = await _userManager.AddToRoleAsync(
                    application.User, "ClubManager");

                if (!roleResult.Succeeded)
                {
                    await transaction.RollbackAsync();

                    TempData["ErrorMessage"] =
                        "Could not assign the ClubManager role: " +
                        string.Join(", ", roleResult.Errors.Select(e => e.Description));

                    return RedirectToAction(nameof(Details), new { id });
                }

                // 9. Remove the NormalUser role after ClubManager is assigned.
                var removeNormalUserResult =
                    await _userManager.RemoveFromRoleAsync(
                        application.User, "NormalUser");

                if (!removeNormalUserResult.Succeeded)
                {
                    await transaction.RollbackAsync();

                    TempData["ErrorMessage"] =
                        "Could not complete the role transition: " +
                        string.Join(", ",
                            removeNormalUserResult.Errors.Select(e => e.Description));

                    return RedirectToAction(nameof(Details), new { id });
                }

            

                // 10. Create the actual club only after approval.
                if (application.ApplicationType == ClubApplicationType.NewClub)
                {
                    var club = new Club
                    {
                        Name = application.ProposedClubName!.Trim(),
                        City = application.ProposedCity!.Trim(),
                        FoundedYear = application.ProposedFoundedYear!.Value
                    };

                    _context.Clubs.Add(club);

                    // Save to obtain the generated Club ID.
                    await _context.SaveChangesAsync();

                    application.ClubId = club.Id;

                    // 11. Transfer proposed sports into the actual ClubSports table.
                    foreach (var proposedSport in application.ProposedSports)
                    {
                        _context.ClubSports.Add(new ClubSport
                        {
                            ClubId = club.Id,
                            SportId = proposedSport.SportId
                        });
                    }
                }

                // 12. Create the active manager assignment.
                var managerAssignment = new ClubManager
                {
                    UserId = application.UserId,
                    ClubId = application.ClubId!.Value,
                    AssignedOnUtc = DateTime.UtcNow,
                    IsActive = true
                };

                _context.ClubManagers.Add(managerAssignment);

                // 13. Record the review information.
                application.Status = ClubManagerApplicationStatus.Approved;
                application.ReviewedByUserId = reviewerId;
                application.ReviewedOnUtc = DateTime.UtcNow;
                application.RejectionReason = null;

                await _context.SaveChangesAsync();

                // 14. Commit all changes together.
                await transaction.CommitAsync();

                TempData["SuccessMessage"] =
                    "Application approved and ClubManager assigned successfully.";

                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException)
            {
                await transaction.RollbackAsync();

                TempData["ErrorMessage"] =
                    "Approval could not be completed. A database constraint may have been violated. Please verify the manager assignment and try again.";

                return RedirectToAction(nameof(Index));
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id, string rejectionReason)
        {
            // 1. Find the application.
            var application = await _context.ClubManagerApplications
                .FirstOrDefaultAsync(a => a.Id == id);

            if (application == null)
                return NotFound();

            // 2. Only Pending applications can be rejected.
            if (application.Status != ClubManagerApplicationStatus.Pending)
            {
                TempData["ErrorMessage"] =
                    "This application has already been reviewed.";

                return RedirectToAction(nameof(Index));
            }

            // 3. Validate the rejection reason.
            rejectionReason = rejectionReason?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(rejectionReason))
            {
                TempData["ErrorMessage"] =
                    "Please provide a reason for rejecting the application.";

                return RedirectToAction(nameof(Details), new { id });
            }

            if (rejectionReason.Length > 500)
            {
                TempData["ErrorMessage"] =
                    "Rejection reason cannot exceed 500 characters.";

                return RedirectToAction(nameof(Details), new { id });
            }

            // 4. Identify the authenticated Admin.
            var reviewerId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(reviewerId))
                return Challenge();

            // 5. Record the rejection.
            application.Status = ClubManagerApplicationStatus.Rejected;
            application.RejectionReason = rejectionReason;
            application.ReviewedByUserId = reviewerId;
            application.ReviewedOnUtc = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Application rejected successfully.";

            return RedirectToAction(nameof(Index));
        }

    }
}
