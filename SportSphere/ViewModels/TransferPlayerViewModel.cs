
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ModelBinding;

using System.ComponentModel.DataAnnotations;

namespace SportSphere.ViewModels
{
    public class TransferPlayerViewModel
    {
        [BindNever]
        public int PlayerId { get; set; }

        [BindNever]
        public Guid PlayerPublicId { get; set; }
        public string PlayerName { get; set; } = string.Empty;

        public string CurrentTeamName { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "Please select a destination team.")]
        public int NewTeamId { get; set; }

        [Required(ErrorMessage = "Joining date is required.")]
        [DataType(DataType.Date)]
        public DateTime JoinedOn { get; set; } = DateTime.Today;

        public IEnumerable<SelectListItem> AvailableTeams { get; set; }
            = new List<SelectListItem>();
    }
}
