
using System.Data;
using Microsoft.EntityFrameworkCore;
using SportSphere.Data;
using SportSphere.Models;
using SportSphere.ViewModels;
using Microsoft.AspNetCore.SignalR;
using SportSphere.Hubs;
using SportSphere.Services;

namespace SportSphere.Services
{
    public class FootballScoringService : IFootballScoringService
    {
        private readonly SportSphereContext _context;
        private readonly IFootballEventValidationService _validationService;
        private readonly IHubContext<MatchScoringHub> _hubContext;
        private readonly ILogger<FootballScoringService> _logger;
        private readonly TournamentLifecycleService _tournamentLifecycleService;
        public FootballScoringService(
            SportSphereContext context,
            IFootballEventValidationService validationService,
            IHubContext<MatchScoringHub> hubContext,
            ILogger<FootballScoringService> logger,
            TournamentLifecycleService tournamentLifecycleService)
        {
            _context = context;
            _validationService = validationService;
            _hubContext = hubContext;
            _logger = logger;
            _tournamentLifecycleService = tournamentLifecycleService;

        }


        public async Task<(bool Success, string Message)> RecordEventAsync(
            FootballEventInputModel model,
            string officialUserId)
        {
            if (model == null ||
                string.IsNullOrWhiteSpace(officialUserId))
            {
                return (false, "Invalid match event request.");
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            try
            {
                // 1. Verify the official's active assignment.
                var hasActiveAssignment =
                    await _context.MatchOfficialAssignments.AnyAsync(a =>
                        a.MatchId == model.MatchId &&
                        a.OfficialUserId == officialUserId &&
                        a.DeactivatedOnUtc == null);

                if (!hasActiveAssignment)
                {
                    await transaction.RollbackAsync();

                    return (false,
                        "You are not assigned to officiate this match.");
                }

                // 2. Validate the submitted event.
                var errors = await _validationService.ValidateAsync(model);

                if (errors.Count > 0)
                {
                    await transaction.RollbackAsync();

                    return (false, string.Join(" ", errors));
                }

                // 3. Get the participating team IDs.
                var matchTeams = await _context.Matches
                    .AsNoTracking()
                    .Where(m => m.Id == model.MatchId)
                    .Select(m => new
                    {
                        m.TeamAId,
                        m.TeamBId
                    })
                    .SingleAsync();

                // 4. Retrieve the scorecard created when the match started.
                var scorecard = await _context.MatchScores
                    .SingleOrDefaultAsync(ms => ms.MatchId == model.MatchId);

                if (scorecard == null)
                {
                    await transaction.RollbackAsync();

                    return (false,
                        "The match scorecard is missing. Please contact the administrator.");
                }

                if (scorecard.FinalizedOnUtc.HasValue ||
                    scorecard.ResultType != MatchResultType.Pending)
                {
                    await transaction.RollbackAsync();

                    return (false,
                        "Events cannot be recorded because this match has been finalized.");
                }

                // 5. Create the main match event.
                var matchEvent = new MatchEvent
                {
                    MatchId = model.MatchId,
                    EventType = model.EventType,
                    RecordedByOfficialUserId = officialUserId,
                    RecordedAtUtc = DateTime.UtcNow
                };

                _context.MatchEvents.Add(matchEvent);

                await _context.SaveChangesAsync();

                // 6. Create football-specific event details.
                var footballDetail = new FootballEventDetail
                {
                    MatchEventId = matchEvent.Id,
                    TeamId = model.TeamId,
                    PlayerId = model.PlayerId,
                    BeneficiaryTeamId = model.BeneficiaryTeamId,
                    OutgoingPlayerId = model.OutgoingPlayerId,
                    IncomingPlayerId = model.IncomingPlayerId,
                    AssistPlayerId = model.AssistPlayerId,
                    Period = model.Period,
                    PeriodMinute = model.PeriodMinute,
                    AddedTimeMinute = model.AddedTimeMinute
                };

                _context.FootballEventDetails.Add(footballDetail);

                // Update the scorecard timestamp within the same transaction.
                scorecard.LastUpdatedOnUtc = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                // 7. Commit both records before broadcasting.
                await transaction.CommitAsync();

                // 8. Calculate the latest score from saved events.
                try
                {
                    var scoringEvents = await _context.FootballEventDetails
                        .AsNoTracking()
                        .Where(d =>
                            d.MatchEvent.MatchId == model.MatchId &&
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
                         e.TeamId == matchTeams.TeamAId)
                        ||
                        (e.EventType == MatchEventType.OwnGoal &&
                         e.BeneficiaryTeamId == matchTeams.TeamAId));

                    int teamBScore = scoringEvents.Count(e =>
                        (e.EventType == MatchEventType.Goal &&
                         e.TeamId == matchTeams.TeamBId)
                        ||
                        (e.EventType == MatchEventType.OwnGoal &&
                         e.BeneficiaryTeamId == matchTeams.TeamBId));

                    // 9. Broadcast the updated score to match viewers.
                    await _hubContext.Clients
                        .Group($"Match_{model.MatchId}")
                        .SendAsync(
                            "ReceiveScoreUpdate",
                            new
                            {
                                MatchId = model.MatchId,
                                TeamAScore = teamAScore,
                                TeamBScore = teamBScore
                            });
                }
                catch (Exception ex)
                {
                    // The event is already saved.
                    // Do not report a failed event because broadcasting failed.
                    _logger.LogError(
                        ex,
                        "Event {EventId} was saved, but live score broadcasting failed for match {MatchId}.",
                        matchEvent.Id,
                        model.MatchId);
                }

                // 10. Broadcast the newly recorded event to update the timeline.
                try
                {
                    var eventDetails = await _context.FootballEventDetails
                        .AsNoTracking()
                        .Where(d => d.MatchEventId == matchEvent.Id)
                        .Select(d => new
                        {
                            EventId = d.MatchEvent.Id,
                            EventType = d.MatchEvent.EventType,
                            TeamName = d.Team.Name,

                            PlayerName = d.MatchEvent.EventType ==
                                         MatchEventType.Substitution
                                ? $"{d.OutgoingPlayer!.Name} → {d.IncomingPlayer!.Name}"
                                : d.Player != null
                                    ? d.Player.Name
                                    : "Unknown Player",

                            d.Period,
                            d.PeriodMinute,
                            d.AddedTimeMinute
                        })
                        .SingleAsync();

                    var eventName = eventDetails.EventType switch
                    {
                        MatchEventType.Goal => "Goal",
                        MatchEventType.OwnGoal => "Own Goal",
                        MatchEventType.YellowCard => "Yellow Card",
                        MatchEventType.RedCard => "Red Card",
                        MatchEventType.Substitution => "Substitution",
                        _ => "Match Event"
                    };

                    var eventTime = $"{eventDetails.Period} · " +
                                    $"{eventDetails.PeriodMinute}'" +
                                    (eventDetails.AddedTimeMinute.HasValue
                                        ? $"+{eventDetails.AddedTimeMinute}"
                                        : string.Empty);

                    await _hubContext.Clients
                        .Group($"Match_{model.MatchId}")
                        .SendAsync(
                            "ReceiveMatchEvent",
                            new
                            {
                                EventId = eventDetails.EventId,
                                EventName = eventName,
                                TeamName = eventDetails.TeamName,
                                PlayerName = eventDetails.PlayerName,
                                EventTime = eventTime
                            });
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Event {EventId} was saved, but timeline broadcasting failed for match {MatchId}.",
                        matchEvent.Id,
                        model.MatchId);
                }

                return (true, "Football event recorded successfully.");
            }
            catch (DbUpdateException ex)
            {
                await transaction.RollbackAsync();

                _logger.LogError(
                    ex,
                    "Database error while recording a football event for match {MatchId}.",
                    model.MatchId);

                return (false,
                    "Unable to record the event. Please try again.");
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<(bool Success, string Message)> FinalizeMatchAsync(
            int matchId,
            string officialUserId)
        {
            if (matchId <= 0 || string.IsNullOrWhiteSpace(officialUserId))
            {
                return (false, "Invalid match finalization request.");
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            try
            {
                // 1. Verify the official's active assignment.
                var hasActiveAssignment =
                    await _context.MatchOfficialAssignments.AnyAsync(a =>
                        a.MatchId == matchId &&
                        a.OfficialUserId == officialUserId &&
                        a.DeactivatedOnUtc == null);

                if (!hasActiveAssignment)
                {
                    await transaction.RollbackAsync();

                    return (false,
                        "You are not assigned to officiate this match.");
                }

                // 2. Load the match and its participating teams.
                var match = await _context.Matches
                    .Include(m => m.Tournament)
                        .ThenInclude(t => t.Sport)
                    .Include(m => m.TeamA)
                    .Include(m => m.TeamB)
                    .FirstOrDefaultAsync(m => m.Id == matchId);

                if (match == null)
                {
                    await transaction.RollbackAsync();
                    return (false, "Match not found.");
                }

                // 3. Only Football finalization is implemented currently.
                if (!string.Equals(
                    match.Tournament.Sport.NormalizedName,
                    "FOOTBALL",
                    StringComparison.OrdinalIgnoreCase))
                {
                    await transaction.RollbackAsync();

                    return (false,
                        "Finalization is currently supported only for Football.");
                }

                // 4. Only an in-progress match can be finalized.
                if (match.Status != MatchStatus.InProgress)
                {
                    await transaction.RollbackAsync();

                    return (false,
                        "Only an in-progress match can be completed.");
                }

                // 5. Retrieve the scorecard created when the match started.
                var scorecard = await _context.MatchScores
                    .SingleOrDefaultAsync(ms => ms.MatchId == matchId);

                if (scorecard == null)
                {
                    await transaction.RollbackAsync();

                    return (false,
                        "The match scorecard is missing. Please contact the administrator.");
                }

                if (scorecard.FinalizedOnUtc.HasValue ||
                    scorecard.ResultType != MatchResultType.Pending)
                {
                    await transaction.RollbackAsync();

                    return (false, "This match has already been finalized.");
                }

                // 6. Calculate the final score from valid football events.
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

                // 7. Determine the result automatically.
                if (teamAScore > teamBScore)
                {
                    scorecard.ResultType = MatchResultType.TeamAWin;
                    scorecard.WinnerTeamId = match.TeamAId;
                    scorecard.ResultSummary =
                    $"{match.TeamA.Name} won {teamAScore}-{teamBScore}.";
                }
                else if (teamBScore > teamAScore)
                {
                    scorecard.ResultType = MatchResultType.TeamBWin;
                    scorecard.WinnerTeamId = match.TeamBId;
                    scorecard.ResultSummary =
                    $"{match.TeamB.Name} won {teamBScore}-{teamAScore}.";
                }
                else
                {
                    scorecard.ResultType = MatchResultType.Draw;
                    scorecard.WinnerTeamId = null;
                    scorecard.ResultSummary =
                    $"The match ended in a {teamAScore}-{teamBScore} draw.";
                }

                // 8. Save finalization audit information.
                var finalizedAt = DateTime.UtcNow;

                scorecard.FinalizedOnUtc = finalizedAt;
                scorecard.FinalizedByOfficialUserId = officialUserId;
                scorecard.LastUpdatedOnUtc = finalizedAt;

                // 9. Complete the match.
                match.Status = MatchStatus.Completed;

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                // Check whether the tournament can now be completed.
                // Match finalization has already committed successfully.
                // A tournament lifecycle failure must not undo that success.
                try
                {
                    await _tournamentLifecycleService.TryCompleteTournamentAsync(
                        match.TournamentId);
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Match {MatchId} was finalized, but tournament {TournamentId} completion check failed.",
                        matchId,
                        match.TournamentId);
                }

                // 10. Notify connected viewers after the database commit.
                try
                {
                    await _hubContext.Clients
                        .Group($"Match_{matchId}")
                        .SendAsync(
                            "ReceiveScoreUpdate",
                            new
                            {
                                MatchId = matchId,
                                TeamAScore = teamAScore,
                                TeamBScore = teamBScore
                            });
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Match {MatchId} was finalized, but the final score broadcast failed.",
                        matchId);
                }

                return (true,
                    $"Match completed successfully. Final score: {teamAScore}-{teamBScore}.");
            }
            catch (DbUpdateException ex)
            {
                await transaction.RollbackAsync();

                _logger.LogError(
                    ex,
                    "Database error while finalizing match {MatchId}.",
                    matchId);

                return (false,
                    "Unable to finalize the match. Please try again.");
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }


    }
}
