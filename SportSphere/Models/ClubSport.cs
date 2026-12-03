using System.ComponentModel.DataAnnotations;


// Many to many relationship , One club ca provide many sports and One sport can be in many clubs

namespace SportSphere.Models
{
    public class ClubSport
    {
        public int ClubId { get; set; }
        public Club Club { get; set; } = null!; // Fix property name to 'Club' (was 'club')
        public int SportId { get; set; }
        public Sport Sport { get; set; } = null!;

        public ICollection<Team> Teams { get; set; }
    = new List<Team>();
    }
}
