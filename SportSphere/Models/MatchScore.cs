using System.ComponentModel.DataAnnotations;

namespace SportSphere.Models
{
    public class MatchScore
    {
        public int Id { get; set; }

        // One scorecard per match
        [Required]
        public int MatchId { get; set; }

        // Final result information
        public MatchResultType ResultType { get; set; }
            = MatchResultType.Pending;

        // Set only when Team A or Team B wins
        public int? WinnerTeamId { get; set; }

        [StringLength(500)]
        public string? ResultSummary { get; set; }

        // Finalization audit information
        public DateTime? FinalizedOnUtc { get; set; }

        [StringLength(450)]
        public string? FinalizedByOfficialUserId { get; set; }

        // Last successful score update
        public DateTime LastUpdatedOnUtc { get; set; }
            = DateTime.UtcNow;

        // Navigation properties
        public Match Match { get; set; } = null!;
    }
}