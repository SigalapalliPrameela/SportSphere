
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using SportSphere.Models;

namespace SportSphere.ViewModels
{
    public class TeamFormViewModel
    {
        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select a club and sport.")]
        public string SelectedClubSport { get; set; } = string.Empty;

        [Range(1, 2, ErrorMessage = "Please select a valid gender category.")]
        public GenderCategory GenderCategory { get; set; }
            = GenderCategory.Unspecified;

        [Range(1, 3, ErrorMessage = "Please select a valid age category.")]
        public AgeCategory AgeCategory { get; set; }
            = AgeCategory.Unspecified;

        public IEnumerable<SelectListItem> AvailableClubSports { get; set; }
            = new List<SelectListItem>();

        public IEnumerable<SelectListItem> AvailableGenderCategories { get; set; }
            = new List<SelectListItem>();

        public IEnumerable<SelectListItem> AvailableAgeCategories { get; set; }
            = new List<SelectListItem>();
    }
}
