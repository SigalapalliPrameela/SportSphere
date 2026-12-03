
using System.ComponentModel.DataAnnotations;

namespace SportSphere.Models
{
    public class MatchPlayerParticipation
    {
        public int Id { get; set; }

        [Required]
        public int MatchId { get; set; }

        [Required]
        public int TeamId { get; set; }

        [Required]
        public int PlayerId { get; set; }

        public bool IsStartingPlayer { get; set; }

        public DateTime? StartedOnUtc { get; set; }

        public DateTime? EndedOnUtc { get; set; }

        // Navigation properties
        public Match Match { get; set; } = null!;

        public Team Team { get; set; } = null!;

        public Player Player { get; set; } = null!;
    }
}
