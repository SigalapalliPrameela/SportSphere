using System.ComponentModel.DataAnnotations;

namespace SportSphere.Models
{
    public class Club
    {
        public int Id { get; set; }

        public Guid PublicId { get; set; } = Guid.NewGuid();

        [Required(ErrorMessage = "Club name is required.")]
        [StringLength(50, ErrorMessage = "Club name cannot exceed charcaters.")]
        public string Name { get; set; } = string.Empty;

        //[Required(ErrorMessage = "Sport is required.")]
        //public string Sport { get; set; } = string.Empty;

        [Required(ErrorMessage = "City is required.")]
        public string City { get; set; } = string.Empty;

        [Range(1900, 2026, ErrorMessage = "Enter a valid founded year.")]
        public int FoundedYear { get; set; }

        public ICollection<ClubSport> ClubSports { get; set; } = new List<ClubSport>();
    }
}
