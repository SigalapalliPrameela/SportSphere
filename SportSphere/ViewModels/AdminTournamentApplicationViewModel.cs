
namespace SportSphere.ViewModels
{
    public class AdminTournamentApplicationViewModel
    {
        public int ApplicationId { get; set; }

        public string TournamentName { get; set; } = string.Empty;

        public string SportName { get; set; } = string.Empty;

        public string TeamName { get; set; } = string.Empty;

        public string ClubName { get; set; } = string.Empty;

        public string AppliedByUserName { get; set; } = string.Empty;

        public DateTime AppliedOn { get; set; }

        public string Status { get; set; } = string.Empty;

        public string? RejectionReason { get; set; }
    }
}
