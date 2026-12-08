
using System.ComponentModel.DataAnnotations;

namespace SportSphere.Models
{
    public class Player
    {
        public int Id { get; set; }

        public Guid PublicId { get; set; } = Guid.NewGuid();

        [Required(ErrorMessage = "Player name is required.")]
        public string Name { get; set; } = string.Empty;

        // Retained temporarily during the DateOfBirth transition.
        [Range(16, 60, ErrorMessage = "Age must be between 16 and 60.")]
        public int Age { get; set; }

        // Nullable temporarily so existing player records remain valid.
        [DataType(DataType.Date)]
        public DateTime? DateOfBirth { get; set; }


        public bool IsActive { get; set; } = true;
        public GenderCategory Gender { get; set; }
            = GenderCategory.Unspecified;

        [Required(ErrorMessage = "Sport is required.")]
        public int SportId { get; set; }

        public Sport Sport { get; set; } = null!;

        [Required]
        public int ClubId { get; set; }

        public Club Club { get; set; } = null!;

        [Required(ErrorMessage = "City is required.")]
        public string City { get; set; } = string.Empty;

        public ICollection<TeamPlayer> TeamPlayers { get; set; }
            = new List<TeamPlayer>();
    }
}
