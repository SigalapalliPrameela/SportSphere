
namespace SportSphere.ViewModels
{
    public class MyTournamentApplicationViewModel
    {
        public int ApplicationId { get; set; }

        public string TournamentName { get; set; } = string.Empty;

        public string TeamName { get; set; } = string.Empty;

        public string SportName { get; set; } = string.Empty;

        public DateTime AppliedOn { get; set; }

        public string Status { get; set; } = string.Empty;

        public string? RejectionReason { get; set; }

        public DateTime? ReviewedOn { get; set; }
    }
}
