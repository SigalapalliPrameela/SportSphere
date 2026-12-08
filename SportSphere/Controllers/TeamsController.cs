
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using SportSphere.Data;
using SportSphere.Models;
using SportSphere.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;
using SportSphere.Services;

namespace SportSphere.Controllers
{
    [Authorize]
    public class TeamsController : Controller
    {
        private readonly SportSphereContext _context;
        private readonly ClubManagerAccessService _clubManagerAccess;

        public TeamsController(
            SportSphereContext context,
            ClubManagerAccessService clubManagerAccess)
        {
            _context = context;
            _clubManagerAccess = clubManagerAccess;
        }

        public async Task<IActionResult> Index()
        {
            var query = _context.Teams
                .Include(t => t.ClubSport)
                    .ThenInclude(cs => cs.Club)
                .Include(t => t.ClubSport)
                    .ThenInclude(cs => cs.Sport)
                .AsQueryable();

            // ClubManagers can view only their own club's teams.
            if (User.IsInRole("ClubManager"))
            {
                var clubId = await _clubManagerAccess
                    .GetActiveClubIdAsync(User);

                if (clubId == null)
                    return Forbid();

                query = query.Where(t => t.ClubId == clubId.Value);
            }

            var teams = await query.ToListAsync();

            return View(teams);
        }

        private async Task PopulateClubSportsAsync(
            TeamFormViewModel viewModel,
            int? managerClubId = null)
        {
            var query = _context.ClubSports
                .Include(cs => cs.Club)
                .Include(cs => cs.Sport)
                .Where(cs => cs.Sport.IsActive);

            if (managerClubId.HasValue)
            {
                // Manager sees only sports associated with their club.
                viewModel.AvailableClubSports = await query
                    .Where(cs => cs.ClubId == managerClubId.Value)
                    .OrderBy(cs => cs.Sport.Name)
                    .Select(cs => new SelectListItem
                    {
                        Value = cs.SportId.ToString(),
                        Text = cs.Sport.Name
                    })
                    .ToListAsync();
            }
            else
            {
                // Admin can select any valid club-sport combination.
                viewModel.AvailableClubSports = await query
                    .OrderBy(cs => cs.Club.Name)
                    .Select(cs => new SelectListItem
                    {
                        Value = cs.ClubId + ":" + cs.SportId,
                        Text = cs.Club.Name + " - " + cs.Sport.Name
                    })
                    .ToListAsync();
            }
        }


        private void PopulateTeamCategories(TeamFormViewModel viewModel)
        {
            viewModel.AvailableGenderCategories =
                Enum.GetValues<GenderCategory>()
                    .Where(g => g != GenderCategory.Unspecified)
                    .Select(g => new SelectListItem
                    {
                        Value = ((int)g).ToString(),
                        Text = g.ToString()
                    })
                    .ToList();

            viewModel.AvailableAgeCategories =
                Enum.GetValues<AgeCategory>()
                    .Where(a => a != AgeCategory.Unspecified)
                    .Select(a => new SelectListItem
                    {
                        Value = ((int)a).ToString(),
                        Text = a.ToString()
                    })
                    .ToList();
        }

        private void PopulateTeamCategories(TeamEditViewModel viewModel)
        {
            viewModel.AvailableGenderCategories =
                Enum.GetValues<GenderCategory>()
                    .Where(g => g != GenderCategory.Unspecified)
                    .Select(g => new SelectListItem
                    {
                        Value = ((int)g).ToString(),
                        Text = g.ToString()
                    })
                    .ToList();

            viewModel.AvailableAgeCategories =
                Enum.GetValues<AgeCategory>()
                    .Where(a => a != AgeCategory.Unspecified)
                    .Select(a => new SelectListItem
                    {
                        Value = ((int)a).ToString(),
                        Text = a.ToString()
                    })
                    .ToList();
        }


        // GET: Teams/Create
        [Authorize(Roles = "ClubManager")]
        public async Task<IActionResult> Create()
        {
            var viewModel = new TeamFormViewModel();

            int? managerClubId = null;

            if (User.IsInRole("ClubManager"))
            {
                managerClubId = await _clubManagerAccess
                    .GetActiveClubIdAsync(User);

                if (managerClubId == null)
                    return Forbid();
            }

            await PopulateClubSportsAsync(viewModel, managerClubId);
            PopulateTeamCategories(viewModel);

            return View(viewModel);
        }

