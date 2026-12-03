using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;


namespace SportSphere.ViewModels
{
    public class TournamentTeamFormViewModel
    {
        [Required]
        public int TournamentId { get; set; }

        [Required]
        public int TeamId { get; set; }

        public IEnumerable<SelectListItem> AvailableTournaments { get; set; } = new List<SelectListItem>();

        public IEnumerable<SelectListItem> AvailableTeams { get; set; } = new List<SelectListItem>();


    }
}
