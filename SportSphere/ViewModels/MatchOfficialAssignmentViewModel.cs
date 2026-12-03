
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace SportSphere.ViewModels
{
    public class MatchOfficialAssignmentViewModel
    {
        [Required]
        public int MatchId { get; set; }

        [Required(ErrorMessage = "Please select a MatchOfficial.")]
        public string OfficialUserId { get; set; } = string.Empty;

        // Information displayed to the Admin
        public string MatchDetails { get; set; } = string.Empty;

        // Activated MatchOfficial accounts available for assignment
        public IEnumerable<SelectListItem> AvailableOfficials { get; set; }
            = new List<SelectListItem>();
    }
}
