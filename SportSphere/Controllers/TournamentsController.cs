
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
    public class TournamentsController : Controller
    {
        private readonly SportSphereContext _context;

        public TournamentsController(SportSphereContext context)
        {
            _context = context;
        }

        // Populate the Sport dropdown
        private async Task PopulateSportsAsync(
            TournamentFormViewModel viewModel)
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


        private Task PopulateGenderCategoriesAsync(
            TournamentFormViewModel viewModel)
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

            return Task.CompletedTask;
        }

        private Task PopulateAgeCategoriesAsync(
            TournamentFormViewModel viewModel)
        {
            viewModel.AvailableAgeCategories =
                Enum.GetValues<AgeCategory>()
                    .Where(a => a != AgeCategory.Unspecified)
                    .Select(a => new SelectListItem
                    {
                        Value = ((int)a).ToString(),
                        Text = a.ToString()
                    })
                    .ToList();

            return Task.CompletedTask;
        }



        private async Task PopulateTournamentFormAsync(
            TournamentFormViewModel viewModel)
        {
            await PopulateSportsAsync(viewModel);
            await PopulateGenderCategoriesAsync(viewModel);
            await PopulateAgeCategoriesAsync(viewModel);
        }

        //This ensures all dropdowns are populated whenever we display the form, including when validation fails.


        //Input Validation
        private void ValidateTournamentEligibility(TournamentFormViewModel viewModel)
        {
            if(!Enum.IsDefined(typeof(GenderCategory),viewModel.GenderCategory) || viewModel.GenderCategory == GenderCategory.Unspecified)
            {
                ModelState.AddModelError(nameof(viewModel.GenderCategory), "Please select a valid gender category.");
            }

            if(!Enum.IsDefined(typeof(AgeCategory), viewModel.AgeCategory) ||
        viewModel.AgeCategory == AgeCategory.Unspecified)
            {
                ModelState.AddModelError(nameof(viewModel.AgeCategory), "Please select a valid age category.");
            }

            if(viewModel.MinPlayers > viewModel.MaxPlayers)
            {
                ModelState.AddModelError(nameof(viewModel.MinPlayers), "Minimum squad size cannot be greater than maximum squad size.");
            }

            if(!viewModel.EligibilityDate.HasValue)
            {
                ModelState.AddModelError(nameof(viewModel.EligibilityDate), "Eligibility cut-off date is required.");
            }
        }

        // POST: Close Registration
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CloseRegistration(Guid id)
        {
            var tournament = await _context.Tournaments
                .FirstOrDefaultAsync(t => t.PublicId == id);

            if (tournament == null)
                return NotFound();

            // Registration can only be closed when it is currently open.
            if (tournament.Status != TournamentStatus.RegistrationOpen)
            {
                TempData["ErrorMessage"] =
                    "Only tournaments with open registration can be closed.";

                return RedirectToAction(nameof(Index));
            }

            // Admin is allowed to close registration before the deadline.
            // This also allows registration to be closed after the deadline.
            tournament.Status = TournamentStatus.RegistrationClosed;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Tournament registration closed successfully.";

            return RedirectToAction(nameof(Index));
        }


        // POST: Start Tournament
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> StartTournament(Guid id)
        {
            var tournament = await _context.Tournaments
                .FirstOrDefaultAsync(t => t.PublicId == id);

            if (tournament == null)
                return NotFound();

            // 1. Only a RegistrationClosed tournament can be started.
            if (tournament.Status != TournamentStatus.RegistrationClosed)
            {
                TempData["ErrorMessage"] =
                    "Only tournaments with closed registration can be started.";

                return RedirectToAction(nameof(Index));
            }

            // 2. The tournament must have at least two accepted teams.
            int acceptedTeamCount = await _context.TournamentTeams
                .CountAsync(tt => tt.TournamentId == tournament.Id);

            if (acceptedTeamCount < 2)
            {
                TempData["ErrorMessage"] =
                    "At least two accepted teams are required to start the tournament.";

                return RedirectToAction(nameof(Index));
            }

            // 3. At least one match must be scheduled and not already finished.
            bool hasUpcomingMatch = await _context.Matches
     .AnyAsync(m =>
         m.TournamentId == tournament.Id &&
         m.Status == MatchStatus.Scheduled &&
         m.StartDateTime > DateTime.Now);

            if (!hasUpcomingMatch)
            {
                TempData["ErrorMessage"] =
                    "At least one scheduled match that has not ended is required to start the tournament.";

                return RedirectToAction(nameof(Index));
            }

            // 4. The current date must fall within the tournament date range.
            DateTime today = DateTime.Today;

            if (today < tournament.StartDate.Date ||
                today > tournament.EndDate.Date)
            {
                TempData["ErrorMessage"] =
                    "The tournament can only be started during its scheduled date range.";

                return RedirectToAction(nameof(Index));
            }

            // All checks passed. Start the tournament.
            tournament.Status = TournamentStatus.InProgress;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Tournament started successfully.";

            return RedirectToAction(nameof(Index));
        }


        // Display all tournaments
        public async Task<IActionResult> Index()
        {
            var tournaments = await _context.Tournaments
                .Include(t => t.Sport)
                .OrderBy(t => t.StartDate)
                .ToListAsync();

            return View(tournaments);
        }

        // GET: Create
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            var viewModel = new TournamentFormViewModel();

            await PopulateTournamentFormAsync(viewModel);

            return View(viewModel);
        }

        // POST: Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(
            TournamentFormViewModel viewModel)
        {
            bool sportExists = await _context.Sports.AnyAsync(
                s => s.Id == viewModel.SportId && s.IsActive);

            if (!sportExists)
            {
                ModelState.AddModelError(
                    nameof(viewModel.SportId),
                    "Please select a valid active sport.");
            }
            if (viewModel.RegistrationDeadline.Date >= viewModel.StartDate.Date)
            {
                ModelState.AddModelError(
                    nameof(viewModel.RegistrationDeadline),
                    "Registration deadline must be before the tournament start date.");
            }

            if (viewModel.RegistrationDeadline.Date < DateTime.Today)
            {
                ModelState.AddModelError(
                    nameof(viewModel.RegistrationDeadline),
                    "Registration deadline cannot be in the past.");
            }

            ValidateTournamentEligibility(viewModel);

            if (!ModelState.IsValid)
            {
                await PopulateTournamentFormAsync(viewModel);
                return View(viewModel);
            }

            var tournament = new Tournament
            {
                Name = viewModel.Name,
                SportId = viewModel.SportId,
                Location = viewModel.Location,
                StartDate = viewModel.StartDate,
                EndDate = viewModel.EndDate,
                RegistrationDeadline = viewModel.RegistrationDeadline,

                // New eligibility settings  ---> added afterwards 
                GenderCategory = viewModel.GenderCategory,
                AgeCategory = viewModel.AgeCategory,
                EligibilityDate = viewModel.EligibilityDate!.Value.Date,
                MinPlayers = viewModel.MinPlayers,
                MaxPlayers = viewModel.MaxPlayers

            };

            _context.Tournaments.Add(tournament);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Tournament created successfully.";

            return RedirectToAction(nameof(Index));
        }

        // GET: Edit
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(Guid id)
        {
            var tournament = await _context.Tournaments
                .FirstOrDefaultAsync(t => t.PublicId == id);

            if (tournament == null)
                return NotFound();

            var viewModel = new TournamentFormViewModel
            {
                Id = tournament.Id,
                PublicId = tournament.PublicId,
                Name = tournament.Name,
                SportId = tournament.SportId,
                Location = tournament.Location,
                StartDate = tournament.StartDate,
                EndDate = tournament.EndDate,
                RegistrationDeadline = tournament.RegistrationDeadline,

                GenderCategory = tournament.GenderCategory,
                AgeCategory = tournament.AgeCategory,
                EligibilityDate = tournament.EligibilityDate,
                MinPlayers = tournament.MinPlayers,
                MaxPlayers = tournament.MaxPlayers
            };

            await PopulateTournamentFormAsync(viewModel);

            return View(viewModel);
        }

        // POST: Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(
            Guid id,
            TournamentFormViewModel viewModel)
        {
            if (id == Guid.Empty || id != viewModel.PublicId)
                return NotFound();

            var tournament = await _context.Tournaments
                .FirstOrDefaultAsync(t => t.PublicId == id);

            if (tournament == null)
                return NotFound();

            // Protect competition rules once applications have been submitted.
            bool hasApplications = await _context.TournamentTeamApplications
                .AnyAsync(a => a.TournamentId == tournament.Id);

            bool rulesAreLocked =
                hasApplications ||
                tournament.Status != TournamentStatus.Draft;


            if (rulesAreLocked)
            {
                if (viewModel.SportId != tournament.SportId)
                {
                    ModelState.AddModelError(
                        nameof(viewModel.SportId),
                        "Sport cannot be changed after teams have applied.");
                }

                if (viewModel.GenderCategory != tournament.GenderCategory)
                {
                    ModelState.AddModelError(
                        nameof(viewModel.GenderCategory),
                        "Gender category cannot be changed after teams have applied.");
                }

                if (viewModel.AgeCategory != tournament.AgeCategory)
                {
                    ModelState.AddModelError(
                        nameof(viewModel.AgeCategory),
                        "Age category cannot be changed after teams have applied.");
                }

                if (viewModel.EligibilityDate?.Date != tournament.EligibilityDate?.Date)
                {
                    ModelState.AddModelError(
                        nameof(viewModel.EligibilityDate),
                        "Eligibility date cannot be changed after teams have applied.");
                }

                if (viewModel.MinPlayers != tournament.MinPlayers)
                {
                    ModelState.AddModelError(
                        nameof(viewModel.MinPlayers),
                        "Minimum squad size cannot be changed after teams have applied.");
                }

                if (viewModel.MaxPlayers != tournament.MaxPlayers)
                {
                    ModelState.AddModelError(
                        nameof(viewModel.MaxPlayers),
                        "Maximum squad size cannot be changed after teams have applied.");
                }

                if (viewModel.StartDate.Date != tournament.StartDate.Date)
                {
                    ModelState.AddModelError(
                        nameof(viewModel.StartDate),
                        "Tournament start date cannot be changed after teams have applied.");
                }

                if (viewModel.EndDate.Date != tournament.EndDate.Date)
                {
                    ModelState.AddModelError(
                        nameof(viewModel.EndDate),
                        "Tournament end date cannot be changed after teams have applied.");
                }

                if (viewModel.RegistrationDeadline.Date != tournament.RegistrationDeadline.Date)
                {
                    ModelState.AddModelError(
                        nameof(viewModel.RegistrationDeadline),
                        "Registration deadline cannot be changed after teams have applied.");
                }
            }


            bool sportExists = await _context.Sports.AnyAsync(
                s => s.Id == viewModel.SportId && s.IsActive);

            if (!sportExists)
            {
                ModelState.AddModelError(
                    nameof(viewModel.SportId),
                    "Please select a valid active sport.");
            }

            if (viewModel.RegistrationDeadline.Date >= viewModel.StartDate.Date)
            {
                ModelState.AddModelError(
                    nameof(viewModel.RegistrationDeadline),
                    "Registration deadline must be before the tournament start date.");
            }

            if (viewModel.RegistrationDeadline.Date < DateTime.Today && viewModel.RegistrationDeadline.Date != tournament.RegistrationDeadline.Date)
            {
                ModelState.AddModelError(
                    nameof(viewModel.RegistrationDeadline),
                    "Registration deadline cannot be in the past.");
            }

            ValidateTournamentEligibility(viewModel);

            if (!ModelState.IsValid)
            {
                await PopulateTournamentFormAsync(viewModel);
                return View(viewModel);
            }

            // Update only the permitted properties
            tournament.Name = viewModel.Name;
            tournament.SportId = viewModel.SportId;
            tournament.Location = viewModel.Location;
            tournament.StartDate = viewModel.StartDate;
            tournament.EndDate = viewModel.EndDate;
            tournament.RegistrationDeadline = viewModel.RegistrationDeadline;

            tournament.GenderCategory = viewModel.GenderCategory;
            tournament.AgeCategory = viewModel.AgeCategory;
            tournament.EligibilityDate = viewModel.EligibilityDate!.Value.Date;
            tournament.MinPlayers = viewModel.MinPlayers;
            tournament.MaxPlayers = viewModel.MaxPlayers;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Tournament updated successfully.";

            return RedirectToAction(nameof(Index));
        }


        //POST: Open Registration
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles ="Admin")]
        public async Task<IActionResult> OpenRegistration(Guid id)
        {
            var tournament = await _context.Tournaments.FirstOrDefaultAsync(t => t.PublicId == id);

            if(tournament == null)
            {
                return NotFound();
            }

            //Registration can only be opened from Draft status
            if(tournament.Status != TournamentStatus.Draft)
            {
                TempData["ErrorMessage"] = "Registration can only be opened for Draft tournaments.";

                return RedirectToAction(nameof(Index));
            }

            //The registration deadline must not have passed
            if(tournament.RegistrationDeadline.Date < DateTime.Today)
            {
                TempData["ErrorMessage"] = "The registration deadline has already passed.";

                return RedirectToAction(nameof(Index));
            }


            if (!Enum.IsDefined(typeof(GenderCategory), tournament.GenderCategory) ||
                tournament.GenderCategory == GenderCategory.Unspecified)
            {
                TempData["ErrorMessage"] =
                    "Cannot open registration. Please configure the tournament gender category first.";

                return RedirectToAction(nameof(Edit), new { id = tournament.PublicId });
            }

            if (!Enum.IsDefined(typeof(AgeCategory), tournament.AgeCategory) ||
                tournament.AgeCategory == AgeCategory.Unspecified)
            {
                TempData["ErrorMessage"] =
                    "Cannot open registration. Please configure the tournament age category first.";

                return RedirectToAction(nameof(Edit), new { id = tournament.PublicId });
            }

            if (!tournament.EligibilityDate.HasValue || tournament.EligibilityDate.Value == default)
            {
                TempData["ErrorMessage"] =
                    "Cannot open registration. Please configure the eligibility cut-off date first.";

                return RedirectToAction(nameof(Edit), new { id = tournament.PublicId });
            }

            if (tournament.MinPlayers < 1 ||
                tournament.MaxPlayers > 100 ||
                tournament.MinPlayers > tournament.MaxPlayers)
            {
                TempData["ErrorMessage"] =
                    "Cannot open registration. Please configure valid squad size limits first.";

                return RedirectToAction(nameof(Edit), new { id = tournament.PublicId });
            }


            tournament.Status = TournamentStatus.RegistrationOpen;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Tournament registration opened successfully.";

            return RedirectToAction(nameof(Index));
        }

        // GET: Delete
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(Guid id)
        {
            var tournament = await _context.Tournaments
                .Include(t => t.Sport)
                .FirstOrDefaultAsync(t => t.PublicId == id);

            if (tournament == null)
                return NotFound();

            return View(tournament);
        }

        // POST: Delete
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(Guid id)
        {

            if (id == Guid.Empty)
                return NotFound();

            var tournament = await _context.Tournaments
                .FirstOrDefaultAsync(t => t.PublicId == id);

            if (tournament == null)
                return NotFound();

            // Check whether teams are registered for this tournament.
            bool hasRegisteredTeams = await _context.TournamentTeams
                .AnyAsync(tt => tt.TournamentId == tournament.Id);

            if (hasRegisteredTeams)
            {
                TempData["ErrorMessage"] =
                    "This tournament cannot be deleted because teams are registered. Please preserve the tournament and its registration history.";

                return RedirectToAction(nameof(Index));
            }

            // Check whether matches are associated with this tournament.
            bool hasMatches = await _context.Matches
                .AnyAsync(m => m.TournamentId == tournament.Id);

            if (hasMatches)
            {
                TempData["ErrorMessage"] =
                    "This tournament cannot be deleted because matches are associated with it. Please preserve the match history.";

                return RedirectToAction(nameof(Index));
            }


            _context.Tournaments.Remove(tournament);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Tournament deleted successfully.";

            return RedirectToAction(nameof(Index));
        }
    }
}
