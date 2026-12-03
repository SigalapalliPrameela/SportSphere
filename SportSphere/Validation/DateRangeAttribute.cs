
using System.ComponentModel.DataAnnotations;

namespace SportSphere.Validation
{
    public class DateRangeAttribute : ValidationAttribute
    {
        protected override ValidationResult? IsValid(
            object? value,
            ValidationContext validationContext)
        {
            // Get StartDate from the model being validated
            var startDateProperty = validationContext.ObjectType
                .GetProperty("StartDate");

            if (startDateProperty == null)
            {
                throw new InvalidOperationException(
                    "The model must contain a StartDate property.");
            }

            var startDateValue = startDateProperty.GetValue(
                validationContext.ObjectInstance);

            if (startDateValue is not DateTime startDate ||
                value is not DateTime endDate)
            {
                return ValidationResult.Success;
            }

            // Rule 1: Start date cannot be in the past
            if (startDate.Date < DateTime.Today)
            {
                return new ValidationResult(
                    "Tournament start date cannot be earlier than today.",
                    new[] { "StartDate" }
                );
            }

            // Rule 2: End date cannot be earlier than start date
            if (endDate.Date < startDate.Date)
            {
                return new ValidationResult(
                    "End date cannot be earlier than start date."
                );
            }

            return ValidationResult.Success;
        }
    }
}
