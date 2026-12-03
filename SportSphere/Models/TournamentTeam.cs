
using System.ComponentModel.DataAnnotations;

namespace SportSphere.Models
{
    public class TournamentTeam
    {
        public int Id { get; set; }


        [Required]
        public int ClubId { get; set; }

        [Required]
        public int TournamentId { get; set; }

        [Required]
        public int TeamId { get; set; }

        public DateTime RegisteredOn { get; set; }
            = DateTime.UtcNow;

        public Tournament Tournament { get; set; } = null!;


        public Team Team { get; set; } = null!;
    }
}
