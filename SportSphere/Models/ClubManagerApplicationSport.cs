
namespace SportSphere.Models
{
    public class ClubManagerApplicationSport
    {
        public int ClubManagerApplicationId { get; set; }

        public ClubManagerApplication ClubManagerApplication { get; set; } = null!;

        public int SportId { get; set; }

        public Sport Sport { get; set; } = null!;
    }
}
