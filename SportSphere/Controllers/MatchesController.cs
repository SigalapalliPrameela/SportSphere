using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SportSphere.Data;  // for context
using SportSphere.Models;
using SportSphere.ViewModels;
using System.Text.RegularExpressions;
using Match = SportSphere.Models.Match;
using SportSphere.Services;

namespace SportSphere.Controllers
{
    [Authorize]
    public class MatchesController : Controller
    {
        private readonly SportSphereContext _context;
        private readonly TournamentLifecycleService _tournamentLifecycleService;
        private readonly ILogger<MatchesController> _logger;
        //constructor
        public MatchesController(SportSphereContext context, TournamentLifecycleService tournamentLifecycleService
, ILogger<MatchesController> logger            )
        {
            _context = context;
            _tournamentLifecycleService = tournamentLifecycleService;
            _logger = logger;
        }

        //helper methods
        // Loads tournaments into the ViewModel dropdown.
        private async Task PopulateTournamentsAsync(MatchFormViewModel viewModel)
        {
            viewModel.AvailableTournaments = new SelectList(
                await _context.Tournaments
                    .Where(t =>
                        t.Status == TournamentStatus.RegistrationClosed ||
                        t.Status == TournamentStatus.InProgress)
                    .OrderBy(t => t.StartDate)
                    .ToListAsync(),
                "Id",
                "Name",
                viewModel.TournamentId);
        }

        // Loads only the teams registered for the selected tournament.
        private async Task PopulateTeamsAsync(MatchFormViewModel viewModel)
        {
            if (!viewModel.TournamentId.HasValue)
            {
                viewModel.AvailableTeams = new List<SelectListItem>();
                viewModel.AvailableTeamB = new List<SelectListItem>();
                return;
            }

            var teams = await _context.TournamentTeams
                .Where(tt => tt.TournamentId == viewModel.TournamentId.Value)
                .Include(tt => tt.Team)
                .OrderBy(tt => tt.Team.Name)
                .Select(tt => tt.Team)
                .ToListAsync();

            viewModel.AvailableTeams = new SelectList(
                teams,
                "Id",
                "Name",
                viewModel.TeamAId);

            viewModel.AvailableTeamB = new SelectList(
                teams,
                "Id",
                "Name",
                viewModel.TeamBId);
        }

        // to prevent from simultaneous matches by single team
        private async Task ValidateTeamScheduleAsync(MatchFormViewModel viewModel , int? excludeMatchId = null)
        {
            if(!viewModel.TeamAId.HasValue || !viewModel.TeamBId.HasValue|| !viewModel.StartDateTime.HasValue|| !viewModel.EndDateTime.HasValue)
            { return; }

            var teamIds = new[]
            {
                viewModel.TeamAId.Value,
                viewModel.TeamBId.Value
            }.Distinct();

            foreach(var teamId in teamIds)
            {
                var hasConflict = await _context.Matches.AnyAsync(m =>
                (m.Status == MatchStatus.Scheduled || m.Status == MatchStatus.InProgress)&&
                (!excludeMatchId.HasValue || m.Id != excludeMatchId.Value) &&
                (m.TeamAId == teamId || m.TeamBId == teamId) &&
                m.StartDateTime < viewModel.EndDateTime.Value &&
                m.EndDateTime > viewModel.StartDateTime.Value);

                if(hasConflict)
                {
                    var field = teamId == viewModel.TeamAId.Value
                                  ? nameof(viewModel.TeamAId)
                                  : nameof(viewModel.TeamBId);

                    ModelState.AddModelError(field, "This team already has another match scheduled during this time.");

                }
            }
        }

