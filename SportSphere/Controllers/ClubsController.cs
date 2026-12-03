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
        public async Task<IActionResult> Edit(int id)
        {
            var club = await _context.Clubs
                .Include(c => c.ClubSports)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (club == null)
            {
                return NotFound();
            }

            var viewModel = new ClubFormViewModel
            {
                Id = club.Id,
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
        public async Task<IActionResult> Edit(int id, ClubFormViewModel viewModel)
        {
            if (id != viewModel.Id)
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
                .FirstOrDefaultAsync(c => c.Id == id);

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
        public async Task<IActionResult> Delete(int id)
        {
            var club = await _context.Clubs
                .Include(c => c.ClubSports)
                .ThenInclude(cs => cs.Sport)
                .FirstOrDefaultAsync(c => c.Id == id);
            if (club == null)
            {
                return NotFound();
            }

            return View(club);
        }

        //Post Delete
        [HttpPost]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var club = await _context.Clubs.FindAsync(id);

            if (club == null)
            {
                return NotFound();
            }

            _context.Clubs.Remove(club);

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Details(int id)
        {
            var club = await _context.Clubs
                .Include(c => c.ClubSports)
                .ThenInclude(cs => cs.Sport)
                .FirstOrDefaultAsync(c => c.Id == id); if (club == null)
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
