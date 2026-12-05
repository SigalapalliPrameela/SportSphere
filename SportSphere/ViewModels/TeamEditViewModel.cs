
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using SportSphere.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace SportSphere.ViewModels
{
    public class TeamEditViewModel
    {
        [BindNever]
        public int Id { get; set; }

        public Guid PublicId { get; set; }

        [Required(ErrorMessage = "Team name is required.")]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Range(1, 2, ErrorMessage = "Please select a valid gender category.")]
        public GenderCategory GenderCategory { get; set; }
            = GenderCategory.Unspecified;

        [Range(1, 3, ErrorMessage = "Please select a valid age category.")]
        public AgeCategory AgeCategory { get; set; }
            = AgeCategory.Unspecified;

        public IEnumerable<SelectListItem> AvailableGenderCategories { get; set; }
            = new List<SelectListItem>();

        public IEnumerable<SelectListItem> AvailableAgeCategories { get; set; }
            = new List<SelectListItem>();
    }
}
