using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using SportSphere.Data;
using SportSphere.Models;
using SportSphere.Services;
using SportSphere.ViewModels;
using System.Security.Claims;

namespace SportSphere.Controllers
{

    [Authorize(Roles ="ClubManager")]
    public class TournamentTeamApplicationsController : Controller
    {
        private readonly SportSphereContext _context;
        private readonly ClubManagerAccessService _clubManagerAccess;
        private readonly TournamentNotificationService _notificationService;

        //Dependency injection
        public TournamentTeamApplicationsController(SportSphereContext context 
            ,ClubManagerAccessService clubManagerAccess , TournamentNotificationService notificationService)
        {
            _context = context;
            _clubManagerAccess = clubManagerAccess;
            _notificationService = notificationService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {

            //Get the club assigned to the Logged-in ClubManager
            var clubId = await _clubManagerAccess.GetActiveClubIdAsync(User);
            if(clubId == null)
            {
                return Forbid();
            }

            //Get tournaments that are accepting registrations
            var tournaments = await _context.Tournaments
                .Include(t => t.Sport)
                .Where(t =>
                  t.Status == TournamentStatus.RegistrationOpen && t.RegistrationDeadline.Date >= DateTime.Today)
                .OrderBy(t => t.RegistrationDeadline)
                .ToListAsync();

            var tournamentIds = tournaments.Select(t => t.Id)
                .ToList();
            // Get this club's applications for the displayed tournaments.
            var applications = await _context.TournamentTeamApplications
                .Where(a =>
                    a.ClubId == clubId.Value &&
                    tournamentIds.Contains(a.TournamentId))
                .OrderByDescending(a => a.AppliedOn)
                .ToListAsync();

            // Get tournaments where this club already has an approved registration.
            var registeredTournamentIds = await _context.TournamentTeams
                .Where(tt =>
                    tt.ClubId == clubId.Value &&
                    tournamentIds.Contains(tt.TournamentId))
                .Select(tt => tt.TournamentId)
                .ToListAsync();

            // Prepare the ViewModel for the page.
            var viewModel = tournaments.Select(t =>
            {
                var latestApplication = applications
                    .FirstOrDefault(a => a.TournamentId == t.Id);

                return new TournamentApplicationListViewModel
                {
                    TournamentId = t.Id,
                    TournamentName = t.Name,
                    SportName = t.Sport.Name,
                    Location = t.Location,
                    StartDate = t.StartDate,
                    EndDate = t.EndDate,
                    RegistrationDeadline = t.RegistrationDeadline,

                    ApplicationStatus = latestApplication?.Status,

                    IsAlreadyRegistered =
                        registeredTournamentIds.Contains(t.Id)
                };
            }).ToList();

            return View(viewModel);

            
        }

        [HttpGet]
        public async Task<IActionResult> Apply(int tournamentId)
        {
            var clubId = await _clubManagerAccess.GetActiveClubIdAsync(User);

            if (clubId == null)
                return Forbid();

            var tournament = await _context.Tournaments
                .Include(t => t.Sport)
                .FirstOrDefaultAsync(t => t.Id == tournamentId);

            if (tournament == null)
                return NotFound();

            if (tournament.Status != TournamentStatus.RegistrationOpen ||
                tournament.RegistrationDeadline.Date < DateTime.Today ||
                tournament.StartDate.Date < DateTime.Today)
            {
                TempData["ErrorMessage"] = "This tournament is not accepting applications.";
                return RedirectToAction(nameof(Index));
            }

            var alreadyApplied = await _context.TournamentTeamApplications
                .AnyAsync(a =>
                    a.TournamentId == tournamentId &&
                    a.ClubId == clubId.Value &&
                    (a.Status == "Pending" || a.Status == "Approved"));

            var alreadyRegistered = await _context.TournamentTeams
                .AnyAsync(tt =>
                    tt.TournamentId == tournamentId &&
                    tt.ClubId == clubId.Value);

            if (alreadyApplied || alreadyRegistered)
            {
                TempData["ErrorMessage"] =
                    "Your club already has an application or registration for this tournament.";

                return RedirectToAction(nameof(Index));
            }

            // Explicitly verify that the club supports this tournament's sport.
            var clubSupportsSport = await _context.ClubSports
                .AnyAsync(cs =>
                    cs.ClubId == clubId.Value &&
                    cs.SportId == tournament.SportId);

            if (!clubSupportsSport)
            {
                TempData["ErrorMessage"] =
                    "Your club does not support this tournament's sport.";

                return RedirectToAction(nameof(Index));
            }

            var teams = await _context.Teams
                .Where(t =>
                    t.ClubId == clubId.Value &&
                    t.SportId == tournament.SportId &&
                    t.IsActive)
                .OrderBy(t => t.Name)
                .ToListAsync();

            var viewModel = new TournamentTeamApplicationFormViewModel
            {
                TournamentId = tournament.Id,
                TournamentName = tournament.Name,
                SportName = tournament.Sport.Name,
                EligibleTeams = teams.Select(t => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
                {
                    Value = t.Id.ToString(),
                    Text = t.Name
                }).ToList()
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Apply(
    TournamentTeamApplicationFormViewModel model)
        {
            var clubId = await _clubManagerAccess.GetActiveClubIdAsync(User);

            if (clubId == null)
                return Forbid();

            var tournament = await _context.Tournaments
                .FirstOrDefaultAsync(t => t.Id == model.TournamentId);

            if (tournament == null)
                return NotFound();

            // Validate tournament eligibility configuration.
            if (tournament.EligibilityDate == null ||
                tournament.GenderCategory == GenderCategory.Unspecified ||
                tournament.AgeCategory == AgeCategory.Unspecified ||
                tournament.MinPlayers <= 0 ||
                tournament.MaxPlayers < tournament.MinPlayers)
            {
                TempData["ErrorMessage"] =
                    "This tournament's eligibility rules are not properly configured. Please contact the Admin.";

                return RedirectToAction(nameof(Index));
            }

            if (tournament.Status != TournamentStatus.RegistrationOpen ||
                tournament.RegistrationDeadline.Date < DateTime.Today||
                tournament.StartDate.Date < DateTime.Today)
            {
                TempData["ErrorMessage"] =
                    "This tournament is no longer accepting applications.";

                return RedirectToAction(nameof(Index));
            }

            if (!ModelState.IsValid || model.SelectedTeamId == null)
            {
                return await BuildApplyView(model, tournament, clubId.Value);
            }

            var alreadyApplied = await _context.TournamentTeamApplications
                .AnyAsync(a =>
                    a.TournamentId == tournament.Id &&
                    a.ClubId == clubId.Value &&
                    (a.Status == "Pending" || a.Status == "Approved"));

            var alreadyRegistered = await _context.TournamentTeams
                .AnyAsync(tt =>
                    tt.TournamentId == tournament.Id &&
                    tt.ClubId == clubId.Value);

            if (alreadyApplied || alreadyRegistered)
            {
                TempData["ErrorMessage"] =
                    "Your club has already applied or registered for this tournament.";

                return RedirectToAction(nameof(Index));
            }

            var clubSupportsSport = await _context.ClubSports
                .AnyAsync(cs =>
                    cs.ClubId == clubId.Value &&
                    cs.SportId == tournament.SportId);

            var selectedTeam = await _context.Teams
                .FirstOrDefaultAsync(t =>
                    t.Id == model.SelectedTeamId.Value &&
                    t.ClubId == clubId.Value &&
                    t.SportId == tournament.SportId &&
                    t.IsActive);

            if (!clubSupportsSport || selectedTeam == null)
            {
                ModelState.AddModelError(
                    nameof(model.SelectedTeamId),
                    "Please select an active team from your club that supports this tournament's sport.");

                return await BuildApplyView(model, tournament, clubId.Value);
            }


            if (selectedTeam != null)
            {
                // Validate team gender against tournament gender.
                if (selectedTeam.GenderCategory != tournament.GenderCategory)
                {
                    ModelState.AddModelError(
                        nameof(model.SelectedTeamId),
                        "The team's gender category does not match the tournament.");
                }

                // Validate team age category against tournament age category.
                if (selectedTeam.AgeCategory != tournament.AgeCategory)
                {
                    ModelState.AddModelError(
                        nameof(model.SelectedTeamId),
                        "The team's age category does not match the tournament.");
                }

                if (!ModelState.IsValid)
                {
                    return await BuildApplyView(
                        model,
                        tournament,
                        clubId.Value);
                }
            }


            if (selectedTeam != null)
            {
                // Count only currently active team members.
                int activePlayerCount = await _context.TeamPlayers
                    .CountAsync(tp =>
                        tp.TeamId == selectedTeam.Id &&
                        tp.LeftOn == null);

                if (activePlayerCount < tournament.MinPlayers)
                {
                    ModelState.AddModelError(
                        nameof(model.SelectedTeamId),
                        $"This team needs at least {tournament.MinPlayers} active players. " +
                        $"Currently, it has {activePlayerCount}.");
                }
                else if (activePlayerCount > tournament.MaxPlayers)
                {
                    ModelState.AddModelError(
                        nameof(model.SelectedTeamId),
                        $"This team exceeds the maximum squad size of {tournament.MaxPlayers} players.");
                }

                if (!ModelState.IsValid)
                {
                    return await BuildApplyView(
                        model,
                        tournament,
                        clubId.Value);
                }
            }


            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return Forbid();

            var application = new TournamentTeamApplication
            {
                TournamentId = tournament.Id,
                TeamId = selectedTeam.Id,
                ClubId = clubId.Value,
                AppliedByUserId = userId,
                AppliedOn = DateTime.UtcNow,
                Status = "Pending"
            };

            _context.TournamentTeamApplications.Add(application);

            // Save the application first so it receives its database ID.
            await _context.SaveChangesAsync();

            // Retrieve the club name for the notification message.
            var clubName = await _context.Clubs
                .Where(c => c.Id == clubId.Value)
                .Select(c => c.Name)
                .SingleAsync();

            // Notify all Admin users.
            await _notificationService.NotifyTournamentApplicationSubmittedAsync(
                application.Id,
                clubName,
                selectedTeam.Name,
                tournament.Name);

            TempData["SuccessMessage"] =
                "Tournament application submitted successfully.";

            return RedirectToAction(nameof(Index));
        }

        private async Task<IActionResult> BuildApplyView(
    TournamentTeamApplicationFormViewModel model,
    Tournament tournament,
    int clubId)
        {
            var teams = await _context.Teams
                .Where(t =>
                    t.ClubId == clubId &&
                    t.SportId == tournament.SportId &&
                    t.IsActive)
                .OrderBy(t => t.Name)
                .ToListAsync();

            model.TournamentName = tournament.Name;
            model.SportName = await _context.Sports
                .Where(s => s.Id == tournament.SportId)
                .Select(s => s.Name)
                .FirstOrDefaultAsync() ?? string.Empty;

            model.EligibleTeams = teams.Select(t =>
                new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
                {
                    Value = t.Id.ToString(),
                    Text = t.Name
                }).ToList();

            return View("Apply", model);
        }



        [HttpGet]
        public async Task<IActionResult> MyApplications()
        {
            var clubId = await _clubManagerAccess.GetActiveClubIdAsync(User);

            if (clubId == null)
            {
                return Forbid();
            }

            var applications = await _context.TournamentTeamApplications
                .Where(a => a.ClubId == clubId.Value)
                .OrderByDescending(a => a.AppliedOn)
                .Select(a => new MyTournamentApplicationViewModel
                {
                    ApplicationId = a.Id,
                    TournamentName = a.Tournament.Name,
                    TeamName = a.Team.Name,
                    SportName = a.Tournament.Sport.Name,
                    AppliedOn = a.AppliedOn,
                    Status = a.Status,
                    RejectionReason = a.RejectionReason,
                    ReviewedOn = a.ReviewedOn
                })
                .ToListAsync();

            return View(applications);
        }
    }
}
