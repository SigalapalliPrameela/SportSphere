using Microsoft.AspNetCore.Mvc.Rendering;
using SportSphere.Models;

namespace SportSphere.ViewModels
{
    public class FootballScoringViewModel
    {
        public int MatchId { get; set; }

        public Guid PublicId { get; set; }
        public string TournamentName { get; set; } = string.Empty;

        public string TeamAName { get; set; } = string.Empty;

        public string TeamBName { get; set; } = string.Empty;

        public DateTime StartDateTime { get; set; }

        public string Venue { get; set; } = string.Empty;

        public MatchStatus Status { get; set; }

        public int TeamAScore { get; set; }
        public int TeamBScore { get; set; }

        public List<SelectListItem> Teams { get; set; }
            = new();

        public List<FootballPlayerOptionViewModel> Players { get; set; }
            = new();

        public List<FootballEventTimelineItemViewModel> Timeline { get; set; } = new();
    }
}