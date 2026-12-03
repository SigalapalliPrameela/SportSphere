using SportSphere.Models;
namespace SportSphere.ViewModels
{
    public class MatchDetailsViewModel
    {
        public int MatchId { get; set; }

        public string TournamentName { get; set; } = string.Empty;

        public string SportName { get; set; } = string.Empty;
        public string TeamAName { get; set; } = string.Empty;

        public string TeamBName { get; set; } = string.Empty;

        public DateTime StartDateTime { get; set; }
        public DateTime EndDateTime { get; set; }

        public string Venue { get; set; } = string.Empty;

        public MatchStatus Status { get; set; }

        //Nullable because other sports may not have their scoring modele implemented yet
        public int? TeamAScore { get; set; }

        public int? TeamBScore { get; set; }

        // Final match result information.
        public MatchResultType? ResultType { get; set; }

        public string? WinnerTeamName { get; set; }

        public string? ResultSummary { get; set; }

        public DateTime? FinalizedOnUtc { get; set; }
        public List<FootballEventTimelineItemViewModel> Timeline { get; set; } = new();
    }
}
