using System.ComponentModel.DataAnnotations;


namespace SportSphere.Models
{
    public class Sport
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Sport name is required")]
        [StringLength(50, ErrorMessage = "Sport name cannot exceed 50 characters")]
        public string Name { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string NormalizedName { get; set; } = string.Empty;

        [StringLength(200, ErrorMessage = "Description cannot exceed 200 characters")]
        public string? Description { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;  //indicates whther the sport is currently available or not

        public ICollection<ClubSport> ClubSports { get; set; } = new List<ClubSport>();

        // sport.ClubSports gives the clubs associated with sport
        // club.ClubSports gives the sports associated with club

    }
}
