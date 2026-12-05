using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportSphere.Data;  // for Dbcontext
using SportSphere.Models;  // for Application data
using Microsoft.AspNetCore.Authorization;
using SportSphere.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;


namespace SportSphere.Controllers
{
    [Authorize]
    public class ClubsController : Controller
    {
        // Dependency Injection
        private readonly SportSphereContext _context;
        
        public ClubsController(SportSphereContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var clubs = await _context.Clubs.Include(c=> c.ClubSports).ThenInclude(cs=>cs.Sport).ToListAsync();

            return View(clubs);
        }

        // GET: Clubs/Create
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            var viewModel = new ClubFormViewModel();

            await PopulateAvailableSportsAsync(viewModel);

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(ClubFormViewModel viewModel)
        {
            await ValidateSelectedSportsAsync(viewModel);

            if (!ModelState.IsValid)
            {
                await PopulateAvailableSportsAsync(viewModel);
                return View(viewModel);
            }

            var club = new Club
            {
                Name = viewModel.Name,
                City = viewModel.City,
                FoundedYear = viewModel.FoundedYear
            };

            foreach (var sportId in viewModel.SelectedSportIds)
            {
                club.ClubSports.Add(new ClubSport
                {
                    SportId = sportId
                });
            }

            _context.Clubs.Add(club);

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }


        //GET: Clubs/Edit/1
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(Guid id)
        {
            var club = await _context.Clubs
                .Include(c => c.ClubSports)
                .FirstOrDefaultAsync(c => c.PublicId == id);

            if (club == null)
            {
                return NotFound();
            }

            var viewModel = new ClubFormViewModel
            {
                Id = club.Id,
                PublicId=club.PublicId,
                Name = club.Name,
                City = club.City,
                FoundedYear = club.FoundedYear,

                SelectedSportIds = club.ClubSports
                    .Select(cs => cs.SportId)
                    .ToList()
            };

            await PopulateAvailableSportsAsync(viewModel);

            return View(viewModel);
        }

        //Post Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(Guid id, ClubFormViewModel viewModel)
        {
            // Ensure the route GUID matches the submitted GUID.
            if (id == Guid.Empty || id != viewModel.PublicId)
            {
                return NotFound();
            }

            await ValidateSelectedSportsAsync(viewModel);

            if (!ModelState.IsValid)
            {
                await PopulateAvailableSportsAsync(viewModel);
                return View(viewModel);
            }

            var club = await _context.Clubs
                .Include(c => c.ClubSports)
                .FirstOrDefaultAsync(c => c.PublicId == id);

            if (club == null)
            {
                return NotFound();
            }

            // Update only the permitted club properties.
            club.Name = viewModel.Name;
            club.City = viewModel.City;
            club.FoundedYear = viewModel.FoundedYear;

            var selectedIds = viewModel.SelectedSportIds.Distinct().ToList();

            // Remove sports that are no longer selected.
            var sportsToRemove = club.ClubSports
                .Where(cs => !selectedIds.Contains(cs.SportId))
                .ToList();

            var removedSportIds = sportsToRemove
                    .Select(cs => cs.SportId)
                    .ToList();

            bool hasTeamsUsingRemovedSports = await _context.Teams
                .AnyAsync(t =>
                    t.ClubId == club.Id &&
                    removedSportIds.Contains(t.SportId));

            if (hasTeamsUsingRemovedSports)
            {
                ModelState.AddModelError(
                    nameof(viewModel.SelectedSportIds),
                    "You cannot remove a sport that is already used by one of this club's teams.");

                await PopulateAvailableSportsAsync(viewModel);
                return View(viewModel);
            }

            _context.ClubSports.RemoveRange(sportsToRemove);

            // Add newly selected sports.
            var existingIds = club.ClubSports
                .Select(cs => cs.SportId)
                .ToList();

            foreach (var sportId in selectedIds.Where(id => !existingIds.Contains(id)))
            {
                club.ClubSports.Add(new ClubSport
                {
                    ClubId = club.Id,
                    SportId = sportId
                });
            }

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }


        //GET : Clubs/Delete/1
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(Guid id)
        {
            var club = await _context.Clubs
                .Include(c => c.ClubSports)
                .ThenInclude(cs => cs.Sport)
                .FirstOrDefaultAsync(c => c.PublicId == id);
            if (club == null)
            {
                return NotFound();
            }

            return View(club);
        }

        //Post Delete
        // POST: Delete
        [HttpPost]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(Guid id)
        {
            if (id == Guid.Empty)
            {
                return NotFound();
            }

            var club = await _context.Clubs
                .FirstOrDefaultAsync(c => c.PublicId == id);

            if (club == null)
            {
                return NotFound();
            }

            // A club cannot be deleted while teams are assigned to it.
            bool hasTeams = await _context.Teams
                .AnyAsync(t => t.ClubId == club.Id);

            if (hasTeams)
            {
                TempData["ErrorMessage"] =
                    "This club cannot be deleted because teams are assigned to it. Remove or reassign the teams before deleting the club.";

                return RedirectToAction(nameof(Index));
            }

            // Players also reference their club.
            bool hasPlayers = await _context.Players
                .AnyAsync(p => p.ClubId == club.Id);

            if (hasPlayers)
            {
                TempData["ErrorMessage"] =
                    "This club cannot be deleted because players are assigned to it.";

                return RedirectToAction(nameof(Index));
            }

            _context.Clubs.Remove(club);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Club deleted successfully.";

            return RedirectToAction(nameof(Index));
        }
        public async Task<IActionResult> Details(Guid id)
        {
            var club = await _context.Clubs
                .Include(c => c.ClubSports)
                .ThenInclude(cs => cs.Sport)
                .FirstOrDefaultAsync(c => c.PublicId == id);

            if (club == null)
            {
                return NotFound();
            }

            return View(club);
        }

        private async Task PopulateAvailableSportsAsync(ClubFormViewModel viewModel)
        {
            viewModel.AvailableSports = await _context.Sports
                .Where(s => s.IsActive)
                .OrderBy(s => s.Name)
                .Select(s => new SelectListItem
                {
                    Value = s.Id.ToString(),
                    Text = s.Name
                })
                .ToListAsync();
        }

        private async Task<bool> ValidateSelectedSportsAsync(ClubFormViewModel viewModel)
        {
            var selectedIds = viewModel.SelectedSportIds;

            if (selectedIds == null || selectedIds.Count == 0)
            {
                ModelState.AddModelError(
                    nameof(viewModel.SelectedSportIds),
                    "Please select at least one sport.");

                return false;
            }

            var distinctIds = selectedIds.Distinct().ToList();

            var validCount = await _context.Sports.CountAsync(
                s => distinctIds.Contains(s.Id) && s.IsActive);

            if (validCount != selectedIds.Count)
            {
                ModelState.AddModelError(
                    nameof(viewModel.SelectedSportIds),
                    "One or more selected sports are invalid or inactive.");

                return false;
            }

            return true;
        }
    }
}
