
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SportSphere.Data;
using SportSphere.Models;
using SportSphere.ViewModels;
using System.Data;

namespace SportSphere.Controllers
{
    [Authorize(Roles = "Admin")]
    public class SportsController : Controller
    {
        private readonly SportSphereContext _context;

        public SportsController(SportSphereContext context)
        {
            _context = context;
        }

        // Display all sports
        public async Task<IActionResult> Index()
        {
            var sports = await _context.Sports
                .OrderBy(s => s.Name)
                .ToListAsync();

            return View(sports);
        }
        //Normalise the spellings of sport
        private static string NormalizeSportName(string name)
        {
            return string.Concat(name
                .Where(c => !char.IsWhiteSpace(c)))
                .ToUpperInvariant();
        }


        // Display the Add Sport form
        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        // Save the new sport
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(SportFormViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            string sportName = model.Name.Trim();

            string normalizedName = NormalizeSportName(sportName);

            var existingSports = await _context.Sports
                                .Select(s => s.Name)
                                .ToListAsync();

            bool alreadyExists = existingSports
                    .Any(name => NormalizeSportName(name) == normalizedName);

            if (alreadyExists)
            {
                ModelState.AddModelError(
                    nameof(model.Name),
                    "This sport already exists.");

                return View(model);
            }

            var sport = new Sport
            {
                Name = sportName,
                NormalizedName = NormalizeSportName(sportName),
                Description = model.Description?.Trim(),
                IsActive = true
            };

            //_context.Sports.Add(sport);
            //await _context.SaveChangesAsync();

            _context.Sports.Add(sport);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (
                ex.InnerException is SqlException sqlEx &&
                (sqlEx.Number == 2601 || sqlEx.Number == 2627))
            {
                //2601: Duplicate key in a unique index.
                //2627: Violation of a unique constraint or primary key.
                ModelState.AddModelError(
                    nameof(model.Name),
                    "A sport with this name already exists.");

                return View(model);
            }
            TempData["Success"] = "Sport added successfully.";

            return RedirectToAction(nameof(Index));
        }

        // Display the Edit Sport form
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var sport = await _context.Sports.FindAsync(id);

            if (sport == null)
                return NotFound();

            var model = new SportFormViewModel
            {
                Name = sport.Name,
                Description = sport.Description
            };

            return View(model);
        }

        // Update sport details
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id, SportFormViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var sport = await _context.Sports.FindAsync(id);

            if (sport == null)
                return NotFound();

            string sportName = model.Name.Trim();

            string normalizedName = NormalizeSportName(sportName);

            var existingSports = await _context.Sports
                                .Where(s => s.Id != id)
                                .Select(s => s.Name)
                                .ToListAsync();

            bool alreadyExists = existingSports
                    .Any(name => NormalizeSportName(name) == normalizedName);

            if (alreadyExists)
            {
                ModelState.AddModelError(
                    nameof(model.Name),
                    "Another sport with this name already exists.");

                return View(model);
            }

            sport.Name = sportName;
            sport.NormalizedName = NormalizeSportName(sportName);
            sport.Description = model.Description?.Trim();

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (
                ex.InnerException is SqlException sqlEx &&
                (sqlEx.Number == 2601 || sqlEx.Number == 2627))
            {
                ModelState.AddModelError(
                    nameof(model.Name),
                    "Another sport with this name already exists.");

                return View(model);
            }
            TempData["Success"] = "Sport updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // Activate or deactivate a sport
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var sport = await _context.Sports.FindAsync(id);

            if (sport == null)
                return NotFound();

            sport.IsActive = !sport.IsActive; // if activate , it will deactivate and if deactivate then it will activate

            await _context.SaveChangesAsync();

            TempData["Success"] = sport.IsActive
                ? "Sport activated successfully."
                : "Sport deactivated successfully.";

            return RedirectToAction(nameof(Index));
        }
    }
}
