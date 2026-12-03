
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace SportSphere.ViewModels
{
    public class TeamPlayerFormViewModel
    {
        [Required(ErrorMessage = "Please select a player.")]
        public int PlayerId { get; set; }

        [Required(ErrorMessage = "Please select a team.")]
        public int TeamId { get; set; }

        [Required(ErrorMessage = "Joining date is required.")]
        [DataType(DataType.Date)]
        public DateTime JoinedOn { get; set; } = DateTime.Today;

        public IEnumerable<SelectListItem> AvailablePlayers { get; set; }
            = new List<SelectListItem>();

        public IEnumerable<SelectListItem> AvailableTeams { get; set; }
            = new List<SelectListItem>();
    }
}
