using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using SportSphere.Data;
using SportSphere.ViewModels;
using SportSphere.Models;

namespace SportSphere.Controllers
{
    [Authorize(Roles ="Admin")]
    public class AdminTournamentApplicationsController : Controller
    {
        private readonly SportSphereContext _context;

        //constructor
        public AdminTournamentApplicationsController(SportSphereContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var applications = await (from a in _context.TournamentTeamApplications
                                      join c in _context.Clubs
                                      on a.ClubId equals c.Id
                                      where a.Status == "Pending"
                                      orderby a.AppliedOn
                                      select new AdminTournamentApplicationViewModel
                                      {
                                          ApplicationId = a.Id,
                                          TournamentName = a.Tournament.Name,
                                          SportName = a.Tournament.Sport.Name,
                                          TeamName = a.Team.Name,
                                          ClubName = c.Name,
                                          AppliedByUserName = a.AppliedByUser.UserName ?? "Unknown",
                                          AppliedOn = a.AppliedOn,
                                          Status = a.Status,
                                          RejectionReason = a.RejectionReason

                                      }).ToListAsync();


            return View(applications);
        }

        //Approve

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            var application = await _context.TournamentTeamApplications
                .FirstOrDefaultAsync(a => a.Id == id);

            if (application == null)
            {
                return NotFound();
            }

            if (application.Status != "Pending")
            {
                TempData["Error"] = "This application has already been reviewed.";
                return RedirectToAction(nameof(Index));
            }

            var tournament = await _context.Tournaments
                .FirstOrDefaultAsync(t => t.Id == application.TournamentId);

            var team = await _context.Teams
                .FirstOrDefaultAsync(t => t.Id == application.TeamId);

            if (tournament == null || team == null)
            {
                return NotFound();
            }

            if (tournament.Status != TournamentStatus.RegistrationOpen ||
                tournament.RegistrationDeadline.Date < DateTime.Today)
            {
                TempData["Error"] = "Registration is no longer open for this tournament.";
                return RedirectToAction(nameof(Index));
            }

            if (!team.IsActive ||
                team.ClubId != application.ClubId ||
                team.SportId != tournament.SportId)
            {
                TempData["Error"] = "The team is no longer eligible for this tournament.";
                return RedirectToAction(nameof(Index));
            }

            var clubSupportsSport = await _context.ClubSports
                .AnyAsync(cs =>
                    cs.ClubId == application.ClubId &&
                    cs.SportId == tournament.SportId);

            if (!clubSupportsSport)
            {
                TempData["Error"] = "The applying club no longer supports this sport.";
                return RedirectToAction(nameof(Index));
            }

            var alreadyRegistered = await _context.TournamentTeams
                .AnyAsync(tt =>
                    tt.TournamentId == application.TournamentId &&
                    tt.ClubId == application.ClubId);

            if (alreadyRegistered)
            {
                TempData["Error"] = "This club already has a team registered for this tournament.";
                return RedirectToAction(nameof(Index));
            }

            var userId = User.FindFirst(
                System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userId))
            {
                return Forbid();
            }

            application.Status = "Approved";
            application.ReviewedByUserId = userId;
            application.ReviewedOn = DateTime.UtcNow;

            _context.TournamentTeams.Add(new TournamentTeam
            {
                TournamentId = application.TournamentId,
                TeamId = application.TeamId,
                ClubId = application.ClubId,
                RegisteredOn = DateTime.UtcNow
            });
            try {
                await _context.SaveChangesAsync();

                TempData["Success"] = "Application approved and team registered successfully.";

                
            }

            catch(DbUpdateConcurrencyException )
            {
                TempData["Error"] = "This application was already modified by another administrator. Please refresh and review the latest status.";

            }
            return RedirectToAction(nameof(Index));

        }


        //Reject

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id, string rejectionReason)
        {
            var application = await _context.TournamentTeamApplications
                .FirstOrDefaultAsync(a => a.Id == id);

            if (application == null)
            {
                return NotFound();
            }

            if (application.Status != "Pending")
            {
                TempData["Error"] = "This application has already been reviewed.";
                return RedirectToAction(nameof(Index));
            }

            if (string.IsNullOrWhiteSpace(rejectionReason))
            {
                TempData["Error"] = "Please provide a reason for rejection.";
                return RedirectToAction(nameof(Index));
            }

            rejectionReason = rejectionReason.Trim();

            if (rejectionReason.Length > 500)
            {
                TempData["Error"] = "The rejection reason cannot exceed 500 characters.";
                return RedirectToAction(nameof(Index));
            }

            var userId = User.FindFirst(
                System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userId))
            {
                return Forbid();
            }

            application.Status = "Rejected";
            application.RejectionReason = rejectionReason;
            application.ReviewedByUserId = userId;
            application.ReviewedOn = DateTime.UtcNow;

            try 
            {
                await _context.SaveChangesAsync();

                TempData["Success"] = "Application rejected successfully.";
            }
            catch(DbUpdateConcurrencyException)
            {
                TempData["Error"] = "This application was already modified by another administrator. Please refresh and review the latest status.";
            }
            

            return RedirectToAction(nameof(Index));
        }

    }
}
