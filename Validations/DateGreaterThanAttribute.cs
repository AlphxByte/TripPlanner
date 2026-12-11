using System.ComponentModel.DataAnnotations;

namespace TripPlanner.Validations
{
    /// <summary>
    /// Validates that a DateTime property is greater than or equal to another comparison DateTime property.
    /// </summary>
    public class DateGreaterThanAttribute : ValidationAttribute
    {
        private readonly string _comparisonProperty;

        public DateGreaterThanAttribute(string comparisonProperty)
        {
            _comparisonProperty = comparisonProperty;
        }

        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            // Take the end date value
            var currentValue = value as DateTime?;

            // Take the comparison property from the same object
            var property = validationContext.ObjectType.GetProperty(_comparisonProperty);

            if (property == null)
            {
                return new ValidationResult($"Property {_comparisonProperty} not found.");
            }

            var comparisonValue = property.GetValue(validationContext.ObjectInstance) as DateTime?;

            // If both are not null and end date is before start date
            if (currentValue.HasValue && comparisonValue.HasValue && currentValue.Value < comparisonValue.Value)
            {
                return new ValidationResult(
                    ErrorMessage ?? "End date must be after start date.",
                    new[] { validationContext.MemberName ?? string.Empty }
                );
            }

            return ValidationResult.Success;
        }
    }
}