
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SportSphere.Data;
using SportSphere.Models;
using SportSphere.Services;
using SportSphere.ViewModels;
using System.Security.Claims;
using System.Data;
namespace SportSphere.Controllers
{
    [Authorize(Roles = "MatchOfficial")]
    public class MatchOfficialController : Controller
    {
        private readonly SportSphereContext _context;
        private readonly IFootballScoringService _footballScoringService;

        public MatchOfficialController(SportSphereContext context ,IFootballScoringService footballScoringService)
        {
            _context = context;
            _footballScoringService = footballScoringService;
        }


        [HttpGet]
        public async Task<IActionResult> MyAssignedMatches()
        {
            var officialUserId =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(officialUserId))
            {
                return Forbid();
            }

            var assignments = await _context.MatchOfficialAssignments
                .AsNoTracking()
                .Where(a =>
                    a.OfficialUserId == officialUserId &&
                    a.DeactivatedOnUtc == null)
                .Include(a => a.Match)
                    .ThenInclude(m => m.Tournament)
                        .ThenInclude(t => t.Sport)
                .Include(a => a.Match)
                    .ThenInclude(m => m.TeamA)
                .Include(a => a.Match)
                    .ThenInclude(m => m.TeamB)
                .Include(a => a.OfficialUser)
                .OrderBy(a => a.Match.StartDateTime)
                .ToListAsync();

            var matches = assignments.Select(a =>
                new MatchListViewModel
                {
                    Match = a.Match,
                    AssignedOfficialEmail = a.OfficialUser.Email
                })
                .ToList();

            return View(matches);
        }


        [HttpGet]
        public async Task<IActionResult> UpcomingMatches()
        {
            var officialUserId =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(officialUserId))
            {
                return Forbid();
            }

            var now = DateTime.Now;

            var assignments = await _context.MatchOfficialAssignments
                .AsNoTracking()
                .Where(a =>
                    a.OfficialUserId == officialUserId &&
                    a.DeactivatedOnUtc == null &&
                    a.Match.Status == MatchStatus.Scheduled &&
                    a.Match.StartDateTime > now)
                .Include(a => a.Match)
                    .ThenInclude(m => m.Tournament)
                .Include(a => a.Match)
                    .ThenInclude(m => m.TeamA)
                .Include(a => a.Match)
                    .ThenInclude(m => m.TeamB)
                .Include(a => a.OfficialUser)
                .OrderBy(a => a.Match.StartDateTime)
                .ToListAsync();

            var matches = assignments.Select(a =>
                new MatchListViewModel
                {
                    Match = a.Match,
                    AssignedOfficialEmail = a.OfficialUser.Email
                })
                .ToList();

