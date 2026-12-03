
using System.ComponentModel.DataAnnotations;
namespace SportSphere.Models
{
    public class TeamPlayer
    {
        public int Id { get; set; }

        [Required]
        public int TeamId { get; set; }

        [Required]
        public int PlayerId { get; set; }

        public DateTime JoinedOn { get; set; } = DateTime.UtcNow;

        [CustomValidation(typeof(TeamPlayer), nameof(ValidateMembershipDates))]
        public DateTime? LeftOn { get; set; }


        // Navigation properties
        public Team Team { get; set; } = null!;

        public Player Player { get; set; } = null!;

       

        public static ValidationResult? ValidateMembershipDates(
            DateTime? leftOn,
            ValidationContext context)
        {
            var instance = (TeamPlayer)context.ObjectInstance;

            if (leftOn.HasValue && leftOn.Value < instance.JoinedOn)
            {
                return new ValidationResult(
                    "Leaving date cannot be earlier than joining date.");
            }

            return ValidationResult.Success;
        }
    }


    }
