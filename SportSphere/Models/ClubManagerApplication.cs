using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace SportSphere.Models
{
    public enum ClubApplicationType
    {
        ExistingClub = 1,
        NewClub = 2
    }

    public enum ClubManagerApplicationStatus
    {
        Pending = 1,
        Approved = 2,
        Rejected = 3,
        Withdrawn = 4
    }
    public class ClubManagerApplication
    {
        public int Id { get; set; }

        // Identity user who submitted the application.
        [Required]
        public string UserId { get; set; } = string.Empty;

        public IdentityUser User { get; set; } = null!;

        // Is the applicant requesting an existing or new club?
        [Required]
        public ClubApplicationType ApplicationType { get; set; }

        // Existing club ID, or the actual club created after approval.
        public int? ClubId { get; set; }

        public Club? Club { get; set; }

        // Details used only when proposing a new club.
        [StringLength(50)]
        public string? ProposedClubName { get; set; }

        [StringLength(100)]
        public string? ProposedCity { get; set; }

        public int? ProposedFoundedYear { get; set; }

        // Applicant's position and explanation.
        [Required]
        [StringLength(100)]
        public string CurrentPositionInClub { get; set; } = string.Empty;

        // Optional explanation from the applicant.
        [StringLength(1000)]
        public string? ReasonForRequest { get; set; }

        // Application status.
        public ClubManagerApplicationStatus Status { get; set; }
            = ClubManagerApplicationStatus.Pending;

        public DateTime AppliedOnUtc { get; set; } = DateTime.UtcNow;

        // Admin review information.
        public string? ReviewedByUserId { get; set; }

        public IdentityUser? ReviewedByUser { get; set; }

        public DateTime? ReviewedOnUtc { get; set; }

        [StringLength(500)]
        public string? RejectionReason { get; set; }

        public ICollection<ClubManagerApplicationSport> ProposedSports { get; set; }
    = new List<ClubManagerApplicationSport>();
    }
}