        //To prevent from venue overlapping
        private async Task ValidateVenueScheduleAsync(MatchFormViewModel viewModel , int? excludeMatchId = null)
        {
            if(string.IsNullOrWhiteSpace(viewModel.Venue) ||
                !viewModel.StartDateTime.HasValue ||
                !viewModel.EndDateTime.HasValue)
            { return; }

            string venue = viewModel.Venue.Trim();

            var hasConflict = await _context.Matches.AnyAsync(m =>
            (m.Status == MatchStatus.Scheduled || m.Status == MatchStatus.InProgress) &&
            (!excludeMatchId.HasValue || m.Id != excludeMatchId.Value) &&
            m.Venue.Trim() == venue &&
            m.StartDateTime < viewModel.EndDateTime.Value &&
            m.EndDateTime > viewModel.StartDateTime.Value);

            if(hasConflict)
            {
                ModelState.AddModelError(
                    nameof(viewModel.Venue),
                    "this venue already has another match scheduled during this time.");
            }
        }

        private void ValidateTournamentAllowsMatchScheduling(Tournament tournament)
        {
            if(tournament.Status != TournamentStatus.RegistrationClosed &&
                tournament.Status != TournamentStatus.InProgress)
            {
                ModelState.AddModelError(nameof(MatchFormViewModel.TournamentId),
                    "Matches can only be scheduled after tournament registration is closed or the tournament is in progress .");
            }
        }



        private async Task<Tournament?> ValidateMatchDetailsAsync(
            MatchFormViewModel viewModel)
        {
            // 1. Validate tournament existence.
            Tournament? tournament = null;

            if (viewModel.TournamentId.HasValue)
            {
                tournament = await _context.Tournaments
                    .FirstOrDefaultAsync(t =>
                        t.Id == viewModel.TournamentId.Value);

                if (tournament == null)
                {
                    ModelState.AddModelError(
                        nameof(viewModel.TournamentId),
                        "Please select a valid tournament.");
                }
            }

            if (tournament == null)
            {
                return null;
            }

            // 2. Validate tournament lifecycle.
            ValidateTournamentAllowsMatchScheduling(tournament);

            // 3. Ensure Team A and Team B are different.
            if (viewModel.TeamAId.HasValue &&
                viewModel.TeamBId.HasValue &&
                viewModel.TeamAId.Value == viewModel.TeamBId.Value)
            {
                ModelState.AddModelError(
                    nameof(viewModel.TeamBId),
                    "Team A and Team B must be different teams.");
            }

            // 4. Load both team registrations in one database query.
            var selectedTeamIds = new List<int>();

            if (viewModel.TeamAId.HasValue)
                selectedTeamIds.Add(viewModel.TeamAId.Value);

            if (viewModel.TeamBId.HasValue &&
                !selectedTeamIds.Contains(viewModel.TeamBId.Value))
            {
                selectedTeamIds.Add(viewModel.TeamBId.Value);
            }

            var registrations = await _context.TournamentTeams
                .Include(tt => tt.Team)
                .Where(tt =>
                    tt.TournamentId == tournament.Id &&
                    selectedTeamIds.Contains(tt.TeamId))
                .ToListAsync();

            // 5. Retrieve Team A registration.
            TournamentTeam? teamARegistration = null;

            if (viewModel.TeamAId.HasValue)
            {
                teamARegistration = registrations
                    .FirstOrDefault(tt =>
                        tt.TeamId == viewModel.TeamAId.Value);

                if (teamARegistration == null)
                {
                    ModelState.AddModelError(
                        nameof(viewModel.TeamAId),
                        "Team A is not registered for this tournament.");
                }
                else
                {
                    var teamA = teamARegistration.Team;

                    if (!teamA.IsActive)
                    {
                        ModelState.AddModelError(
                            nameof(viewModel.TeamAId),
                            "Team A is inactive and cannot participate.");
                    }

                    if (teamA.SportId != tournament.SportId)
                    {
                        ModelState.AddModelError(
                            nameof(viewModel.TeamAId),
                            "Team A does not belong to the tournament's sport.");
                    }

                    if (teamARegistration.ClubId != teamA.ClubId)
                    {
                        ModelState.AddModelError(
                            nameof(viewModel.TeamAId),
                            "Team A registration contains an invalid club association.");
                    }
                }
            }

            // 6. Retrieve Team B registration.
            TournamentTeam? teamBRegistration = null;

            if (viewModel.TeamBId.HasValue)
            {
                teamBRegistration = registrations
                    .FirstOrDefault(tt =>
                        tt.TeamId == viewModel.TeamBId.Value);

                if (teamBRegistration == null)
                {
                    ModelState.AddModelError(
                        nameof(viewModel.TeamBId),
                        "Team B is not registered for this tournament.");
                }
                else
                {
                    var teamB = teamBRegistration.Team;

                    if (!teamB.IsActive)
                    {
                        ModelState.AddModelError(
                            nameof(viewModel.TeamBId),
                            "Team B is inactive and cannot participate.");
                    }

                    if (teamB.SportId != tournament.SportId)
                    {
                        ModelState.AddModelError(
                            nameof(viewModel.TeamBId),
                            "Team B does not belong to the tournament's sport.");
                    }

                    if (teamBRegistration.ClubId != teamB.ClubId)
                    {
                        ModelState.AddModelError(
                            nameof(viewModel.TeamBId),
                            "Team B registration contains an invalid club association.");
                    }
                }
            }

            // 7. Ensure teams belong to different clubs.
            if (teamARegistration != null &&
                teamBRegistration != null &&
                teamARegistration.Team.ClubId ==
                teamBRegistration.Team.ClubId)
            {
                ModelState.AddModelError(
                    nameof(viewModel.TeamBId),
                    "Teams from the same club cannot play against each other.");
            }

            // 8. Validate match dates against tournament dates.
            if (viewModel.StartDateTime.HasValue &&
                viewModel.EndDateTime.HasValue)
            {
                DateTime tournamentStart = tournament.StartDate.Date;
                DateTime tournamentEnd = tournament.EndDate.Date;

                if (viewModel.StartDateTime.Value.Date < tournamentStart ||
                    viewModel.StartDateTime.Value.Date > tournamentEnd)
                {
                    ModelState.AddModelError(
                        nameof(viewModel.StartDateTime),
                        "Match start date must fall within the tournament dates.");
                }

                if (viewModel.EndDateTime.Value.Date < tournamentStart ||
                    viewModel.EndDateTime.Value.Date > tournamentEnd)
                {
                    ModelState.AddModelError(
                        nameof(viewModel.EndDateTime),
                        "Match end date must fall within the tournament dates.");
                }
            }

            return tournament;
        }



