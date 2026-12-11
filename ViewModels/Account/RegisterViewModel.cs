using System.ComponentModel.DataAnnotations;

namespace TripPlanner.ViewModels.Account
{
    public class RegisterViewModel : IValidatableObject
    {
        public AuthCredentialsViewModel AuthCredentials { get; set; } = new AuthCredentialsViewModel();

        [MinLength(8, ErrorMessage = "Password must have atleast 8 characters.")]
        [DataType(DataType.Password)]
        [Required]
        public string ConfirmPassword { get; set; } = string.Empty;

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (AuthCredentials.Password != ConfirmPassword)
            {
                yield return new ValidationResult(
                    "Passwords must match.", 
                    new[] { nameof(ConfirmPassword) }
                );
            }
        }
    }
}
