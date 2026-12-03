
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace SportSphere.Models
{
    public class MatchOfficialAssignment
    {
        public int Id { get; set; }

        [Required]
        public int MatchId { get; set; }

        [Required]
        [StringLength(450)]
        public string OfficialUserId { get; set; } = string.Empty;

        [Required]
        [StringLength(450)]
        public string AssignedByUserId { get; set; } = string.Empty;

        public DateTime AssignedOnUtc { get; set; } = DateTime.UtcNow;

        public DateTime? DeactivatedOnUtc { get; set; }

        // Assigned match
        public Match Match { get; set; } = null!;

        // MatchOfficial Identity account
        public IdentityUser OfficialUser { get; set; } = null!;

        // Admin who made the assignment
        public IdentityUser AssignedByUser { get; set; } = null!;
    }
}
