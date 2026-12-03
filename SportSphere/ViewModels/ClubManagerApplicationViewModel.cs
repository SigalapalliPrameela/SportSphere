
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using SportSphere.Models;

namespace SportSphere.ViewModels
{
    public class ClubManagerApplicationViewModel
    {
        [Required]
        public ClubApplicationType ApplicationType { get; set; }

        // Existing club application
        public int? ClubId { get; set; }

        public List<SelectListItem> AvailableClubs { get; set; } = new();

        // New club proposal
        [StringLength(50)]
        public string? ProposedClubName { get; set; }

        [StringLength(100)]
        public string? ProposedCity { get; set; }

        public int? ProposedFoundedYear { get; set; }

        // Sports selected for the proposed club
        public List<int> SelectedSportIds { get; set; } = new();

        public List<SelectListItem> AvailableSports { get; set; } = new();

        // Applicant information
        [Required(ErrorMessage = "Please enter your position or relationship with the club.")]
        [StringLength(100)]
        public string CurrentPositionInClub { get; set; } = string.Empty;

        // Optional explanation
        [StringLength(1000)]
        public string? ReasonForRequest { get; set; }
    }
}
