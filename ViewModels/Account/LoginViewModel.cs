namespace TripPlanner.ViewModels.Account
{
    public class LoginViewModel
    {
        public AuthCredentialsViewModel AuthCredentials { get; set; } = new AuthCredentialsViewModel();

        public bool RememberMe { get; set; } = false;
    }
}
