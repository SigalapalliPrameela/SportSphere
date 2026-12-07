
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
                return Forbid();

            var assignments = await _context.MatchOfficialAssignments
                .AsNoTracking()
                .Where(a =>
                    a.OfficialUserId == officialUserId &&
                    a.DeactivatedOnUtc == null &&
                    a.Match.Status == MatchStatus.Completed)
                .Include(a => a.Match)
                    .ThenInclude(m => m.Tournament)
                        .ThenInclude(t => t.Sport)
                .Include(a => a.Match)
                    .ThenInclude(m => m.TeamA)
                .Include(a => a.Match)
                    .ThenInclude(m => m.TeamB)
                .Include(a => a.Match)
                    .ThenInclude(m => m.MatchScore)
                .OrderByDescending(a => a.Match.StartDateTime)
                .ToListAsync();

            var matchIds = assignments
                .Select(a => a.Match.Id)
                .ToList();

            // Retrieve all non-voided football scoring events.
            var footballEvents = await _context.FootballEventDetails
                .AsNoTracking()
                .Where(d =>
                    matchIds.Contains(d.MatchEvent.MatchId) &&
                    !d.MatchEvent.IsVoided)
                .Select(d => new
                {
                    MatchId = d.MatchEvent.MatchId,
                    EventType = d.MatchEvent.EventType,
                    d.TeamId,
                    d.BeneficiaryTeamId
                })
                .ToListAsync();

            var matches = assignments.Select(a =>
            {
                var match = a.Match;
                var scorecard = match.MatchScore;

                var viewModel = new MatchListViewModel
                {
                    Match = match
                };

                // Display result information only after finalization.
                if (scorecard?.FinalizedOnUtc.HasValue == true)
                {
                    viewModel.ResultType = scorecard.ResultType;
                    viewModel.ResultSummary = scorecard.ResultSummary;
                    viewModel.FinalizedOnUtc = scorecard.FinalizedOnUtc;

                    if (scorecard.WinnerTeamId == match.TeamAId)
                    {
                        viewModel.WinnerTeamName = match.TeamA.Name;
                    }
                    else if (scorecard.WinnerTeamId == match.TeamBId)
                    {
                        viewModel.WinnerTeamName = match.TeamB.Name;
                    }
                }

                // Calculate football scores using non-voided events.
                if (match.Tournament.Sport.NormalizedName == "FOOTBALL")
                {
                    var matchEvents = footballEvents
                        .Where(e => e.MatchId == match.Id);

                    viewModel.TeamAScore = matchEvents.Count(e =>
                        (e.EventType == MatchEventType.Goal &&
                         e.TeamId == match.TeamAId)
                        ||
                        (e.EventType == MatchEventType.OwnGoal &&
                         e.BeneficiaryTeamId == match.TeamAId));

                    viewModel.TeamBScore = matchEvents.Count(e =>
                        (e.EventType == MatchEventType.Goal &&
                         e.TeamId == match.TeamBId)
                        ||
                        (e.EventType == MatchEventType.OwnGoal &&
                         e.BeneficiaryTeamId == match.TeamBId));
                }

                return viewModel;
            }).ToList();

            return View(matches);
        }


        // POST: MatchOfficial/RecordFootballEvent

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RecordFootballEvent(
            Guid id,
            FootballEventInputModel model)
        {
            if (id == Guid.Empty || model.MatchId <= 0)
                return NotFound();

            var match = await _context.Matches
                .FirstOrDefaultAsync(m =>
                    m.PublicId == id &&
                    m.Id == model.MatchId);

            if (match == null)
                return NotFound();
            var officialUserId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(officialUserId))
                return Forbid();

            if (model.MatchId <= 0)
                return RedirectToAction(nameof(MyAssignedMatches));

            // Get the public GUID for the browser redirect.
            var matchPublicId = await _context.Matches
                .Where(m => m.Id == model.MatchId)
                .Select(m => (Guid?)m.PublicId)
                .FirstOrDefaultAsync();

            if (matchPublicId == null || matchPublicId == Guid.Empty)
                return NotFound();

            // Verify that this official is assigned to this match.
            var hasActiveAssignment =
                await _context.MatchOfficialAssignments.AnyAsync(a =>
                    a.MatchId == model.MatchId &&
                    a.OfficialUserId == officialUserId &&
                    a.DeactivatedOnUtc == null);

            if (!hasActiveAssignment)
                return Forbid();

            if (!ModelState.IsValid)
            {
                TempData["Error"] =
                    "Please provide valid event information.";

                return RedirectToAction(
                    nameof(FootballScoring),
                    new { id = match.PublicId });
            }

            var result = await _footballScoringService.RecordEventAsync(
                model, officialUserId);

            if (result.Success)
                TempData["Success"] = result.Message;
            else
                TempData["Error"] = result.Message;

            return RedirectToAction(
                nameof(FootballScoring),
                new { id = match.PublicId });
        }




        [HttpGet]
        public async Task<IActionResult> FootballScoring(Guid id)
        {
            if (id == Guid.Empty)
                return NotFound();

            var officialUserId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(officialUserId))
                return Forbid();

            var match = await _context.Matches
                .AsNoTracking()
                .Include(m => m.Tournament)
                    .ThenInclude(t => t.Sport)
                .Include(m => m.TeamA)
                .Include(m => m.TeamB)
                .FirstOrDefaultAsync(m => m.PublicId == id);

            if (match == null)
                return NotFound();

            var matchId = match.Id;

            var hasActiveAssignment =
                await _context.MatchOfficialAssignments.AnyAsync(a =>
                    a.MatchId == matchId &&
                    a.OfficialUserId == officialUserId &&
                    a.DeactivatedOnUtc == null);

            if (!hasActiveAssignment)
                return Forbid();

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

            int teamAScore = scoringEvents.Count(e =>
                (e.EventType == MatchEventType.Goal &&
                 e.TeamId == match.TeamAId)
                ||
                (e.EventType == MatchEventType.OwnGoal &&
                 e.BeneficiaryTeamId == match.TeamAId));

            int teamBScore = scoringEvents.Count(e =>
                (e.EventType == MatchEventType.Goal &&
                 e.TeamId == match.TeamBId)
                ||
                (e.EventType == MatchEventType.OwnGoal &&
                 e.BeneficiaryTeamId == match.TeamBId));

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

            var viewModel = new FootballScoringViewModel
            {
                MatchId = match.Id,
                PublicId = match.PublicId,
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
        public async Task<IActionResult> StartMatch(Guid id)
        {
            var officialUserId =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(officialUserId))
                return Forbid();

            if (id == Guid.Empty)
                return NotFound();

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            var match = await _context.Matches
                .Include(m => m.Tournament)
                    .ThenInclude(t => t.Sport)
                .FirstOrDefaultAsync(m => m.PublicId == id);

            if (match == null)
                return NotFound();

            var matchId = match.Id;

            var hasActiveAssignment =
                await _context.MatchOfficialAssignments.AnyAsync(a =>
                    a.MatchId == matchId &&
                    a.OfficialUserId == officialUserId &&
                    a.DeactivatedOnUtc == null);

            if (!hasActiveAssignment)
                return Forbid();

            // NEW: The Admin must start the tournament first.
            if (match.Tournament.Status != TournamentStatus.InProgress)
            {
                TempData["Error"] =
                    "The tournament has not been started by the Admin yet. You can start this match only after the tournament is In Progress.";

                return RedirectToAction(nameof(MyAssignedMatches));
            }

            if (!string.Equals(
                match.Tournament.Sport.NormalizedName,
                "FOOTBALL",
                StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(
                    "Live scoring is currently supported only for Football.");
            }

            if (match.Status != MatchStatus.Scheduled)
            {
                TempData["Error"] =
                    "Only scheduled matches can be started.";

                return RedirectToAction(nameof(MyAssignedMatches));
            }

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

            if (scorecard == null)
            {
                scorecard = new MatchScore
                {
                    MatchId = matchId,
                    ResultType = MatchResultType.Pending,
                    LastUpdatedOnUtc = DateTime.UtcNow
                };

                _context.MatchScores.Add(scorecard);
            }

            match.Status = MatchStatus.InProgress;

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            TempData["Success"] =
                "Match started successfully. You can now record live events.";

            return RedirectToAction(
                nameof(FootballScoring),
                new { id = match.PublicId });
        }




        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CompleteMatch(Guid id)
        {
            var officialUserId =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(officialUserId))
                return Forbid();

            if (id == Guid.Empty)
                return NotFound();

            var match = await _context.Matches
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.PublicId == id);

            if (match == null)
                return NotFound();

            var matchId = match.Id;

            var result = await _footballScoringService.FinalizeMatchAsync(
                matchId,
                officialUserId);

            if (result.Success)
            {
                TempData["Success"] = result.Message;

                return RedirectToAction(
                    "Details",
                    "Matches",
                    new { id = match.PublicId });
            }

            TempData["Error"] = result.Message;

            return RedirectToAction(
                nameof(FootballScoring),
                new { id = match.PublicId });
        }




    }
}
