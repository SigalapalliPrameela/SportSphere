
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ModelBinding;
namespace SportSphere.ViewModels
{
    public class MatchFormViewModel : IValidatableObject
    {
        [BindNever]
        public int Id { get; set; }

        public Guid PublicId { get; set; }

        [Required(ErrorMessage = "Please select a tournament.")]
        public int? TournamentId { get; set; }

        [Required(ErrorMessage = "Please select Team A.")]
        public int? TeamAId { get; set; }

        [Required(ErrorMessage = "Please select Team B.")]
        public int? TeamBId { get; set; }

        [Required(ErrorMessage = "Match start date and time are required.")]
        [DataType(DataType.DateTime)]
        public DateTime? StartDateTime { get; set; }

        [Required(ErrorMessage = "Match end date and time are required.")]
        [DataType(DataType.DateTime)]
        public DateTime? EndDateTime { get; set; }

        [Required(ErrorMessage = "Venue is required.")]
        [StringLength(200, ErrorMessage = "Venue cannot exceed 200 characters.")]
        public string Venue { get; set; } = string.Empty;

        public IEnumerable<SelectListItem> AvailableTournaments
        { get; set; } = new List<SelectListItem>();



        public IEnumerable<SelectListItem> AvailableTeams
        { get; set; } = new List<SelectListItem>();

        public IEnumerable<SelectListItem> AvailableTeamB { get; set; }
    = new List<SelectListItem>();

        public IEnumerable<ValidationResult> Validate(
            ValidationContext validationContext)
        {
            if (StartDateTime.HasValue &&
                EndDateTime.HasValue &&
                EndDateTime.Value <= StartDateTime.Value)
            {
                yield return new ValidationResult(
                    "Match end date and time must be later than the start date and time.",
                    new[] { nameof(EndDateTime) });
            }

            if (TeamAId.HasValue &&
                TeamBId.HasValue &&
                TeamAId.Value == TeamBId.Value)
            {
                yield return new ValidationResult(
                    "Team A and Team B must be different.",
                    new[] { nameof(TeamBId) });
            }
        }
    }
}
