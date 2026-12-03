using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SportSphere.Data;
using SportSphere.Models;
using SportSphere.ViewModels;

namespace SportSphere.Controllers
{

    [Authorize]
    public class TournamentTeamsController : Controller
    {

        private readonly SportSphereContext _context;

        public TournamentTeamsController(SportSphereContext context)
        {
            _context = context;
        }
      

        private async Task PopulateDropDownAsync(TournamentTeamFormViewModel viewModel)
        {
            viewModel.AvailableTournaments = await _context.Tournaments.Where(t => t.EndDate >= DateTime.Today)
                .OrderBy(t => t.StartDate).Select(t => new SelectListItem
                {
                    Value = t.Id.ToString(),
                    Text = t.Name + " (" + t.Sport.Name + ")"
                }).ToListAsync();

            viewModel.AvailableTeams = await _context.Teams.Where(t => t.IsActive).OrderBy(t => t.Name).Select(t => new SelectListItem
            {
                Value = t.Id.ToString(),
                Text = t.Name
            }).ToListAsync();
        }

        // GET: Create
        [Authorize(Roles ="Admin")]
        public async Task<IActionResult> Create()
        {
            var viewModel = new TournamentTeamFormViewModel();

            await PopulateDropDownAsync(viewModel);

            return View(viewModel);
        }

        // POST: Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles ="Admin")]
        public async Task<IActionResult> Create(TournamentTeamFormViewModel viewModel)
        {
            var tournament = await _context.Tournaments.FirstOrDefaultAsync(t => t.Id == viewModel.TournamentId);

            var team = await _context.Teams.FirstOrDefaultAsync(t => t.Id == viewModel.TeamId);

            if(tournament == null)
            {
                ModelState.AddModelError(nameof(viewModel.TournamentId), "Please select a valid tournament.");

            }

            if (team == null || !team.IsActive)
                ModelState.AddModelError(nameof(viewModel.TeamId), "Please select a valid active team.");

            if(tournament != null && team!= null && team.SportId != tournament.SportId)
            {
                ModelState.AddModelError(nameof(viewModel.TeamId), "The team's sport must match the tournament's sport.");
            }

            bool alreadyRegistered = await _context.TournamentTeams.AnyAsync(tt =>
            tt.TournamentId == viewModel.TournamentId && tt.TeamId == viewModel.TeamId);

            if(alreadyRegistered)
            {
                ModelState.AddModelError(nameof(viewModel.TeamId), "This team is already registered for this tournament");

            }

            if (!ModelState.IsValid)
            {
                await PopulateDropDownAsync(viewModel);
                return View(viewModel);
            }

            var registration = new TournamentTeam
            {
                TournamentId = viewModel.TournamentId,
                TeamId = viewModel.TeamId,
                RegisteredOn = DateTime.UtcNow
            };

            _context.TournamentTeams.Add(registration);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Team registered for tournament successfully.";

            return RedirectToAction(nameof(Index));

        }

        public async Task<IActionResult> Index()
        {
            var registrations = await _context.TournamentTeams
                .Include(tt => tt.Tournament)
                    .ThenInclude(t => t.Sport)
                .Include(tt => tt.Team)
                    .ThenInclude(t => t.ClubSport)
                        .ThenInclude(cs => cs.Club)
                .Include(tt => tt.Team)
                     .ThenInclude(t => t.ClubSport)
                        .ThenInclude(cs => cs.Sport)
                .OrderBy(tt => tt.Tournament.Name)
                .ThenBy(tt => tt.Team.Name)
                .ToListAsync();

            return View(registrations);
                
        }

    }
}
