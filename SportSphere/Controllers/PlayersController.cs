
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SportSphere.Data;
using SportSphere.Models;
using SportSphere.ViewModels;
using System.Security.Claims;

namespace SportSphere.Controllers
{
    [Authorize]
    public class PlayersController : Controller
    {
        // Dependency Injection
        private readonly SportSphereContext _context;

        public PlayersController(SportSphereContext context)
        {
            _context = context;
        }

        private async Task<int?> GetCurrentManagerClubIdAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return null;

            var assignment = await _context.ClubManagers
                .FirstOrDefaultAsync(cm =>
                    cm.UserId == userId &&
                    cm.IsActive && cm.DeactivatedOnUtc == null);

            return assignment?.ClubId;
        }



        // GET: Players
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            var players = await _context.Players
                .Include(p => p.Sport)
                .Include(p => p.Club)
                .Include(p => p.TeamPlayers
                    .Where(tp => tp.LeftOn == null))
                    .ThenInclude(tp => tp.Team)
                .ToListAsync();

            return View(players);
        }

        // GET: Players/MyClubPlayers
        [Authorize(Roles = "ClubManager")]
        public async Task<IActionResult> MyClubPlayers()
        {
            var clubId = await GetCurrentManagerClubIdAsync();

            if (clubId == null)
                return Forbid();

            var players = await _context.Players
                .Where(p => p.ClubId == clubId.Value)
                .Include(p => p.Sport)
                .Include(p => p.Club)
                .Include(p => p.TeamPlayers
                    .Where(tp => tp.LeftOn == null))
                    .ThenInclude(tp => tp.Team)
                .OrderBy(p => p.Name)
                .ToListAsync();

            return View(players);
        }

        // GET: Players/Create
        [Authorize(Roles = "ClubManager")]
        public async Task<IActionResult> Create()
        {
            var clubId = await GetCurrentManagerClubIdAsync();

            if (clubId == null)
                return Forbid();

            var viewModel = new PlayerFormViewModel();

            await PopulateSportsAsync(viewModel, clubId.Value);
            PopulateGenderCategories(viewModel);

            return View(viewModel);
        }


        /// POST: Players/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "ClubManager")]
        public async Task<IActionResult> Create(
            PlayerFormViewModel viewModel)
        {
            var clubId = await GetCurrentManagerClubIdAsync();

            if (clubId == null)
                return Forbid();

            // Validate Date of Birth.
            if (viewModel.DateOfBirth.HasValue)
            {
                var dob = viewModel.DateOfBirth.Value.Date;

                if (dob > DateTime.Today)
                {
                    ModelState.AddModelError(
                        nameof(viewModel.DateOfBirth),
                        "Date of birth cannot be in the future.");
                }
                else
                {
                    int calculatedAge = CalculateAge(dob);

                    if (calculatedAge < 16 || calculatedAge > 60)
                    {
                        ModelState.AddModelError(
                            nameof(viewModel.DateOfBirth),
                            "Player age must be between 16 and 60.");
                    }
                }
            }

            // Validate selected sport.
            var sportIsSupportedByClub = await _context.ClubSports
                .AnyAsync(cs =>
                    cs.ClubId == clubId.Value &&
                    cs.SportId == viewModel.SportId &&
                    cs.Sport.IsActive);

            if (!sportIsSupportedByClub)
            {
                ModelState.AddModelError(
                    nameof(viewModel.SportId),
                    "The selected sport is not supported by your club or is inactive.");
            }

            if (!ModelState.IsValid)
            {
                await PopulateSportsAsync(viewModel, clubId.Value);
                PopulateGenderCategories(viewModel);

                return View(viewModel);
            }

            var player = new Player
            {
                Name = viewModel.Name.Trim(),

                DateOfBirth = viewModel.DateOfBirth!.Value.Date,

                // Temporary compatibility field.
                Age = CalculateAge(viewModel.DateOfBirth.Value),

                // ViewModel GenderCategory maps to entity Gender.
                Gender = viewModel.GenderCategory,

                SportId = viewModel.SportId,
                City = viewModel.City.Trim(),

                // Assigned by the server, never trusted from the form.
                ClubId = clubId.Value
            };

            _context.Players.Add(player);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Player successfully created.";

            return RedirectToAction(nameof(MyClubPlayers));
        }



        // GET: Players/Edit/1
        [Authorize(Roles = "ClubManager")]
        public async Task<IActionResult> Edit(Guid id)
        {
            if (id == Guid.Empty)
                return NotFound();

            var clubId = await GetCurrentManagerClubIdAsync();

            if (clubId == null)
                return Forbid();

            var player = await _context.Players
                .FirstOrDefaultAsync(p =>
                    p.PublicId == id &&
                    p.ClubId == clubId.Value);

            if (player == null)
                return NotFound();

            var viewModel = new PlayerFormViewModel
            {
                Id = player.Id,
                PublicId = player.PublicId,
                Name = player.Name,
                DateOfBirth = player.DateOfBirth,
                GenderCategory = player.Gender,
                SportId = player.SportId,
                City = player.City
            };

            await PopulateSportsAsync(viewModel, clubId.Value);
            PopulateGenderCategories(viewModel);

            return View(viewModel);
        }





        // POST: Players/Edit/1
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "ClubManager")]
        public async Task<IActionResult> Edit(
            Guid id,
            PlayerFormViewModel viewModel)
        {
            // Ensure the URL ID and submitted form ID match.
            if (id == Guid.Empty || id != viewModel.PublicId)
                return NotFound();

            var clubId = await GetCurrentManagerClubIdAsync();

            if (clubId == null)
                return Forbid();

            // Only retrieve a player belonging to this manager's club.
            var player = await _context.Players
                .FirstOrDefaultAsync(p =>
                    p.PublicId == id &&
                    p.ClubId == clubId.Value);

            if (player == null)
                return NotFound();

            // Validate Date of Birth.
            if (viewModel.DateOfBirth.HasValue)
            {
                var dob = viewModel.DateOfBirth.Value.Date;

                if (dob > DateTime.Today)
                {
                    ModelState.AddModelError(
                        nameof(viewModel.DateOfBirth),
                        "Date of birth cannot be in the future.");
                }
                else
                {
                    int calculatedAge = CalculateAge(dob);

                    if (calculatedAge < 16 || calculatedAge > 60)
                    {
                        ModelState.AddModelError(
                            nameof(viewModel.DateOfBirth),
                            "Player age must be between 16 and 60.");
                    }
                }
            }

            // Validate the selected gender.
            if (!Enum.IsDefined(typeof(GenderCategory),
                    viewModel.GenderCategory) ||
                viewModel.GenderCategory == GenderCategory.Unspecified)
            {
                ModelState.AddModelError(
                    nameof(viewModel.GenderCategory),
                    "Please select a valid gender category.");
            }

            // Validate selected sport.
            var sportIsSupportedByClub = await _context.ClubSports
                .AnyAsync(cs =>
                    cs.ClubId == clubId.Value &&
                    cs.SportId == viewModel.SportId &&
                    cs.Sport.IsActive);

            if (!sportIsSupportedByClub)
            {
                ModelState.AddModelError(
                    nameof(viewModel.SportId),
                    "The selected sport is not supported by your club or is inactive.");
            }

            // Check whether changing gender would conflict
            // with the player's current active team.
            bool hasGenderConflict = await _context.TeamPlayers
                .AnyAsync(tp =>
                    tp.PlayerId == player.Id &&
                    tp.LeftOn == null &&
                    tp.Team.GenderCategory != GenderCategory.Unspecified &&
                    tp.Team.GenderCategory != viewModel.GenderCategory);

            if (hasGenderConflict)
            {
                ModelState.AddModelError(
                    nameof(viewModel.GenderCategory),
                    "The selected gender does not match the player's active team.");
            }

            // Check whether changing sport would conflict
            // with the player's current active team.
            bool hasSportConflict = await _context.TeamPlayers
                .AnyAsync(tp =>
                    tp.PlayerId == player.Id &&
                    tp.LeftOn == null &&
                    tp.Team.SportId != viewModel.SportId);

            if (hasSportConflict)
            {
                ModelState.AddModelError(
                    nameof(viewModel.SportId),
                    "The player's sport cannot be changed because it does not match their active team's sport.");
            }


            // Check whether the updated date of birth
            // makes the player ineligible for an active team.
            if (viewModel.DateOfBirth.HasValue &&
                viewModel.DateOfBirth.Value.Date <= DateTime.Today)
            {
                var activeTeamCategories = await _context.TeamPlayers
                    .Where(tp =>
                        tp.PlayerId == player.Id &&
                        tp.LeftOn == null)
                    .Select(tp => new
                    {
                        TeamName = tp.Team.Name,
                        tp.Team.AgeCategory
                    })
                    .ToListAsync();

                var dateOfBirth = viewModel.DateOfBirth.Value.Date;
                var today = DateTime.Today;

                int updatedAge = today.Year - dateOfBirth.Year;

                if (dateOfBirth > today.AddYears(-updatedAge))
                {
                    updatedAge--;
                }

                foreach (var team in activeTeamCategories)
                {
                    if (team.AgeCategory == AgeCategory.Under19 &&
                        updatedAge >= 19)
                    {
                        ModelState.AddModelError(
                            nameof(viewModel.DateOfBirth),
                            $"The updated date of birth makes the player ineligible for the Under19 team '{team.TeamName}'.");
                    }

                    if (team.AgeCategory == AgeCategory.Under21 &&
                        updatedAge >= 21)
                    {
                        ModelState.AddModelError(
                            nameof(viewModel.DateOfBirth),
                            $"The updated date of birth makes the player ineligible for the Under21 team '{team.TeamName}'.");
                    }
                }
            }


            if (!ModelState.IsValid)
            {
                await PopulateSportsAsync(viewModel, clubId.Value);
                PopulateGenderCategories(viewModel);

                return View(viewModel);
            }

            // Update player information.
            player.Name = viewModel.Name.Trim();
            player.DateOfBirth = viewModel.DateOfBirth!.Value.Date;

            // Temporary compatibility field.
            // DateOfBirth remains the source of truth.
            player.Age = CalculateAge(viewModel.DateOfBirth.Value);

            player.Gender = viewModel.GenderCategory;
            player.SportId = viewModel.SportId;
            player.City = viewModel.City.Trim();

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Player successfully updated.";

            return RedirectToAction(nameof(MyClubPlayers));
        }


        // GET: Players/Delete/1
        [Authorize(Roles = "ClubManager")]
        public async Task<IActionResult> Delete(Guid id)
        {
            if (id == Guid.Empty)
                return NotFound();
            var clubId = await GetCurrentManagerClubIdAsync();

            if (clubId == null)
                return Forbid();

            var player = await _context.Players
                .Include(p => p.Sport)
                .FirstOrDefaultAsync(p =>
                    p.PublicId == id &&
                    p.ClubId == clubId.Value);

            if (player == null)
                return NotFound();

            return View(player);
        }

        // POST: Players/Delete/1
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "ClubManager")]
        public async Task<IActionResult> DeleteConfirmed(Guid id)
        {
            if (id == Guid.Empty)
                return NotFound();

            var clubId = await GetCurrentManagerClubIdAsync();

            if (clubId == null)
                return Forbid();

            var player = await _context.Players
                .Include(p => p.Sport)
                .FirstOrDefaultAsync(p =>
                    p.PublicId == id &&
                    p.ClubId == clubId.Value);

            if (player == null)
                return NotFound();

            // Preserve historical team membership records.
            var hasMembershipHistory = await _context.TeamPlayers
                .AnyAsync(tp => tp.PlayerId == player.Id);

            if (hasMembershipHistory)
            {
                ViewBag.ErrorMessage =
                    "This player has team membership history and cannot be permanently deleted.";

                return View("Delete", player);
            }

            _context.Players.Remove(player);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
    "Player successfully deleted.";

            return RedirectToAction(nameof(MyClubPlayers));
        }



        // POST: Players/Deactivate/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "ClubManager")]
        public async Task<IActionResult> Deactivate(Guid id)
        {
            if (id == Guid.Empty)
                return NotFound();

            var clubId = await GetCurrentManagerClubIdAsync();

            if (clubId == null)
                return Forbid();

            var player = await _context.Players.FirstOrDefaultAsync(p =>
                p.PublicId == id &&
                p.ClubId == clubId.Value);

            if (player == null)
                return NotFound();

            if (!player.IsActive)
            {
                TempData["ErrorMessage"] = "Player is already inactive.";
                return RedirectToAction(nameof(MyClubPlayers));
            }
            var hasActiveMatch = await _context.TeamPlayers.AnyAsync(tp =>
    tp.PlayerId == player.Id &&
    tp.LeftOn == null &&
    _context.Matches.Any(m =>
        (m.TeamAId == tp.TeamId || m.TeamBId == tp.TeamId) &&
        (m.Status == MatchStatus.Scheduled ||
         m.Status == MatchStatus.InProgress)));

            if (hasActiveMatch)
            {
                TempData["ErrorMessage"] =
                    "This player cannot be deactivated because their team is assigned to a scheduled or in-progress match.";

                return RedirectToAction(nameof(MyClubPlayers));
            }

            player.IsActive = false;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Player deactivated successfully.";

            return RedirectToAction(nameof(MyClubPlayers));
        }

        // POST: Players/Reactivate/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "ClubManager")]
        public async Task<IActionResult> Reactivate(Guid id)
        {
            if (id == Guid.Empty)
                return NotFound();

            var clubId = await GetCurrentManagerClubIdAsync();

            if (clubId == null)
                return Forbid();

            var player = await _context.Players.FirstOrDefaultAsync(p =>
                p.PublicId == id &&
                p.ClubId == clubId.Value);

            if (player == null)
                return NotFound();

            if (player.IsActive)
            {
                TempData["ErrorMessage"] = "Player is already active.";
                return RedirectToAction(nameof(MyClubPlayers));
            }

            player.IsActive = true;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Player reactivated successfully.";

            return RedirectToAction(nameof(MyClubPlayers));
        }


        private void PopulateGenderCategories(PlayerFormViewModel viewModel)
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
        }

        private int CalculateAge(DateTime dateOfBirth)
        {
            var today = DateTime.Today;

            int age = today.Year - dateOfBirth.Year;

            if (dateOfBirth.Date > today.AddYears(-age))
            {
                age--;
            }

            return age;
        }



        private async Task PopulateSportsAsync(
     PlayerFormViewModel viewModel, int clubId)
        {
            viewModel.AvailableSports = await _context.ClubSports
                .Where(cs =>
                    cs.ClubId == clubId &&
                    cs.Sport.IsActive)
                .OrderBy(cs => cs.Sport.Name)
                .Select(cs => new SelectListItem
                {
                    Value = cs.SportId.ToString(),
                    Text = cs.Sport.Name
                })
                .ToListAsync();
        }

    }
}
