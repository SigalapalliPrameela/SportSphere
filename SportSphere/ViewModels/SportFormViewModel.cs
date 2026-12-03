using System.ComponentModel.DataAnnotations;

namespace SportSphere.ViewModels
{
    public class SportFormViewModel
    {
        [Required(ErrorMessage = "Sport name is required")]
        [StringLength(50, ErrorMessage = "Sport name cannot exceed 50 characters")]
        public string Name { get; set; } = string.Empty;

        [StringLength(200, ErrorMessage = "Description cannot exceed 200 characters")]
        public string? Description { get; set; }
    }
}