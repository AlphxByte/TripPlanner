using System.ComponentModel.DataAnnotations;

namespace TripPlanner.ViewModels.Account
{
    public class AuthCredentialsViewModel
    {
        [EmailAddress]
        [Required]
        public string EmailAddress { get; set; } = string.Empty;

        [MinLength(8, ErrorMessage = "Password must have atleast 8 characters.")]
        [DataType(DataType.Password)]
        [Required]
        public string Password { get; set; } = string.Empty;
    }
}
