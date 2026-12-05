
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using SportSphere.Models;
using SportSphere.Validation;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace SportSphere.ViewModels
{
    public class TournamentFormViewModel
    {
        [BindNever]
        public int Id { get; set; }

        public Guid PublicId { get; set; }

        [Required(ErrorMessage = "Tournament name is required.")]
        [StringLength(100, ErrorMessage = "Tournament name cannot exceed 100 characters.")]
        public string Name { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "Please select a sport.")]
        public int SportId { get; set; }

        [Required(ErrorMessage = "Location is required.")]
        public string Location { get; set; } = string.Empty;

        [DataType(DataType.Date)]
        public DateTime StartDate { get; set; }

        [DataType(DataType.Date)]
        [DateRange]
        public DateTime EndDate { get; set; }

        [DataType(DataType.Date)]
        [Required(ErrorMessage = "Registration deadline is required.")]
        public DateTime RegistrationDeadline { get; set; }

        [Range(1, 2, ErrorMessage = "Please select a valid gender category.")]
        public GenderCategory GenderCategory { get; set; }
            = GenderCategory.Unspecified;

        [Range(1, 3, ErrorMessage = "Please select a valid age category.")]
        public AgeCategory AgeCategory { get; set; }
            = AgeCategory.Unspecified;

        [Required(ErrorMessage = "Eligibility date is required.")]
        [DataType(DataType.Date)]
        public DateTime? EligibilityDate { get; set; }

        [Range(1, 100, ErrorMessage = "Minimum squad size must be between 1 and 100.")]
        public int MinPlayers { get; set; } = 11;

        [Range(1, 100, ErrorMessage = "Maximum squad size must be between 1 and 100.")]
        public int MaxPlayers { get; set; } = 25;

        public IEnumerable<SelectListItem> AvailableSports { get; set; }
            = new List<SelectListItem>();

        public IEnumerable<SelectListItem> AvailableGenderCategories { get; set; }
            = new List<SelectListItem>();

        public IEnumerable<SelectListItem> AvailableAgeCategories { get; set; }
            = new List<SelectListItem>();
    }
}
