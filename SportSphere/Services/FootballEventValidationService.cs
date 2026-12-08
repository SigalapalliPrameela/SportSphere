
using Microsoft.EntityFrameworkCore;
using SportSphere.Data;
using SportSphere.Models;
using SportSphere.ViewModels;

namespace SportSphere.Services
{
    public class FootballEventValidationService
        : IFootballEventValidationService
    {
        private readonly SportSphereContext _context;

        public FootballEventValidationService(
            SportSphereContext context)
        {
            _context = context;
        }

        public async Task<IReadOnlyList<string>> ValidateAsync(
            FootballEventInputModel model)
        {
            var errors = new List<string>();

            // 1. Validate the event type.
            if (!Enum.IsDefined(typeof(MatchEventType), model.EventType) ||
                model.EventType is not (
                    MatchEventType.Goal or
                    MatchEventType.OwnGoal or
                    MatchEventType.YellowCard or
                    MatchEventType.RedCard or
                    MatchEventType.Substitution))
            {
                errors.Add("Invalid football event type.");
                return errors;
            }

            // 2. Validate basic IDs.
            if (model.MatchId <= 0 || model.TeamId <= 0)
            {
                errors.Add("Invalid match or team selection.");
                return errors;
            }

            // 3. Validate the match.
            var match = await _context.Matches
                .AsNoTracking()
                .Include(m => m.Tournament)
                    .ThenInclude(t => t.Sport)
                .FirstOrDefaultAsync(m => m.Id == model.MatchId);

            if (match == null)
            {
                errors.Add("The selected match does not exist.");
                return errors;
            }

            // Events can only be recorded after the match has started.
            if (match.Status != MatchStatus.InProgress)
            {
                errors.Add(
                    "Events can only be recorded while the match is in progress.");

                return errors;
            }

            // 4. Ensure this is a football match.
            if (!string.Equals(
                    match.Tournament.Sport.NormalizedName,
                    "FOOTBALL",
                    StringComparison.OrdinalIgnoreCase))
            {
                errors.Add("This match is not a football match.");
                return errors;
            }

            // 5. Validate participating team.
            if (model.TeamId != match.TeamAId &&
                model.TeamId != match.TeamBId)
            {
                errors.Add(
                    "The selected team does not participate in this match.");

                return errors;
            }

            var opposingTeamId =
                model.TeamId == match.TeamAId
                    ? match.TeamBId
                    : match.TeamAId;

            // 6. Validate period.
            if (!Enum.IsDefined(typeof(FootballPeriod), model.Period) ||
                model.Period == FootballPeriod.PenaltyShootout)
            {
                errors.Add(
                    "The selected period is not supported for normal football events.");
            }
            else
            {
                int maximumMinute =
                    model.Period is FootballPeriod.FirstHalf
                        or FootballPeriod.SecondHalf
                        ? 45
                        : 15;

                if (model.PeriodMinute < 1 ||
                    model.PeriodMinute > maximumMinute)
                {
                    errors.Add(
                        $"The selected period allows minutes from 1 to {maximumMinute}.");
                }
            }

            // 7. Validate added time.
            if (model.AddedTimeMinute.HasValue &&
                (model.AddedTimeMinute.Value < 1 ||
                 model.AddedTimeMinute.Value > 30))
            {
                errors.Add("Added time must be between 1 and 30 minutes.");
            }

            // 8. Validate event-specific information.
            switch (model.EventType)
            {
                case MatchEventType.Goal:
                    {
                        if (!model.PlayerId.HasValue)
                        {
                            errors.Add("Select the goal scorer.");
                        }
                        else if (!await IsActiveTeamPlayerAsync(
                                     model.TeamId, model.PlayerId.Value))
                        {
                            errors.Add(
                                "The selected scorer does not belong to this team's active roster.");
                        }
                        else if (await IsPlayerDismissedAsync(
                                     model.MatchId, model.TeamId, model.PlayerId.Value))
                        {
                            errors.Add(
                                "A dismissed player cannot participate in further match events.");
                        }

                        if (model.AssistPlayerId.HasValue)
                        {
                            if (model.AssistPlayerId == model.PlayerId)
                            {
                                errors.Add(
                                    "A player cannot assist their own goal.");
                            }
                            else if (!await IsActiveTeamPlayerAsync(
                                         model.TeamId,
                                         model.AssistPlayerId.Value))
                            {
                                errors.Add(
                                    "The assist player does not belong to this team's active roster.");
                            }
                            else if (await IsPlayerDismissedAsync(
                                         model.MatchId, model.TeamId,
                                         model.AssistPlayerId.Value))
                            {
                                errors.Add(
                                    "A dismissed player cannot participate in further match events.");
                            }
                        }

                        if (model.BeneficiaryTeamId.HasValue ||
                            model.OutgoingPlayerId.HasValue ||
                            model.IncomingPlayerId.HasValue)
                        {
                            errors.Add(
                                "Own-goal and substitution details are not applicable to a normal goal.");
                        }

                        break;
                    }

                case MatchEventType.OwnGoal:
                    {
                        if (!model.PlayerId.HasValue)
                        {
                            errors.Add("Select the player who scored the own goal.");
                        }
                        else if (!await IsActiveTeamPlayerAsync(
                                     model.TeamId, model.PlayerId.Value))
                        {
                            errors.Add(
                                "The selected player does not belong to this team's active roster.");
                        }
                        else if (await IsPlayerDismissedAsync(
                                     model.MatchId, model.TeamId, model.PlayerId.Value))
                        {
                            errors.Add(
                                "A dismissed player cannot participate in further match events.");
                        }

                        if (model.BeneficiaryTeamId != opposingTeamId)
                        {
                            errors.Add(
                                "An own goal must be awarded to the opposing team.");
                        }

                        if (model.AssistPlayerId.HasValue ||
                            model.OutgoingPlayerId.HasValue ||
                            model.IncomingPlayerId.HasValue)
                        {
                            errors.Add(
                                "Assist and substitution details are not applicable to an own goal.");
                        }

                        break;
                    }

                case MatchEventType.YellowCard:
                case MatchEventType.RedCard:
                    {
                        if (!model.PlayerId.HasValue)
                        {
                            errors.Add("Select the player receiving the card.");
                        }
                        else if (!await IsActiveTeamPlayerAsync(
                                     model.TeamId, model.PlayerId.Value))
                        {
                            errors.Add(
                                "The selected player does not belong to this team's active roster.");
                        }
                        else
                        {
                            var playerId = model.PlayerId.Value;
                            var alreadyDismissed = await IsPlayerDismissedAsync(
                                model.MatchId, model.TeamId, playerId);

                            if (alreadyDismissed)
                            {
                                errors.Add(
                                    "This player has already been dismissed and cannot receive another card.");
                            }
                            // A second yellow is accepted. Once it is saved,
                            // IsPlayerDismissedAsync will treat the player as dismissed.
                            // A third card is rejected by the alreadyDismissed check above.
                        }

                        if (model.AssistPlayerId.HasValue ||
                            model.BeneficiaryTeamId.HasValue ||
                            model.OutgoingPlayerId.HasValue ||
                            model.IncomingPlayerId.HasValue)
                        {
                            errors.Add(
                                "Only the card recipient should be supplied for a card event.");
                        }

                        break;
                    }

                case MatchEventType.Substitution:
                    {
                        if (!model.OutgoingPlayerId.HasValue ||
                            !model.IncomingPlayerId.HasValue)
                        {
                            errors.Add(
                                "Select both outgoing and incoming players.");

                            break;
                        }

                        if (model.OutgoingPlayerId == model.IncomingPlayerId)
                        {
                            errors.Add(
                                "Outgoing and incoming players must be different.");

                            break;
                        }

                        var outgoingIsMember =
                            await IsActiveTeamPlayerAsync(
                                model.TeamId,
                                model.OutgoingPlayerId.Value);

                        var incomingIsMember =
                            await IsActiveTeamPlayerAsync(
                                model.TeamId,
                                model.IncomingPlayerId.Value);

                        if (!outgoingIsMember || !incomingIsMember)
                        {
                            errors.Add(
                                "Both substitution players must belong to the selected team's active roster.");
                        }
                        else
                        {
                            var outgoingDismissed = await IsPlayerDismissedAsync(
                                model.MatchId, model.TeamId,
                                model.OutgoingPlayerId.Value);
                            var incomingDismissed = await IsPlayerDismissedAsync(
                                model.MatchId, model.TeamId,
                                model.IncomingPlayerId.Value);

                            if (outgoingDismissed || incomingDismissed)
                            {
                                errors.Add(
                                    "A dismissed player cannot take part in a substitution.");
                            }
                        }

                        if (model.PlayerId.HasValue ||
                            model.AssistPlayerId.HasValue ||
                            model.BeneficiaryTeamId.HasValue)
                        {
                            errors.Add(
                                "Goal and card details are not applicable to a substitution.");
                        }

                        break;
                    }
            }

            return errors;
        }

        private async Task<bool> IsActiveTeamPlayerAsync(
            int teamId,
            int playerId)
        {
            return await _context.TeamPlayers.AnyAsync(tp =>
                tp.TeamId == teamId &&
                tp.PlayerId == playerId &&
                tp.LeftOn == null);
        }

        private async Task<int> CountNonVoidedYellowCardsAsync(
            int matchId,
            int teamId,
            int playerId)
        {
            return await _context.FootballEventDetails
                .CountAsync(d =>
                    d.MatchEvent.MatchId == matchId &&
                    !d.MatchEvent.IsVoided &&
                    d.MatchEvent.EventType == MatchEventType.YellowCard &&
                    d.TeamId == teamId &&
                    d.PlayerId == playerId);
        }

        private async Task<bool> IsPlayerDismissedAsync(
            int matchId,
            int teamId,
            int playerId)
        {
            var hasDirectRedCard = await _context.FootballEventDetails
                .AnyAsync(d =>
                    d.MatchEvent.MatchId == matchId &&
                    !d.MatchEvent.IsVoided &&
                    d.MatchEvent.EventType == MatchEventType.RedCard &&
                    d.TeamId == teamId &&
                    d.PlayerId == playerId);

            if (hasDirectRedCard)
                return true;

            return await CountNonVoidedYellowCardsAsync(
                matchId, teamId, playerId) >= 2;
        }
    }
}
