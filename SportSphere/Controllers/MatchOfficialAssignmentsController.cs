
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SportSphere.Data;
using SportSphere.Models;
using SportSphere.ViewModels;

namespace SportSphere.Controllers
{
    [Authorize(Roles = "Admin")]
    public class MatchOfficialAssignmentsController : Controller
    {
        private readonly SportSphereContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public MatchOfficialAssignmentsController(
            SportSphereContext context,
            UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: MatchOfficialAssignments/Assign/5
        [HttpGet]
        public async Task<IActionResult> Assign(int matchId)
        {
            var match = await _context.Matches
                .Include(m => m.Tournament)
                .Include(m => m.TeamA)
                .Include(m => m.TeamB)
                .FirstOrDefaultAsync(m => m.Id == matchId);

            if (match == null)
            {
                return NotFound();
            }

            // Only scheduled matches can receive an official.
            if (match.Status != MatchStatus.Scheduled)
            {
                TempData["ErrorMessage"] =
                    "An official can only be assigned to a scheduled match.";

                return RedirectToAction("Index", "Matches");
            }

            // Retrieve users who have the MatchOfficial role.
            var officials = await _userManager
                .GetUsersInRoleAsync("MatchOfficial");

            // Only activated accounts can be assigned.
            var availableOfficials = officials
                .Where(u => u.EmailConfirmed)
                .OrderBy(u => u.Email)
                .Select(u => new SelectListItem
                {
                    Value = u.Id,
                    Text = u.Email ?? "Unknown email"
                })
                .ToList();

            var viewModel = new MatchOfficialAssignmentViewModel
            {
                MatchId = match.Id,

                MatchDetails =
                    $"{match.Tournament.Name} | " +
                    $"{match.TeamA.Name} vs {match.TeamB.Name} | " +
                    $"{match.StartDateTime:g} | {match.Venue}",

                AvailableOfficials = availableOfficials
            };

            return View(viewModel);
        }


        // POST: MatchOfficialAssignments/Assign
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Assign(
            MatchOfficialAssignmentViewModel model)
        {
            if (!ModelState.IsValid)
            {
                await PopulateAssignmentViewModel(model);
                return View(model);
            }

            // Verify that the match exists.
            var match = await _context.Matches
                .Include(m => m.Tournament)
                .Include(m => m.TeamA)
                .Include(m => m.TeamB)
                .FirstOrDefaultAsync(m => m.Id == model.MatchId);

            if (match == null)
            {
                return NotFound();
            }

            // Only scheduled matches can be assigned.
            if (match.Status != MatchStatus.Scheduled)
            {
                TempData["ErrorMessage"] =
                    "Only scheduled matches can receive an official.";

                return RedirectToAction("Index", "Matches");
            }

            // Check whether this match already has an active official.
            var existingAssignment = await _context.MatchOfficialAssignments
                .AnyAsync(a =>
                    a.MatchId == model.MatchId &&
                    a.DeactivatedOnUtc == null);

            if (existingAssignment)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "This match already has an active MatchOfficial.");

                await PopulateAssignmentViewModel(model);
                return View(model);
            }

            // Find the selected Identity account.
            var official = await _userManager.FindByIdAsync(model.OfficialUserId);

            if (official == null || !official.EmailConfirmed)
            {
                ModelState.AddModelError(
                    nameof(model.OfficialUserId),
                    "The selected official does not have an activated account.");

                await PopulateAssignmentViewModel(model);
                return View(model);
            }

            // Verify the selected account really has the MatchOfficial role.
            var isMatchOfficial = await _userManager
                .IsInRoleAsync(official, "MatchOfficial");

            if (!isMatchOfficial)
            {
                ModelState.AddModelError(
                    nameof(model.OfficialUserId),
                    "The selected account is not a MatchOfficial.");

                await PopulateAssignmentViewModel(model);
                return View(model);
            }


            // Check whether this official already has another active match
            // that overlaps with the selected match.
            var hasScheduleConflict =
                await _context.MatchOfficialAssignments
                    .AnyAsync(a =>
                        a.OfficialUserId == official.Id &&
                        a.DeactivatedOnUtc == null &&
                        a.MatchId != match.Id &&
                        a.Match.Status != MatchStatus.Cancelled &&
                        a.Match.Status != MatchStatus.Completed &&
                        a.Match.StartDateTime < match.EndDateTime &&
                        a.Match.EndDateTime > match.StartDateTime
                    );

            if (hasScheduleConflict)
            {
                ModelState.AddModelError(
                    nameof(model.OfficialUserId),
                    "This official already has another match scheduled " +
                    "during this time period.");

                await PopulateAssignmentViewModel(model);
                return View(model);
            }


            // Get the currently logged-in Admin.
            var adminId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(adminId))
            {
                return Forbid();
            }

            var assignment = new MatchOfficialAssignment
            {
                MatchId = match.Id,
                OfficialUserId = official.Id,
                AssignedByUserId = adminId,
                AssignedOnUtc = DateTime.UtcNow
            };

            _context.MatchOfficialAssignments.Add(assignment);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // The database unique index also protects against
                // simultaneous assignment requests.
                ModelState.AddModelError(
                    string.Empty,
                    "The assignment could not be saved. " +
                    "This match may already have an active official.");

                await PopulateAssignmentViewModel(model);
                return View(model);
            }

            TempData["SuccessMessage"] =
                "MatchOfficial assigned successfully.";

            return RedirectToAction("Index", "Matches");
        }


        private async Task PopulateAssignmentViewModel(
            MatchOfficialAssignmentViewModel model)
        {
            var match = await _context.Matches
                .Include(m => m.Tournament)
                .Include(m => m.TeamA)
                .Include(m => m.TeamB)
                .FirstOrDefaultAsync(m => m.Id == model.MatchId);

            if (match != null)
            {
                model.MatchDetails =
                    $"{match.Tournament.Name} | " +
                    $"{match.TeamA.Name} vs {match.TeamB.Name} | " +
                    $"{match.StartDateTime:g} | {match.Venue}";
            }

            var officials = await _userManager.GetUsersInRoleAsync("MatchOfficial");

            model.AvailableOfficials = officials
                .Where(u => u.EmailConfirmed)
                .OrderBy(u => u.Email)
                .Select(u => new SelectListItem
                {
                    Value = u.Id,
                    Text = u.Email ?? "Unknown email"
                })
                .ToList();
        }

    }
}
