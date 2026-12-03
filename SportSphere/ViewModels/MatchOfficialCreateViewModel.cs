
using System.ComponentModel.DataAnnotations;

namespace SportSphere.ViewModels
{
    public class MatchOfficialCreateViewModel
    {
        [Required(ErrorMessage = "Email address is required.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [StringLength(256)]
        public string Email { get; set; } = string.Empty;
    }
}
