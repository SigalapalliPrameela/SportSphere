using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace SportSphere.Models
{
    public class ClubManager
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        public IdentityUser User { get; set; } = null!;

        [Required]
        public int ClubId { get; set; }

        public Club Club { get; set; } = null!;

        public DateTime AssignedOnUtc { get; set; } = DateTime.UtcNow;

        public DateTime? DeactivatedOnUtc { get; set; }

        public bool IsActive { get; set; } = true;
    }
}