            return View(matches);
        }


        [HttpGet]
        public async Task<IActionResult> MatchResults()
        {
            var officialUserId =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(officialUserId))
            {
                return Forbid();
            }

            var assignments = await _context.MatchOfficialAssignments
                .AsNoTracking()
                .Where(a =>
                    a.OfficialUserId == officialUserId &&
                    a.DeactivatedOnUtc == null &&
                    a.Match.Status == MatchStatus.Completed)
                .Include(a => a.Match)
                    .ThenInclude(m => m.Tournament)
                .Include(a => a.Match)
                    .ThenInclude(m => m.TeamA)
                .Include(a => a.Match)
                    .ThenInclude(m => m.TeamB)
                .Include(a => a.OfficialUser)
                .OrderByDescending(a => a.Match.StartDateTime)
                .ToListAsync();

            var matches = assignments.Select(a =>
                new MatchListViewModel
                {
                    Match = a.Match,
                    AssignedOfficialEmail = a.OfficialUser.Email
                })
                .ToList();

            return View(matches);
        }

        // POST: MatchOfficial/RecordFootballEvent

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RecordFootballEvent(
            FootballEventInputModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] =
                    "Please provide valid event information.";

                if (model.MatchId > 0)
                {
                    return RedirectToAction(
                        nameof(FootballScoring),
                        new { matchId = model.MatchId });
                }

                return RedirectToAction(nameof(MyAssignedMatches));
            }

            var officialUserId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(officialUserId))
            {
                return Forbid();
            }

            var result = await _footballScoringService.RecordEventAsync(
                model, officialUserId);

            if (result.Success)
            {
                TempData["Success"] = result.Message;
            }
            else
            {
                TempData["Error"] = result.Message;
            }

            return RedirectToAction(
                nameof(FootballScoring),
                new { matchId = model.MatchId });
        }


        [HttpGet]
        public async Task<IActionResult> FootballScoring(int matchId)
        {
            var officialUserId = User.FindFirstValue(
                System.Security.Claims.ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(officialUserId))
            {
                return Forbid();
            }

            // Verify active match assignment.
            var hasActiveAssignment =
                await _context.MatchOfficialAssignments.AnyAsync(a =>
                    a.MatchId == matchId &&
                    a.OfficialUserId == officialUserId &&
                    a.DeactivatedOnUtc == null);

            if (!hasActiveAssignment)
            {
                return Forbid();
            }

            // Load match details.
            var match = await _context.Matches
                .AsNoTracking()
                .Include(m => m.Tournament)
                    .ThenInclude(t => t.Sport)
                .Include(m => m.TeamA)
                .Include(m => m.TeamB)
                .FirstOrDefaultAsync(m => m.Id == matchId);

            if (match == null)
            {
                return NotFound();
            }

            // Only football matches are supported here.
            if (!string.Equals(
                match.Tournament.Sport.NormalizedName,
                "FOOTBALL",
                StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest("This is not a football match.");
            }

            if (match.Status != MatchStatus.Scheduled &&
                match.Status != MatchStatus.InProgress)
            {
                return BadRequest("This match cannot currently be scored.");
            }

            // Load active players belonging to the two match teams.
            var players = await _context.TeamPlayers
                .AsNoTracking()
                .Where(tp =>
                    (tp.TeamId == match.TeamAId ||
                     tp.TeamId == match.TeamBId) &&
                    tp.LeftOn == null)
                .Select(tp => new FootballPlayerOptionViewModel
                {
                    PlayerId = tp.PlayerId,
                    PlayerName = tp.Player.Name,
                    TeamId = tp.TeamId
                })
                .ToListAsync();

            // Retrieve valid football scoring events for this match.
            var scoringEvents = await _context.FootballEventDetails
                .AsNoTracking()
                .Where(d =>
                    d.MatchEvent.MatchId == matchId &&
                    !d.MatchEvent.IsVoided)
                .Select(d => new
                {
                    EventType = d.MatchEvent.EventType,
                    d.TeamId,
                    d.BeneficiaryTeamId
                })
                .ToListAsync();

            // Calculate Team A's goals.
            int teamAScore = scoringEvents.Count(e =>
                (e.EventType == MatchEventType.Goal &&
                 e.TeamId == match.TeamAId)
                ||
                (e.EventType == MatchEventType.OwnGoal &&
                 e.BeneficiaryTeamId == match.TeamAId));

            // Calculate Team B's goals.
            int teamBScore = scoringEvents.Count(e =>
                (e.EventType == MatchEventType.Goal &&
                 e.TeamId == match.TeamBId)
                ||
                (e.EventType == MatchEventType.OwnGoal &&
                 e.BeneficiaryTeamId == match.TeamBId));


            // Retrieve recorded football events for the timeline.
            var timelineEvents = await _context.FootballEventDetails
                .AsNoTracking()
                .Where(d =>
                    d.MatchEvent.MatchId == matchId &&
                    !d.MatchEvent.IsVoided)
                .Select(d => new
                {
                    EventId = d.MatchEvent.Id,
                    EventType = d.MatchEvent.EventType,

                    TeamName = d.Team.Name,

                    PlayerName = d.Player != null
                        ? d.Player.Name
                        : null,

                    OutgoingPlayerName = d.OutgoingPlayer != null
                        ? d.OutgoingPlayer.Name
                        : null,

                    IncomingPlayerName = d.IncomingPlayer != null
                        ? d.IncomingPlayer.Name
                        : null,

                    d.Period,
                    d.PeriodMinute,
                    d.AddedTimeMinute,

                    RecordedAtUtc = d.MatchEvent.RecordedAtUtc
                })
                .OrderBy(d => d.Period)
                .ThenBy(d => d.PeriodMinute)
                .ThenBy(d => d.RecordedAtUtc)
                .ToListAsync();

            // Convert database records into timeline ViewModels.
            var timeline = timelineEvents.Select(e =>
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
                        _ => "Football Event"
                    },

                    TeamName = e.TeamName,

                    PlayerName = e.EventType == MatchEventType.Substitution
                        ? $"{e.OutgoingPlayerName} → {e.IncomingPlayerName}"
                        : e.PlayerName ?? "Unknown Player",

                    EventTime =
                        $"{e.Period} · {e.PeriodMinute}" +
                        (e.AddedTimeMinute.HasValue
                            ? $"+{e.AddedTimeMinute.Value}"
                            : "") + "'",

                    RecordedAtUtc = e.RecordedAtUtc
                }).ToList();


            // Prepare scoring page data.
            var viewModel = new FootballScoringViewModel
            {
                MatchId = match.Id,
                TournamentName = match.Tournament.Name,
                TeamAName = match.TeamA.Name,
                TeamBName = match.TeamB.Name,
                TeamAScore = teamAScore,
                TeamBScore = teamBScore,
                StartDateTime = match.StartDateTime,
                Venue = match.Venue,
                Status = match.Status,
                Timeline = timeline,

                Teams = new List<SelectListItem>
        {
            new SelectListItem
            {
                Value = match.TeamAId.ToString(),
                Text = match.TeamA.Name
            },
            new SelectListItem
            {
                Value = match.TeamBId.ToString(),
                Text = match.TeamB.Name
            }
        },

                Players = players
            };

            return View(viewModel);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> StartMatch(int matchId)
        {
            var officialUserId =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(officialUserId))
            {
                return Forbid();
            }

            if (matchId <= 0)
            {
                return BadRequest();
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            // Verify that this official is actively assigned to the match.
            var hasActiveAssignment =
                await _context.MatchOfficialAssignments.AnyAsync(a =>
                    a.MatchId == matchId &&
                    a.OfficialUserId == officialUserId &&
                    a.DeactivatedOnUtc == null);

            if (!hasActiveAssignment)
            {
                return Forbid();
            }

            // Load the match and its sport.
            var match = await _context.Matches
                .Include(m => m.Tournament)
                    .ThenInclude(t => t.Sport)
                .FirstOrDefaultAsync(m => m.Id == matchId);

            if (match == null)
            {
                return NotFound();
            }

            // Currently, our live scoring implementation supports Football.
            if (!string.Equals(
                match.Tournament.Sport.NormalizedName,
                "FOOTBALL",
                StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(
                    "Live scoring is currently supported only for Football.");
            }

            // A match can only be started once.
            if (match.Status != MatchStatus.Scheduled)
            {
                TempData["Error"] =
                    "Only scheduled matches can be started.";

                return RedirectToAction(nameof(MyAssignedMatches));
            }

            // Retrieve the existing scorecard, if one exists.
            var scorecard = await _context.MatchScores
                .SingleOrDefaultAsync(ms => ms.MatchId == matchId);

            if (scorecard != null &&
                (scorecard.ResultType != MatchResultType.Pending ||
                 scorecard.FinalizedOnUtc.HasValue))
            {
                TempData["Error"] =
                    "This match already has a finalized result.";

                return RedirectToAction(nameof(MyAssignedMatches));
            }

            // Create one scorecard for this match.
            if (scorecard == null)
            {
                scorecard = new MatchScore
                {
                    MatchId = match.Id,
                    ResultType = MatchResultType.Pending,
                    LastUpdatedOnUtc = DateTime.UtcNow
                };

                _context.MatchScores.Add(scorecard);
            }

            // Change the match status.
            match.Status = MatchStatus.InProgress;

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            TempData["Success"] =
                "Match started successfully. You can now record live events.";

            return RedirectToAction(
                nameof(FootballScoring),
                new { matchId = match.Id });
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CompleteMatch(int matchId)
        {
            var officialUserId =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(officialUserId))
            {
                return Forbid();
            }

            if (matchId <= 0)
            {
                return BadRequest();
            }

            // The service independently verifies assignment,
            // match status and result-finalization rules.
            var result = await _footballScoringService.FinalizeMatchAsync(
                matchId,
                officialUserId);

            if (result.Success)
            {
                TempData["Success"] = result.Message;

                // Send the official to the public match details page.
                return RedirectToAction(
                    "Details",
                    "Matches",
                    new { id = matchId });
            }

            TempData["Error"] = result.Message;

            return RedirectToAction(
                nameof(FootballScoring),
                new { matchId });
        }



    }
}
