
using SportSphere.Models;

namespace SportSphere.ViewModels
{
    public class MatchListViewModel
    {
        public Match Match { get; set; } = null!;

        // Visible only to Admin
        public string? AssignedOfficialEmail { get; set; }

        // Visible to all authenticated users
        public bool IsOfficialAssigned { get; set; }

        // Final result information
        public string? WinnerTeamName { get; set; }

        public int? TeamAScore { get; set; }

        public int? TeamBScore { get; set; }

        public MatchResultType? ResultType { get; set; }

        public string? ResultSummary { get; set; }

        public DateTime? FinalizedOnUtc { get; set; }
    }
}