        // POST: Teams/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "ClubManager")]
        public async Task<IActionResult> Create(
            TeamFormViewModel viewModel)
        {
            int clubId;
            int sportId;

            if (User.IsInRole("ClubManager"))
            {
                var managerClubId = await _clubManagerAccess
                    .GetActiveClubIdAsync(User);

                if (managerClubId == null)
                    return Forbid();

                clubId = managerClubId.Value;

                // Manager submits only the SportId.
                if (!int.TryParse(
                    viewModel.SelectedClubSport,
                    out sportId))
                {
                    ModelState.AddModelError(
                        nameof(viewModel.SelectedClubSport),
                        "Please select a valid sport.");
                }
            }
            else
            {
                // Admin submits ClubId:SportId.
                var selectedValues =
                    viewModel.SelectedClubSport?.Split(':');

                if (selectedValues == null ||
                    selectedValues.Length != 2 ||
                    !int.TryParse(selectedValues[0], out clubId) ||
                    !int.TryParse(selectedValues[1], out sportId))
                {
                    clubId = 0;
                    sportId = 0;

                    ModelState.AddModelError(
                        nameof(viewModel.SelectedClubSport),
                        "Please select a valid club and sport.");
                }
            }

            // Verify that the selected club-sport relationship exists.
            if (clubId > 0 && sportId > 0)
            {
                var relationshipExists = await _context.ClubSports
                    .AnyAsync(cs =>
                        cs.ClubId == clubId &&
                        cs.SportId == sportId &&
                        cs.Sport.IsActive);

                if (!relationshipExists)
                {
                    ModelState.AddModelError(
                        nameof(viewModel.SelectedClubSport),
                        "The selected club and sport combination is invalid.");
                }
            }

            if (!Enum.IsDefined(typeof(GenderCategory), viewModel.GenderCategory) ||
    viewModel.GenderCategory == GenderCategory.Unspecified)
            {
                ModelState.AddModelError(
                    nameof(viewModel.GenderCategory),
                    "Please select a valid gender category.");
            }

            if (!Enum.IsDefined(typeof(AgeCategory), viewModel.AgeCategory) ||
                viewModel.AgeCategory == AgeCategory.Unspecified)
            {
                ModelState.AddModelError(
                    nameof(viewModel.AgeCategory),
                    "Please select a valid age category.");
            }

            if (!ModelState.IsValid)
            {
                int? managerClubId = null;

                if (User.IsInRole("ClubManager"))
                {
                    managerClubId = await _clubManagerAccess
                        .GetActiveClubIdAsync(User);

                    if (managerClubId == null)
                        return Forbid();
                }

                await PopulateClubSportsAsync(
                    viewModel, managerClubId);

                PopulateTeamCategories(viewModel);


                return View(viewModel);
            }

            var team = new Team
            {
                Name = viewModel.Name,
                ClubId = clubId,
                SportId = sportId,
                
                 GenderCategory = viewModel.GenderCategory,
                AgeCategory = viewModel.AgeCategory,
                IsActive = true
            };

            _context.Teams.Add(team);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Team successfully created.";

            return RedirectToAction(nameof(Index));
        }


        // GET: Teams/Edit/5
        [HttpGet]
        [Authorize(Roles = "ClubManager")]
        public async Task<IActionResult> Edit(Guid id)
        {
            if(id == Guid.Empty)
            {
                return NotFound();
            }
            var clubId = await _clubManagerAccess
                .GetActiveClubIdAsync(User);

            if (clubId == null)
                return Forbid();

            // Only retrieve a team belonging to this manager's club.
            var team = await _context.Teams
                .FirstOrDefaultAsync(t =>
                    t.PublicId == id &&
                    t.ClubId == clubId.Value);

            if (team == null)
                return NotFound();

            var viewModel = new TeamEditViewModel
            {
                Id = team.Id,
                PublicId = team.PublicId,
                Name = team.Name,
                GenderCategory = team.GenderCategory,
                AgeCategory = team.AgeCategory
            };

            PopulateTeamCategories(viewModel);

            return View(viewModel);
        }



