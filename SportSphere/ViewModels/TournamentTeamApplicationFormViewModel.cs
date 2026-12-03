using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace SportSphere.ViewModels
{
    public class TournamentTeamApplicationFormViewModel
    {
        public int TournamentId { get; set; }

        public string TournamentName { get; set; } = string.Empty;

        public string SportName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select a team.")]
        public int? SelectedTeamId { get; set; }

        public List<SelectListItem> EligibleTeams { get; set; } = new();
    }
}