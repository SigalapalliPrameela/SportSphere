
using System.ComponentModel.DataAnnotations;

namespace SportSphere.Models
{
    public class Team
    {
        public int Id { get; set; }

        public Guid PublicId { get; set; } = Guid.NewGuid();

        [Required(ErrorMessage = "Team name is required.")]
        [StringLength(100, ErrorMessage = "Team name cannot exceed 100 characters.")]
        public string Name { get; set; } = string.Empty;

        [Required]
        public int ClubId { get; set; }

        [Required]
        public int SportId { get; set; }

        public GenderCategory GenderCategory { get; set; }
            = GenderCategory.Unspecified;

        public AgeCategory AgeCategory { get; set; }
            = AgeCategory.Unspecified;

        public bool IsActive { get; set; } = true;

        // Navigation property to the club-sport combination.
        public ClubSport ClubSport { get; set; } = null!;

        // Navigation property to team player relationship.
        public ICollection<TeamPlayer> TeamPlayers { get; set; }
            = new List<TeamPlayer>();
    }
}
