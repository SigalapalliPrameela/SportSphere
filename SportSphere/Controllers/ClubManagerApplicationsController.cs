using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SportSphere.Data;
using SportSphere.ViewModels;
using System.Security.Claims;
using SportSphere.Models;

namespace SportSphere.Controllers
{
    [Authorize(Roles = "NormalUser")]
    public class ClubManagerApplicationsController : Controller
    {
        private readonly SportSphereContext _context;

        public ClubManagerApplicationsController(SportSphereContext context)
        {
            _context = context;
        }

        //Display the ClubManager application form
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            //An existing clubManager cannot apply again
            if(User.IsInRole("ClubManager"))
            {
                return Forbid();
            }

            var model = new ClubManagerApplicationViewModel();

            /// Load existing clubs.
            model.AvailableClubs = await _context.Clubs
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .Select(c => new SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = c.Name
                })
                .ToListAsync();

            //Load active sports
            model.AvailableSports = await _context.Sports
                .AsNoTracking()
                .Where(s => s.IsActive)
                .OrderBy(s => s.Name)
                .Select(s => new SelectListItem
                {
                    Value = s.Id.ToString(),
                    Text = s.Name
                }).ToListAsync();

            return View(model);


        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ClubManagerApplicationViewModel model)
        {
            // 1. Get the authenticated user's ID.
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
                return Challenge();

            // 2. A user who is already a ClubManager cannot apply again.
            bool alreadyManager = await _context.ClubManagers
                .AnyAsync(cm => cm.UserId == userId && cm.IsActive);

            if (User.IsInRole("ClubManager") || alreadyManager)
                return Forbid();

            // 3. Prevent multiple pending applications.
            bool hasPendingApplication = await _context.ClubManagerApplications
                .AnyAsync(a => a.UserId == userId &&
                               a.Status == ClubManagerApplicationStatus.Pending);

            if (hasPendingApplication)
            {
                ModelState.AddModelError(string.Empty,
                    "You already have a pending ClubManager application.");
            }

            // 4. Validate the application type.
            if (!Enum.IsDefined(typeof(ClubApplicationType), model.ApplicationType))
            {
                ModelState.AddModelError(
                    nameof(model.ApplicationType),
                    "Please select a valid application type.");
            }

            var selectedSportIds = model.SelectedSportIds
                .Distinct()
                .ToList();

            if (selectedSportIds.Count != model.SelectedSportIds.Count)
            {
                ModelState.AddModelError(
                    nameof(model.SelectedSportIds),
                    "Duplicate sport selections are not allowed.");
            }

            // 5. Validate according to application type.
            if (model.ApplicationType == ClubApplicationType.ExistingClub)
            {
                if (!model.ClubId.HasValue ||
                    !await _context.Clubs.AnyAsync(c => c.Id == model.ClubId.Value))
                {
                    ModelState.AddModelError(
                        nameof(model.ClubId),
                        "Please select a valid existing club.");
                }
            }
            else if (model.ApplicationType == ClubApplicationType.NewClub)
            {
                if (string.IsNullOrWhiteSpace(model.ProposedClubName))
                {
                    ModelState.AddModelError(
                        nameof(model.ProposedClubName),
                        "Proposed club name is required.");
                }

                if (string.IsNullOrWhiteSpace(model.ProposedCity))
                {
                    ModelState.AddModelError(
                        nameof(model.ProposedCity),
                        "City is required.");
                }

                if (!model.ProposedFoundedYear.HasValue ||
                    model.ProposedFoundedYear < 1900 ||
                    model.ProposedFoundedYear > DateTime.UtcNow.Year)
                {
                    ModelState.AddModelError(
                        nameof(model.ProposedFoundedYear),
                        "Enter a valid founded year.");
                }

                if (selectedSportIds.Count == 0)
                {
                    ModelState.AddModelError(
                        nameof(model.SelectedSportIds),
                        "Please select at least one sport.");
                }
                else
                {
                    // Verify that every submitted sport exists and is active.
                    var validSportIds = await _context.Sports
                        .Where(s => s.IsActive &&
                                    selectedSportIds.Contains(s.Id))
                        .Select(s => s.Id)
                        .ToListAsync();

                    if (validSportIds.Count != selectedSportIds.Count)
                    {
                        ModelState.AddModelError(
                            nameof(model.SelectedSportIds),
                            "One or more selected sports are invalid or inactive.");
                    }
                }
            }

            // 6. If validation fails, reload dropdown data.
            if (!ModelState.IsValid)
            {
                model.AvailableClubs = await _context.Clubs
                    .AsNoTracking()
                    .OrderBy(c => c.Name)
                    .Select(c => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
                    {
                        Value = c.Id.ToString(),
                        Text = c.Name
                    })
                    .ToListAsync();

                model.AvailableSports = await _context.Sports
                    .AsNoTracking()
                    .Where(s => s.IsActive)
                    .OrderBy(s => s.Name)
                    .Select(s => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
                    {
                        Value = s.Id.ToString(),
                        Text = s.Name
                    })
                    .ToListAsync();

                return View(model);
            }

            // 7. Create the application using trusted server-side values.
            var application = new ClubManagerApplication
            {
                UserId = userId,
                ApplicationType = model.ApplicationType,
                CurrentPositionInClub = model.CurrentPositionInClub.Trim(),
                ReasonForRequest = string.IsNullOrWhiteSpace(model.ReasonForRequest)
                    ? null
                    : model.ReasonForRequest.Trim(),

                Status = ClubManagerApplicationStatus.Pending,
                AppliedOnUtc = DateTime.UtcNow
            };

            if (model.ApplicationType == ClubApplicationType.ExistingClub)
            {
                application.ClubId = model.ClubId;
            }
            else
            {
                application.ProposedClubName = model.ProposedClubName!.Trim();
                application.ProposedCity = model.ProposedCity!.Trim();
                application.ProposedFoundedYear = model.ProposedFoundedYear;

                // Save all proposed sports.
                foreach (var sportId in selectedSportIds)
                {
                    application.ProposedSports.Add(
                        new ClubManagerApplicationSport
                        {
                            SportId = sportId
                        });
                }
            }

            // 8. Save application and its sports together.
            _context.ClubManagerApplications.Add(application);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Your ClubManager application has been submitted successfully.";

            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public async Task<IActionResult> MyApplications()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
                return Challenge();

            var applications = await _context.ClubManagerApplications
                .AsNoTracking()
                .Where(a => a.UserId == userId)
                .Include(a => a.Club)
                .Include(a => a.ProposedSports)
                    .ThenInclude(ps => ps.Sport)
                .OrderByDescending(a => a.AppliedOnUtc)
                .ToListAsync();

            return View(applications);
        }
        public IActionResult Index()
        {
            return View();
        }
    }
}
