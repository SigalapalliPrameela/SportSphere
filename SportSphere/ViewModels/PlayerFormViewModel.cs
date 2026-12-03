
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using SportSphere.Models;

namespace SportSphere.ViewModels
{
    public class PlayerFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Player name is required.")]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Date of birth is required.")]
        [DataType(DataType.Date)]
        public DateTime? DateOfBirth { get; set; }

        [Range(1, 2, ErrorMessage = "Please select a valid gender.")]
        public GenderCategory GenderCategory { get; set; }
            = GenderCategory.Unspecified;

        [Required(ErrorMessage = "Please select a sport.")]
        public int SportId { get; set; }

        [Required(ErrorMessage = "City is required.")]
        [StringLength(100)]
        public string City { get; set; } = string.Empty;

        public IEnumerable<SelectListItem> AvailableSports { get; set; }
            = new List<SelectListItem>();

        public IEnumerable<SelectListItem> AvailableGenderCategories { get; set; }
            = new List<SelectListItem>();
    }
}
