
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SportSphere.Data;
using SportSphere.Models;
using SportSphere.Services;
using SportSphere.ViewModels;

namespace SportSphere.Controllers
{
    [Authorize]
    public class TeamPlayersController : Controller
    {
        private readonly SportSphereContext _context;
        private readonly ClubManagerAccessService _clubManagerAccess;

        public TeamPlayersController(
            SportSphereContext context,
            ClubManagerAccessService clubManagerAccess)
        {
            _context = context;
            _clubManagerAccess = clubManagerAccess;
        }

       
        //GET :Create


        [HttpGet]
        [Authorize(Roles = "ClubManager")]
        public async Task<IActionResult> Create()
        {
            var clubId = await _clubManagerAccess
                .GetActiveClubIdAsync(User);

            if (clubId == null)
                return Forbid();

            var viewModel = new TeamPlayerFormViewModel();

            await PopulateDropdownsAsync(viewModel, clubId.Value);

            return View(viewModel);
        }




        //CREATE :POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "ClubManager")]
        public async Task<IActionResult> Create(
            TeamPlayerFormViewModel viewModel)
        {
            var clubId = await _clubManagerAccess
                .GetActiveClubIdAsync(User);

            if (clubId == null)
                return Forbid();

            // Find the selected player within the manager's club.
            var selectedPlayer = await _context.Players
                .Where(p =>
                    p.Id == viewModel.PlayerId &&
                    p.ClubId == clubId.Value && p.IsActive)
                .Select(p => new
                {
                    p.Id,
                    p.SportId,
                    p.DateOfBirth,
                    p.Gender
                })
                .SingleOrDefaultAsync();

            // Find the selected active team within the manager's club.
            var selectedTeam = await _context.Teams
                .Where(t =>
                    t.Id == viewModel.TeamId &&
                    t.ClubId == clubId.Value &&
                    t.IsActive)
                .Select(t => new
                {
                    t.Id,
                    t.SportId,
                    t.GenderCategory,
                    t.AgeCategory
                })
                .SingleOrDefaultAsync();

            // Validate player ownership.
            if (selectedPlayer == null)
            {
                ModelState.AddModelError(
                    nameof(viewModel.PlayerId),
                    "Selected player does not belong to your club.");
            }

            // Validate team ownership and active status.
            if (selectedTeam == null)
            {
                ModelState.AddModelError(
                    nameof(viewModel.TeamId),
                    "Selected team does not belong to your club or is inactive.");
            }

            // Validate matching sports.
            if (selectedPlayer != null &&
                selectedTeam != null &&
                selectedPlayer.SportId != selectedTeam.SportId)
            {
                ModelState.AddModelError(
                    nameof(viewModel.TeamId),
                    "Player and team must belong to the same sport.");
            }


            // Validate gender and age eligibility.
            if (selectedPlayer != null && selectedTeam != null)
            {
                // A player's gender must be known.
                if (selectedPlayer.Gender == GenderCategory.Unspecified)
                {
                    ModelState.AddModelError(
                        nameof(viewModel.PlayerId),
                        "Please update the player's gender before assigning them to a team.");
                }
                else if (selectedPlayer.Gender != selectedTeam.GenderCategory)
                {
                    ModelState.AddModelError(
                        nameof(viewModel.PlayerId),
                        "The player's gender does not match the team's gender category.");
                }

                // A player's date of birth must be available.
                if (selectedPlayer.DateOfBirth == null)
                {
                    ModelState.AddModelError(
                        nameof(viewModel.PlayerId),
                        "The player's date of birth is required to verify age eligibility.");
                }
                else
                {
                    var dateOfBirth = selectedPlayer.DateOfBirth.Value.Date;
                    var today = DateTime.Today;

                    if (dateOfBirth > today)
                    {
                        ModelState.AddModelError(
                            nameof(viewModel.PlayerId),
                            "The player's date of birth cannot be in the future.");
                    }
                    else
                    {
                        int age = today.Year - dateOfBirth.Year;

                        if (dateOfBirth > today.AddYears(-age))
                        {
                            age--;
                        }

                        // Existing SportSphere player age policy.
                        if (age < 16 || age > 60)
                        {
                            ModelState.AddModelError(
                                nameof(viewModel.PlayerId),
                                "The player's age must be between 16 and 60.");
                        }

                        // Validate the team's age category.
                        switch (selectedTeam.AgeCategory)
                        {
                            case AgeCategory.Under19:
                                if (age >= 19)
                                {
                                    ModelState.AddModelError(
                                        nameof(viewModel.PlayerId),
                                        "Only players under 19 years of age can join this team.");
                                }
                                break;

                            case AgeCategory.Under21:
                                if (age >= 21)
                                {
                                    ModelState.AddModelError(
                                        nameof(viewModel.PlayerId),
                                        "Only players under 21 years of age can join this team.");
                                }
                                break;

                            case AgeCategory.Open:
                                // No additional age ceiling.
                                break;

                            default:
                                ModelState.AddModelError(
                                    nameof(viewModel.TeamId),
                                    "Please configure a valid age category for this team.");
                                break;
                        }
                    }
                }

                // The team must have an explicitly configured gender category.
                if (selectedTeam.GenderCategory == GenderCategory.Unspecified)
                {
                    ModelState.AddModelError(
                        nameof(viewModel.TeamId),
                        "Please configure the team's gender category before registering players.");
                }
            }


            // Check for an existing active membership.
            if (selectedPlayer != null)
            {
                var alreadyAssigned = await _context.TeamPlayers
                    .AnyAsync(tp =>
                        tp.PlayerId == selectedPlayer.Id &&
                        tp.LeftOn == null);

                if (alreadyAssigned)
                {
                    ModelState.AddModelError(
                        nameof(viewModel.PlayerId),
                        "This player is already assigned to an active team.");
                }
            }

            if (!ModelState.IsValid)
            {
                await PopulateDropdownsAsync(
                    viewModel, clubId.Value);

                return View(viewModel);
            }

            var membership = new TeamPlayer
            {
                PlayerId = selectedPlayer!.Id,
                TeamId = selectedTeam!.Id,
                JoinedOn = viewModel.JoinedOn
            };

            _context.TeamPlayers.Add(membership);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // The database unique index also protects against
                // simultaneous assignment requests.
                var activeMembershipExists = await _context.TeamPlayers
                    .AnyAsync(tp =>
                        tp.PlayerId == selectedPlayer.Id &&
                        tp.LeftOn == null);

                if (!activeMembershipExists)
                    throw;

                _context.Entry(membership).State = EntityState.Detached;

                ModelState.AddModelError(
                    nameof(viewModel.PlayerId),
                    "This player has already been assigned to an active team.");

                await PopulateDropdownsAsync(
                    viewModel, clubId.Value);

                return View(viewModel);
            }

