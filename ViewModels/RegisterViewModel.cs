using System.ComponentModel.DataAnnotations;

namespace TripPlanner.ViewModels
{
    public class RegisterViewModel
    {
        [EmailAddress]
        [Required]
        public string EmailAddress { get; set; } = string.Empty;

        [MinLength(8, ErrorMessage = "Password must have atleast 8 characters.")]
        [DataType(DataType.Password)]
        [Required]
        public string Password { get; set; } = string.Empty;

        [MinLength(8, ErrorMessage = "Password must have atleast 8 characters.")]
        [Compare(nameof(Password), ErrorMessage = "Passwords must match.")]
        [DataType(DataType.Password)]
        [Required]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
