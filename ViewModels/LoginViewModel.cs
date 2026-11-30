using System.ComponentModel.DataAnnotations;

namespace TripPlanner.ViewModels
{
    public class LoginViewModel
    {
        [EmailAddress]
        [Required]
        public string EmailAddress { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Required]
        public string Password { get; set; } = string.Empty;

        public bool RememberMe { get; set; } = false;
    }
}
