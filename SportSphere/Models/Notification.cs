
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace SportSphere.Models
{
    public class Notification
    {
        public int Id { get; set; }

        [Required]
        public string RecipientUserId { get; set; } = string.Empty;

        [Required]
        [StringLength(150)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [StringLength(500)]
        public string Message { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string Type { get; set; } = string.Empty;

        public DateTime CreatedOnUtc { get; set; } = DateTime.UtcNow;

        public bool IsRead { get; set; } = false;

        public DateTime? ReadOnUtc { get; set; }

        public int? RelatedApplicationId { get; set; }

        // Navigation properties
        public IdentityUser RecipientUser { get; set; } = null!;

        public TournamentTeamApplication? RelatedApplication { get; set; }
    }
}
