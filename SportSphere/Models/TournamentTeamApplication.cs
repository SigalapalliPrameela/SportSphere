
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace SportSphere.Models
{
    public class TournamentTeamApplication
    {
        public int Id { get; set; }

        [Required]
        public int TournamentId { get; set; }

        [Required]
        public int TeamId { get; set; }

        [Required]
        public int ClubId { get; set; }

        [Required]
        public string AppliedByUserId { get; set; } = string.Empty;

        public DateTime AppliedOn { get; set; } = DateTime.UtcNow;

        [Required]
        [StringLength(20)]
        public string Status { get; set; } = "Pending";

        public string? ReviewedByUserId { get; set; }

        public DateTime? ReviewedOn { get; set; }

        [Timestamp]
        public byte[] RowVersion { get; set; } = null!;  // to prevent concurrency issues 

        [StringLength(500)]
        public string? RejectionReason { get; set; }

        public Tournament Tournament { get; set; } = null!;

        public Team Team { get; set; } = null!;

        public IdentityUser AppliedByUser { get; set; } = null!;

        public IdentityUser? ReviewedByUser { get; set; }
    }
}