            TempData["SuccessMessage"] =
                "Player successfully registered to the team.";

            return RedirectToAction(nameof(Index));
        }


        private async Task PopulateTransferTeamsAsync(
    TransferPlayerViewModel viewModel,
    int clubId,
    int sportId,
    int currentTeamId)
        {
            viewModel.AvailableTeams = await _context.Teams
                .Where(t =>
                    t.ClubId == clubId &&
                    t.IsActive &&
                    t.SportId == sportId &&
                    t.Id != currentTeamId)
                .OrderBy(t => t.Name)
                .Select(t => new SelectListItem
                {
                    Value = t.Id.ToString(),
                    Text = t.Name
                })
                .ToListAsync();
        }


        // GET: TeamPlayers/Transfer/5
        [HttpGet]
        [Authorize(Roles = "ClubManager")]
        public async Task<IActionResult> Transfer(Guid playerPublicId)
        {
            if (playerPublicId == Guid.Empty)
                return NotFound();
            var clubId = await _clubManagerAccess
                .GetActiveClubIdAsync(User);

            if (clubId == null)
                return Forbid();

            var membership = await _context.TeamPlayers
                .Include(tp => tp.Player)
                .Include(tp => tp.Team)
                .FirstOrDefaultAsync(tp =>
                    tp.Player.PublicId == playerPublicId &&
                    tp.LeftOn == null &&
                    tp.Player.ClubId == clubId.Value &&
                    tp.Team.ClubId == clubId.Value);

            if (membership == null)
                return NotFound();

            var viewModel = new TransferPlayerViewModel
            {
                PlayerId = membership.PlayerId,
                PlayerPublicId = membership.Player.PublicId,
                PlayerName = membership.Player.Name,
                CurrentTeamName = membership.Team.Name,
                JoinedOn = DateTime.Today
            };

            await PopulateTransferTeamsAsync(
                viewModel,
                clubId.Value,
                membership.Player.SportId,
                membership.TeamId);

            return View(viewModel);
        }