        // POST: Teams/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "ClubManager")]
        public async Task<IActionResult> Edit(
            Guid id,
            TeamEditViewModel viewModel)
        {

            if(id == Guid.Empty || id!= viewModel.PublicId)
            {
                return NotFound();
            }
            var clubId = await _clubManagerAccess
                .GetActiveClubIdAsync(User);

            if (clubId == null)
                return Forbid();

            // Verify that this team belongs to the manager.
            var team = await _context.Teams
                .FirstOrDefaultAsync(t =>
                    t.PublicId == id &&
                    t.ClubId == clubId.Value);

            if (team == null)
                return NotFound();

            if (!ModelState.IsValid)
            {
                PopulateTeamCategories(viewModel);
                return View(viewModel);
            }

            // Check whether this team has any tournament history.
            bool hasApplications =
                await _context.TournamentTeamApplications
                    .AnyAsync(a => a.TeamId == team.Id);

            bool hasRegisteredTournaments =
                await _context.TournamentTeams
                    .AnyAsync(tt => tt.TeamId == team.Id);

            bool categoriesAreLocked =
                hasApplications || hasRegisteredTournaments;

            // Do not allow category changes after tournament involvement.
            if (categoriesAreLocked &&
                (team.GenderCategory != viewModel.GenderCategory ||
                 team.AgeCategory != viewModel.AgeCategory))
            {
                ModelState.AddModelError(
                    nameof(viewModel.GenderCategory),
                    "Gender category cannot be changed because this team has tournament history.");

                ModelState.AddModelError(
                    nameof(viewModel.AgeCategory),
                    "Age category cannot be changed because this team has tournament history.");

                PopulateTeamCategories(viewModel);
                return View(viewModel);
            }

            // Update permitted fields.
            team.Name = viewModel.Name.Trim();

            if (!categoriesAreLocked)
            {
                team.GenderCategory = viewModel.GenderCategory;
                team.AgeCategory = viewModel.AgeCategory;
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Team successfully updated.";

            return RedirectToAction(nameof(Index));
        }

        // POST: Teams/Deactivate/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "ClubManager")]
        public async Task<IActionResult> Deactivate(Guid id)
        {
            if (id == Guid.Empty)
                return NotFound();

            var clubId = await _clubManagerAccess.GetActiveClubIdAsync(User);

            if (clubId == null)
                return Forbid();

            var team = await _context.Teams.FirstOrDefaultAsync(t =>
                t.PublicId == id &&
                t.ClubId == clubId.Value);

            if (team == null)
                return NotFound();

            var hasActiveMatch = await _context.Matches.AnyAsync(m =>
    (m.TeamAId == team.Id || m.TeamBId == team.Id) &&
    (m.Status == MatchStatus.Scheduled ||
     m.Status == MatchStatus.InProgress));

            if (hasActiveMatch)
            {
                TempData["ErrorMessage"] =
                    "This team cannot be deactivated because it is assigned to a scheduled or in-progress match.";

                return RedirectToAction(nameof(Index));
            }
            if (!team.IsActive)
            {
                TempData["ErrorMessage"] = "Team is already inactive.";
                return RedirectToAction(nameof(Index));
            }

            team.IsActive = false;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Team deactivated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // POST: Teams/Reactivate/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "ClubManager")]
        public async Task<IActionResult> Reactivate(Guid id)
        {
            if (id == Guid.Empty)
                return NotFound();

            var clubId = await _clubManagerAccess.GetActiveClubIdAsync(User);

            if (clubId == null)
                return Forbid();

            var team = await _context.Teams.FirstOrDefaultAsync(t =>
                t.PublicId == id &&
                t.ClubId == clubId.Value);

            if (team == null)
                return NotFound();

            if (team.IsActive)
            {
                TempData["ErrorMessage"] = "Team is already active.";
                return RedirectToAction(nameof(Index));
            }

            team.IsActive = true;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Team reactivated successfully.";

            return RedirectToAction(nameof(Index));
        }


    }
}