        // GET: Matches
        public async Task<IActionResult> Index()
        {
            var isAdmin = User.IsInRole("Admin");

            var matches = await _context.Matches
                .AsNoTracking()
                .Include(m => m.Tournament)
                .Include(m => m.TeamA)
                .Include(m => m.TeamB)
                .OrderBy(m => m.StartDateTime)
                .Select(m => new MatchListViewModel
                {
                    Match = m,

                    // Only Admin can see the assigned official's email.
                    AssignedOfficialEmail = isAdmin
                        ? _context.MatchOfficialAssignments
                            .Where(a =>
                                a.MatchId == m.Id &&
                                a.DeactivatedOnUtc == null)
                            .Select(a => a.OfficialUser.Email)
                            .FirstOrDefault()
                        : null,

                    // Everyone can see whether an official is assigned.
                    IsOfficialAssigned = _context.MatchOfficialAssignments
                        .Any(a =>
                            a.MatchId == m.Id &&
                            a.DeactivatedOnUtc == null)
                })
                .ToListAsync();

            return View(matches);
        }


        // GET: Matches/Details/5
        [HttpGet]
        public async Task<IActionResult> Details(Guid id)
        {
            if (id == Guid.Empty)
                return NotFound();


            // Retrieve the match and its related information.
            var match = await _context.Matches
                .AsNoTracking()
                .Include(m => m.Tournament)
                    .ThenInclude(t => t.Sport)
                .Include(m => m.TeamA)
                .Include(m => m.TeamB)
                .Include(m => m.MatchScore)
                .FirstOrDefaultAsync(m => m.PublicId == id);

            if (match == null)
            {
                return NotFound();
            }

            // Scheduled matches are not available for public viewing yet.
            if (match.Status == MatchStatus.Scheduled)
            {
                TempData["ErrorMessage"] =
                    "This match has not started yet. Please check back when it goes live.";

                return RedirectToAction(nameof(Index));
            }

            // Prepare the details ViewModel.
            var viewModel = new MatchDetailsViewModel
            {
                MatchId = match.Id,
                TournamentName = match.Tournament.Name,
                SportName = match.Tournament.Sport.Name,
                TeamAName = match.TeamA.Name,
                TeamBName = match.TeamB.Name,
                StartDateTime = match.StartDateTime,
                EndDateTime = match.EndDateTime,
                Venue = match.Venue,
                Status = match.Status
            };

            // Retrieve finalized result information.
            var scorecard = match.MatchScore;

            if (scorecard?.FinalizedOnUtc.HasValue == true)
            {
                viewModel.ResultType = scorecard.ResultType;

                viewModel.ResultSummary = scorecard.ResultSummary;

                viewModel.FinalizedOnUtc = scorecard.FinalizedOnUtc;

                // Determine the winner's team name.
                if (scorecard.WinnerTeamId == match.TeamAId)
                {
                    viewModel.WinnerTeamName = match.TeamA.Name;
                }
                else if (scorecard.WinnerTeamId == match.TeamBId)
                {
                    viewModel.WinnerTeamName = match.TeamB.Name;
                }
            }

            // Currently, football scoring is implemented.
            if (match.Tournament.Sport.NormalizedName == "FOOTBALL")
            {
                var scoringEvents = await _context.FootballEventDetails
                    .AsNoTracking()
                    .Where(d =>
                        d.MatchEvent.MatchId == match.Id &&
                        !d.MatchEvent.IsVoided)
                    .Select(d => new
                    {
                        EventType = d.MatchEvent.EventType,
                        d.TeamId,
                        d.BeneficiaryTeamId
                    })
                    .ToListAsync();

                viewModel.TeamAScore = scoringEvents.Count(e =>
                    (e.EventType == MatchEventType.Goal &&
                     e.TeamId == match.TeamAId)
                    ||
                    (e.EventType == MatchEventType.OwnGoal &&
                     e.BeneficiaryTeamId == match.TeamAId));

                viewModel.TeamBScore = scoringEvents.Count(e =>
                    (e.EventType == MatchEventType.Goal &&
                     e.TeamId == match.TeamBId)
                    ||
                    (e.EventType == MatchEventType.OwnGoal &&
                     e.BeneficiaryTeamId == match.TeamBId));

                // Retrieve the football event timeline.
                var timelineEvents = await _context.FootballEventDetails
                    .AsNoTracking()
                    .Where(d =>
                        d.MatchEvent.MatchId == match.Id &&
                        !d.MatchEvent.IsVoided)
                    .Select(d => new
                    {
                        EventId = d.MatchEvent.Id,
                        EventType = d.MatchEvent.EventType,
                        TeamName = d.Team.Name,
                        PlayerName = d.Player != null
                            ? d.Player.Name : null,
                        OutgoingPlayerName = d.OutgoingPlayer != null
                            ? d.OutgoingPlayer.Name : null,
                        IncomingPlayerName = d.IncomingPlayer != null
                            ? d.IncomingPlayer.Name : null,
                        d.Period,
                        d.PeriodMinute,
                        d.AddedTimeMinute,
                        RecordedAtUtc = d.MatchEvent.RecordedAtUtc
                    })
                    .OrderBy(d => d.Period)
                    .ThenBy(d => d.PeriodMinute)
                    .ThenBy(d => d.RecordedAtUtc)
                    .ToListAsync();

                viewModel.Timeline = timelineEvents.Select(e =>
                    new FootballEventTimelineItemViewModel
                    {
                        EventId = e.EventId,

                        EventName = e.EventType switch
                        {
                            MatchEventType.Goal => "Goal",
                            MatchEventType.OwnGoal => "Own Goal",
                            MatchEventType.YellowCard => "Yellow Card",
                            MatchEventType.RedCard => "Red Card",
                            MatchEventType.Substitution => "Substitution",
                            _ => "Match Event"
                        },

                        TeamName = e.TeamName,

                        PlayerName =
                            e.EventType == MatchEventType.Substitution
                            ? $"{e.OutgoingPlayerName} → {e.IncomingPlayerName}"
                            : e.PlayerName ?? "Unknown Player",

                        EventTime = $"{e.Period} · {e.PeriodMinute}'" +
                            (e.AddedTimeMinute.HasValue
                                ? $"+{e.AddedTimeMinute}"
                                : string.Empty),

                        RecordedAtUtc = e.RecordedAtUtc
                    }).ToList();
            }

            return View(viewModel);
        }