        // POST: TeamPlayers/Transfer/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "ClubManager")]
        public async Task<IActionResult> Transfer(
            Guid playerPublicId,
            TransferPlayerViewModel viewModel)
        {
            if (playerPublicId == Guid.Empty)
                return NotFound();
            var clubId = await _clubManagerAccess
                .GetActiveClubIdAsync(User);

            if (clubId == null)
                return Forbid();

            // Find the player's current active membership.
            // Verify that both the player and current team belong to this club.
            var currentMembership = await _context.TeamPlayers
                .Include(tp => tp.Player)
                .Include(tp => tp.Team)
                .FirstOrDefaultAsync(tp =>
                    tp.Player.PublicId == playerPublicId &&
                    tp.LeftOn == null &&
                    tp.Player.ClubId == clubId.Value &&
                    tp.Team.ClubId == clubId.Value);

            if (currentMembership == null)
                return NotFound();

            // Load the destination team only if it belongs to this club,
            // is active, and supports the player's sport.
            var destinationTeam = await _context.Teams
                .FirstOrDefaultAsync(t =>
                    t.Id == viewModel.NewTeamId &&
                    t.ClubId == clubId.Value &&
                    t.IsActive &&
                    t.SportId == currentMembership.Player.SportId &&
                    t.Id != currentMembership.TeamId);

            if (destinationTeam == null)
            {
                ModelState.AddModelError(
                    nameof(viewModel.NewTeamId),
                    "Please select a different active team from your club that supports this player's sport.");
            }


            if (destinationTeam != null)
            {
                var player = currentMembership.Player;

                // Validate gender compatibility.
                if (player.Gender == GenderCategory.Unspecified)
                {
                    ModelState.AddModelError(
                        nameof(viewModel.NewTeamId),
                        "Please update the player's gender before transferring them.");
                }
                else if (destinationTeam.GenderCategory == GenderCategory.Unspecified)
                {
                    ModelState.AddModelError(
                        nameof(viewModel.NewTeamId),
                        "Please configure the destination team's gender category.");
                }
                else if (player.Gender != destinationTeam.GenderCategory)
                {
                    ModelState.AddModelError(
                        nameof(viewModel.NewTeamId),
                        "The player's gender does not match the destination team's gender category.");
                }

                // Validate date of birth.
                if (player.DateOfBirth == null)
                {
                    ModelState.AddModelError(
                        nameof(viewModel.NewTeamId),
                        "The player's date of birth is required to verify age eligibility.");
                }
                else
                {
                    var dateOfBirth = player.DateOfBirth.Value.Date;
                    var today = DateTime.Today;

                    if (dateOfBirth > today)
                    {
                        ModelState.AddModelError(
                            nameof(viewModel.NewTeamId),
                            "The player's date of birth cannot be in the future.");
                    }
                    else
                    {
                        int age = today.Year - dateOfBirth.Year;

                        if (dateOfBirth > today.AddYears(-age))
                        {
                            age--;
                        }

                        if (age < 16 || age > 60)
                        {
                            ModelState.AddModelError(
                                nameof(viewModel.NewTeamId),
                                "The player's age must be between 16 and 60.");
                        }

                        // Validate destination team's age category.
                        switch (destinationTeam.AgeCategory)
                        {
                            case AgeCategory.Under19:
                                if (age >= 19)
                                {
                                    ModelState.AddModelError(
                                        nameof(viewModel.NewTeamId),
                                        "Only players under 19 years of age can join this team.");
                                }
                                break;

                            case AgeCategory.Under21:
                                if (age >= 21)
                                {
                                    ModelState.AddModelError(
                                        nameof(viewModel.NewTeamId),
                                        "Only players under 21 years of age can join this team.");
                                }
                                break;

                            case AgeCategory.Open:
                                break;

                            default:
                                ModelState.AddModelError(
                                    nameof(viewModel.NewTeamId),
                                    "Please configure a valid age category for the destination team.");
                                break;
                        }
                    }
                }
            }


            // The transfer date cannot be before the player's existing
            // membership began.
            var transferDate = viewModel.JoinedOn.Date;

            if (transferDate < currentMembership.JoinedOn.Date)
            {
                ModelState.AddModelError(
                    nameof(viewModel.JoinedOn),
                    "The transfer date cannot be earlier than the current membership's joining date.");
            }

            // Prepare the display properties again when validation fails.
            viewModel.PlayerId = currentMembership.PlayerId;
            viewModel.PlayerPublicId = currentMembership.Player.PublicId;
            viewModel.PlayerName = currentMembership.Player.Name;
            viewModel.CurrentTeamName = currentMembership.Team.Name;

            if (!ModelState.IsValid)
            {
                await PopulateTransferTeamsAsync(
                    viewModel,
                    clubId.Value,
                    currentMembership.Player.SportId,
                    currentMembership.TeamId);

                return View(viewModel);
            }

            // Ensure the old membership's leaving date is not earlier
            // than its original joining timestamp.
            if (transferDate < currentMembership.JoinedOn)
            {
                transferDate = currentMembership.JoinedOn;
            }

            // Close the old membership.
            currentMembership.LeftOn = transferDate;

            // Create a new membership for the destination team.
            var newMembership = new TeamPlayer
            {
                PlayerId = currentMembership.PlayerId,
                TeamId = destinationTeam!.Id,
                JoinedOn = transferDate
            };

            // Both changes must succeed together.
            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                // First close the existing active membership.
                await _context.SaveChangesAsync();

                // Then create the new active membership.
             _context.TeamPlayers.Add(newMembership);

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }

            TempData["SuccessMessage"] =
                "Player successfully transferred to the new team.";

            return RedirectToAction(nameof(Index));
        }


        

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            var query = _context.TeamPlayers
                .Where(tp => tp.LeftOn == null)
                .Include(tp => tp.Player)
                    .ThenInclude(p => p.Sport)
                .Include(tp => tp.Team)
                    .ThenInclude(t => t.ClubSport)
                        .ThenInclude(cs => cs.Club)
                .Include(tp => tp.Team)
                    .ThenInclude(t => t.ClubSport)
                        .ThenInclude(cs => cs.Sport)
                .AsQueryable();

            // ClubManagers can view only their own club's roster.
            if (User.IsInRole("ClubManager"))
            {
                var clubId = await _clubManagerAccess
                    .GetActiveClubIdAsync(User);

                if (clubId == null)
                    return Forbid();

                query = query.Where(tp =>
                    tp.Team.ClubId == clubId.Value);
            }

            var memberships = await query
                .OrderBy(tp => tp.Team.Name)
                .ThenBy(tp => tp.Player.Name)
                .ToListAsync();

            return View(memberships);
        }

        // GET: TeamPlayers/Release/5
        [HttpGet]
        [Authorize(Roles = "ClubManager")]
        public async Task<IActionResult> Release(Guid playerPublicId)
        {
            if (playerPublicId == Guid.Empty)
                return NotFound();
            var clubId = await _clubManagerAccess
                .GetActiveClubIdAsync(User);

            if (clubId == null)
                return Forbid();

            var membership = await _context.TeamPlayers
                .Include(tp => tp.Player)
                .Include(tp => tp.Team)
                .FirstOrDefaultAsync(tp =>
                    tp.Player.PublicId == playerPublicId &&
                    tp.LeftOn == null &&
                    tp.Player.ClubId == clubId.Value &&
                    tp.Team.ClubId == clubId.Value);

            if (membership == null)
                return NotFound();

            return View(membership);
        }

        // POST: TeamPlayers/Release/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "ClubManager")]
        public async Task<IActionResult> Release(Guid playerPublicId , [FromForm] string? confirmation)
        {
            if (playerPublicId == Guid.Empty)
                return NotFound();
            var clubId = await _clubManagerAccess
                .GetActiveClubIdAsync(User);

            if (clubId == null)
                return Forbid();

            var membership = await _context.TeamPlayers
                .Include(tp => tp.Player)
                .Include(tp => tp.Team)
                .FirstOrDefaultAsync(tp =>
                    tp.Player.PublicId == playerPublicId &&
                    tp.LeftOn == null &&
                    tp.Player.ClubId == clubId.Value &&
                    tp.Team.ClubId == clubId.Value);

            if (membership == null)
                return NotFound();

            var releaseDate = DateTime.UtcNow;

            // Never set the release date earlier than the joining date.
            if (releaseDate < membership.JoinedOn)
                releaseDate = membership.JoinedOn;

            membership.LeftOn = releaseDate;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Player successfully released from the team.";

            return RedirectToAction(nameof(Index));
        }

        private async Task PopulateDropdownsAsync(
            TeamPlayerFormViewModel viewModel,
            int clubId)
        {
            // Only players belonging to this club.
            viewModel.AvailablePlayers = await _context.Players
                .Where(p => p.ClubId == clubId && p.IsActive)
                .OrderBy(p => p.Name)
                .Select(p => new SelectListItem
                {
                    Value = p.Id.ToString(),
                    Text = p.Name
                })
                .ToListAsync();

            // Only active teams belonging to this club.
            viewModel.AvailableTeams = await _context.Teams
                .Where(t => t.ClubId == clubId && t.IsActive)
                .OrderBy(t => t.Name)
                .Select(t => new SelectListItem
                {
                    Value = t.Id.ToString(),
                    Text = t.Name
                })
                .ToListAsync();
        }


    }
}
