
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace SportSphere.Models
{
    public class Match
    {
        public int Id { get; set; }

        public Guid PublicId { get; set; } = Guid.NewGuid();
        [Required]
        public int TeamAId { get; set; }

        [Required]
        public int TeamBId { get; set; }

        [Required]
        public DateTime StartDateTime { get; set; }

        [Required]
        public DateTime EndDateTime { get; set; }

        [Required(ErrorMessage = "Venue is required.")]
        [StringLength(200)]
        public string Venue { get; set; } = string.Empty;

        [Required]
        public int TournamentId { get; set; }

        public MatchStatus Status { get; set; } = MatchStatus.Scheduled;

        [ValidateNever]
        public Tournament Tournament { get; set; } = null!;

        [ValidateNever]
        public Team TeamA { get; set; } = null!;

        [ValidateNever]
        public Team TeamB { get; set; } = null!;

        [ValidateNever]
        public MatchScore? MatchScore { get; set; }
    }
}