        //GET :Matches/GetApprovedTeam./5
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetApprovedTeams(int tournamentId)
        {
            var teams = await _context.TournamentTeams
                .Where(tt => tt.TournamentId == tournamentId)
                .Include(tt => tt.Team)
                .OrderBy(tt => tt.Team.Name)
                .Select(tt => new
                {
                    id = tt.TeamId,
                    name = tt.Team.Name
                })
                .ToListAsync();

            return Json(teams);
        }

        // GET: Matches/Create
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            var viewModel = new MatchFormViewModel();

            await PopulateTournamentsAsync(viewModel);

            return View(viewModel);
        }

        //Post:Matches/Create
        // POST: Matches/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(MatchFormViewModel viewModel)
        {
            // Validate tournament, team registration, sport and match dates.
            await ValidateMatchDetailsAsync(viewModel);

            //Check whether either team has an overlapping match
            await ValidateTeamScheduleAsync(viewModel);

            //Check whether venue is not overlapped by 2 macthes
            await ValidateVenueScheduleAsync(viewModel);

            // 4. Save only when all validations pass.
            if (ModelState.IsValid)
            {
                var match = new Match
                {
                    TournamentId = viewModel.TournamentId!.Value,
                    TeamAId = viewModel.TeamAId!.Value,
                    TeamBId = viewModel.TeamBId!.Value,
                    StartDateTime = viewModel.StartDateTime!.Value,
                    EndDateTime = viewModel.EndDateTime!.Value,
                    Venue = viewModel.Venue.Trim()
                };

                _context.Matches.Add(match);

                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            // 5. Reload dropdowns if validation fails.
            await PopulateTournamentsAsync(viewModel);
            await PopulateTeamsAsync(viewModel);

            return View(viewModel);
        }


        // GET: Matches/Edit/5
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(Guid id)
        {
            if (id == Guid.Empty)
                return NotFound();


            var match = await _context.Matches
                .FirstOrDefaultAsync(m => m.PublicId == id);

            if (match == null)
                return NotFound();


            if (match.Status != MatchStatus.Scheduled)
            {
                TempData["ErrorMessage"] =
                    "Only scheduled matches can be edited.";

                return RedirectToAction(nameof(Index));
            }

            var viewModel = new MatchFormViewModel
            {
                Id = match.Id,
                PublicId = match.PublicId,
                TournamentId = match.TournamentId,
                TeamAId = match.TeamAId,
                TeamBId = match.TeamBId,
                StartDateTime = match.StartDateTime,
                EndDateTime = match.EndDateTime,
                Venue = match.Venue
            };

            await PopulateTournamentsAsync(viewModel);
            await PopulateTeamsAsync(viewModel);

            return View(viewModel);
        }

        // POST: Matches/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(Guid id, MatchFormViewModel viewModel)
        {
            // 1. Ensure the route ID matches the submitted ViewModel ID.
            if (id == Guid.Empty || id != viewModel.PublicId)
                return NotFound();

            // 2. Retrieve the existing match from the database.
            var existingMatch = await _context.Matches
                .FirstOrDefaultAsync(m => m.PublicId == id);

            if (existingMatch == null)
                return NotFound();

            if (existingMatch.Status != MatchStatus.Scheduled)
            {
                TempData["ErrorMessage"] =
                    "Only scheduled matches can be edited.";

                return RedirectToAction(nameof(Index));
            }

            // Validate tournament, team registration, sport and match dates.
            await ValidateMatchDetailsAsync(viewModel);

            // Exclude the current match while checking schedule conflicts.
            await ValidateTeamScheduleAsync(viewModel, existingMatch.Id);

            // Prevent  Venue overlapping 
            await ValidateVenueScheduleAsync(viewModel,existingMatch.Id);

            // 7. Update the existing entity only if all validations pass.
            if (ModelState.IsValid)
            {
                existingMatch.TournamentId = viewModel.TournamentId!.Value;
                existingMatch.TeamAId = viewModel.TeamAId!.Value;
                existingMatch.TeamBId = viewModel.TeamBId!.Value;
                existingMatch.StartDateTime = viewModel.StartDateTime!.Value;
                existingMatch.EndDateTime = viewModel.EndDateTime!.Value;
                existingMatch.Venue = viewModel.Venue.Trim();

                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            // 8. Reload dropdowns when validation fails.
            await PopulateTournamentsAsync(viewModel);
            await PopulateTeamsAsync(viewModel);

            return View(viewModel);
        }


        // Get: Matches/Delete/5
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(Guid id)
        {
            if (id == Guid.Empty)
                return NotFound();

            var match = await _context.Matches
                .Include(m => m.Tournament)
                .Include(m => m.TeamA)
                .Include(m => m.TeamB)
                .FirstOrDefaultAsync(m => m.PublicId == id);

            if (match == null) { return NotFound(); }

            if (match.Status != MatchStatus.Scheduled)
            {
                TempData["ErrorMessage"] =
                    "Only scheduled matches can be cancelled.";

                return RedirectToAction(nameof(Index));
            }

            return View(match);
        }

        //Post : Delete
        // POST: Matches/Delete/5
        [HttpPost]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(Guid id)
        {
            if (id == Guid.Empty)
                return NotFound();
            var match = await _context.Matches
                .FirstOrDefaultAsync(m => m.PublicId == id);

            if (match == null)
            {
                return NotFound();
            }

            // Only Scheduled matches can be cancelled.
            if (match.Status != MatchStatus.Scheduled)
            {
                TempData["ErrorMessage"] =
                    "Only scheduled matches can be cancelled.";

                return RedirectToAction(nameof(Index));
            }

            // Preserve the record and update its status.
            match.Status = MatchStatus.Cancelled;

            await _context.SaveChangesAsync();

            // Check whether the tournament can now be completed.
            // Check tournament completion independently.
            // Cancellation has already been saved successfully.
            try
            {
                await _tournamentLifecycleService.TryCompleteTournamentAsync(
                    match.TournamentId);
            }
            catch (Exception ex)
            {
                // Do not report cancellation as failed because of
                // a separate tournament lifecycle update failure.
                // Add an ILogger dependency if not already available.
                _logger.LogError(
        ex,
        "Match {MatchId} was cancelled, but tournament {TournamentId} completion check failed.",
        match.Id,
        match.TournamentId);
            }

            TempData["SuccessMessage"] =
                "Match cancelled successfully.";

            return RedirectToAction(nameof(Index));
        }


    }
}
