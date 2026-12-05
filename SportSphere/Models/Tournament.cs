
using System.ComponentModel.DataAnnotations;
using SportSphere.Validation;

namespace SportSphere.Models
{
    public class Tournament
    {
        public int Id { get; set; }

        public Guid PublicId { get; set; } = Guid.NewGuid();

        [Required(ErrorMessage = "Tournament name is required.")]
        [StringLength(100, ErrorMessage = "Tournament name cannot exceed 100 characters.")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select a sport.")]
        public int SportId { get; set; }

        public Sport Sport { get; set; } = null!;

        [Required(ErrorMessage = "Location is required.")]
        public string Location { get; set; } = string.Empty;

        [DataType(DataType.Date)]
        public DateTime StartDate { get; set; }

        [DataType(DataType.Date)]
        [DateRange]
        public DateTime EndDate { get; set; }

        public TournamentStatus Status { get; set; }
            = TournamentStatus.Draft;

        [DataType(DataType.Date)]
        public DateTime RegistrationDeadline { get; set; }

        public GenderCategory GenderCategory { get; set; }
            = GenderCategory.Unspecified;

        public AgeCategory AgeCategory { get; set; }
            = AgeCategory.Unspecified;

        [DataType(DataType.Date)]
        public DateTime? EligibilityDate { get; set; }

        [Range(1, 100, ErrorMessage = "Minimum squad size must be between 1 and 100.")]
        public int MinPlayers { get; set; }

        [Range(1, 100, ErrorMessage = "Maximum squad size must be between 1 and 100.")]
        public int MaxPlayers { get; set; }
    }
}
