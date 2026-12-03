namespace SportSphere.ViewModels
{
    public class TournamentApplicationListViewModel
    {
        public int TournamentId { get; set; }

        public string TournamentName { get; set; } = string.Empty;

        public string SportName { get; set; } = string.Empty;

        public string Location { get; set; } = string.Empty;

        public DateTime StartDate { get; set; }

        public DateTime EndDate { get; set; }

        public DateTime RegistrationDeadline { get; set; }

        public string? ApplicationStatus { get; set; }

        public bool IsAlreadyRegistered { get; set; }
    }
}