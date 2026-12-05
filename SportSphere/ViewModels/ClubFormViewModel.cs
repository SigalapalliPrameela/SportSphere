using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

using Microsoft.AspNetCore.Mvc.ModelBinding;
namespace SportSphere.ViewModels
{
    public class ClubFormViewModel
    {
        [BindNever]
        public int Id { get; set; }

        // Public identifier used in Club URLs.
        public Guid PublicId { get; set; }

        [Required(ErrorMessage = "Club name is required.")]
        [StringLength(50, ErrorMessage = "Club name cannot exceed 50 characters.")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "City is required.")]
        public string City { get; set; } = string.Empty;

        [Range(1900, 2026, ErrorMessage = "Enter a valid founded year.")]
        public int FoundedYear { get; set; }

        // Stores the IDs of the sports selected by the user.
        public List<int> SelectedSportIds { get; set; } = new();

        // Supplies all available sports to the dropdown.
        public IEnumerable<SelectListItem> AvailableSports { get; set; }
            = new List<SelectListItem>();
    }
}

