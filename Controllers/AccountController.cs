using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using System.Text;
using System.Text.RegularExpressions;
using TripPlanner.Models;
using TripPlanner.ViewModels.Account;

namespace TripPlanner.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<User> _userManager;
        private readonly SignInManager<User> _signInManager;

        public AccountController(
            UserManager<User> userManager, 
            SignInManager<User> signInManager
        )
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        /// <summary>
        /// The register form endpoint
        /// </summary>
        /// <returns> The register form </returns>
        [HttpGet]
        public IActionResult Register()
        {
            return View(new RegisterViewModel());
        }

        /// <summary>
        /// Register post endpoint for creating a user. 
        /// This function creates a user name based on the email provided. 
        /// Since multiple emails can have the same name the display name for 
        /// multiple users might be the same for unique identification of a user
        /// the user name is used. The user name is created from the displayed with a
        /// unique id to make sure the user name is unique per user
        /// For more documentation see docs/User.md
        /// </summary>
        /// 
        /// <param name="registerViewModel">
        /// The register data obtained from the register form. Used to create the
        /// user account.
        /// </param>
        /// 
        /// <returns>
        /// On success this function redirects the user to the ConfirmAccount action.
        /// On failure the register form is returned again with the model errors.
        /// </returns>
        [HttpPost]
        public async Task<IActionResult> Register(RegisterViewModel registerViewModel)
        {
            if (!ModelState.IsValid)
            {
                return View(registerViewModel);
            }

            if (await _userManager.FindByEmailAsync(registerViewModel.AuthCredentials.EmailAddress) != null)
            {
                ModelState.AddModelError(string.Empty, "Email address is already in use.");
                return View(registerViewModel);
            }

            string displayName = registerViewModel.AuthCredentials.EmailAddress.Split('@')[0];
            displayName = Regex.Replace(displayName, @"\d", ""); // Remove any digits
            displayName = Regex.Replace(displayName, @"[.-]", "_"); // Remove any separators
            string userName = displayName;

            // Get the first part of the email before '@' and remove any digits then split 
            // the string to get the display name with the format: "firstName lastName"

            // Capitalize the first later of each name
            string[] names = displayName.Split("_", StringSplitOptions.RemoveEmptyEntries)
                                        .Select(name => char.ToUpper(name[0]) + name.Substring(1))
                                        .ToArray();
            displayName = string.Join("_", names);

            // Create the user name
            int id = 1;
            while (await _userManager.FindByNameAsync(userName + id) != null)
            {
                id++;
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                userName = "user" + id;
                displayName = userName;
            }
            else
            {
                userName = displayName + id;
            }

            // Create user and add it to the database
            User user = new User
            {
                Email = registerViewModel.AuthCredentials.EmailAddress,
                UserName = userName,
                DisplayName = displayName
            };

            var userResult = await _userManager.CreateAsync(
                user,
                registerViewModel.AuthCredentials.Password
            );

            // Check the result
            if (userResult.Succeeded)
            {
                // Add the User role
                var roleResult = await _userManager.AddToRoleAsync(
                    user,
                    "User"
                );

                if (roleResult.Succeeded)
                {
                    TempData["Message"] = "Account created successfully! Click the button below to confirm your email.";
                    TempData["MessageType"] = "alert-success";

                    // Generate confirmation code and redirect to ConfirmAccount
                    var code = await _userManager.GenerateEmailConfirmationTokenAsync(user);
                    var encodedCode = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));

                    return RedirectToAction("ConfirmAccount", new
                    {
                        userId = user.Id,
                        code = encodedCode
                    });
                }
                else
                {
                    foreach (var error in roleResult.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                }
            }
            else
            {
                foreach (var error in userResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            return View(registerViewModel);
        }

        /// <summary>
        /// ConfirmAccount get endpoint. 
        /// This is the page where the user confirms their email.
        /// 
        /// For more documentation see docs/User.md
        /// </summary>
        /// 
        /// <param name="userId">
        /// Id of the user.
        /// </param>
        /// 
        /// <param name="code">
        /// Generated code for email confirmation. 
        /// </param>
        /// 
        /// <returns>
        /// The ConfirmAccountViewModel with the userId and code given.
        /// </returns>
        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> ConfirmAccount(string userId, string code)
        {
            // Validate userId and code
            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(code))
            {
                return NotFound();
            }

            if (TempData.ContainsKey("Message"))
            {
                ViewBag.Message = TempData["Message"];
                ViewBag.MessageType = TempData["MessageType"];
            }

            return View(new ConfirmAccountViewModel
            {
                UserId = userId,
                Code = code
            });
        }

        /// <summary>
        /// ConfirmAccount post endpoint. 
        /// Confirm the email user if the userId and confirmation code are correct. 
        /// 
        /// For more documentation see docs/User.md
        /// </summary>
        /// 
        /// <param name="confirmAccountViewModel">
        /// Confirmation data received from the ConfirmAccount get endpoint. 
        /// </param>
        /// 
        /// <returns>
        /// On success redirects the user to the account confirmed page.
        /// On failure an error is generated (either the userId was incorrect or the 
        /// core was incorrect). 
        /// </returns>
        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> ConfirmAccount(ConfirmAccountViewModel confirmAccountViewModel)
        {
            var decodedCode = Encoding.UTF8.GetString(
                WebEncoders.Base64UrlDecode(confirmAccountViewModel.Code));

            // Search for the user by the userId
            User? user = await _userManager.FindByIdAsync(confirmAccountViewModel.UserId);
            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Invalid confirmation link.");
                return View(confirmAccountViewModel);
            }

            // Confirm email
            var result = await _userManager.ConfirmEmailAsync
            (
                user,
                decodedCode
            );

            if (result.Succeeded)
                return RedirectToAction("AccountConfirmed");

            ModelState.AddModelError(string.Empty, "Your account could not be verified. The link may be invalid or expired.");
            return View(confirmAccountViewModel);
        }

        /// <summary>
        /// Account Confirmed page.
        /// 
        /// For more documentation see docs/User.md
        /// </summary>
        /// 
        /// <returns>
        /// This function returns the AccountConfirmed view.
        /// </returns>
        [AllowAnonymous]
        [HttpGet]
        public IActionResult AccountConfirmed()
        {
            TempData["Message"] = "Your account has been successfully confirmed! You can now log in.";
            TempData["MessageType"] = "alert-success";
            return View();
        }

        /// <summary>
        /// Login get endpoint.
        /// 
        /// For more documentation see docs/User.md
        /// </summary>
        /// 
        /// <returns>
        /// This function returns the Login form with an empty LoginViewModel.
        /// </returns>
        [HttpGet]
        public IActionResult Login()
        {
            if (TempData.ContainsKey("Message"))
            {
                ViewBag.Message = TempData["Message"];
                ViewBag.MessageType = TempData["MessageType"];
            }

            return View(new LoginViewModel());
        }

        /// <summary>
        /// Login post endpoint.
        /// Login the user with the email provided from the login view model.
        /// 
        /// </summary>
        /// 
        /// <param name="loginViewModel">
        /// Login form data 
        /// </param>
        /// 
        /// <returns>
        /// On success the user is redirected to the home page.
        /// On failure the user gets one of the following error message:
        /// 
        /// Account locked: The user tried too many times to log in and their account got 
        /// blocked (maximum log in attempts is 5).
        /// 
        /// Account not allowed: The user didn't verify their email to log in.
        /// 
        /// Account requires 2fa: 2FA is required to log in.
        /// </returns>
        [HttpPost]
        public async Task<IActionResult> Login(LoginViewModel loginViewModel)
        {
            if (!ModelState.IsValid)
            {
                return View(loginViewModel);
            }

            // Find the user by the email
            User? user = await _userManager.FindByEmailAsync(loginViewModel.AuthCredentials.EmailAddress);

            if (user == null)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Invalid email or password."
                );
                return View(loginViewModel);
            }

            // Log in the user
            var result = await _signInManager.PasswordSignInAsync(
                user,
                loginViewModel.AuthCredentials.Password,
                loginViewModel.RememberMe,
                lockoutOnFailure: true
            );

            if (result.Succeeded)
            {
                return RedirectToAction("Index", "Home");
            }
            else if (result.IsLockedOut)
            {
                ModelState.AddModelError(string.Empty, "Your account has been temporarily locked due too many failed attempts. Try logging in again later.");
            }
            else if (result.IsNotAllowed)
            {
                ModelState.AddModelError(string.Empty, "Your account is not allowed to log in. Please confirm your email.");
            }
            else if (result.RequiresTwoFactor)
            {
                return Redirect("LoginWith2FA");
            }
            else
            {
                ModelState.AddModelError(string.Empty, "Invalid email or password.");
            }

            return View(loginViewModel);
        }

        /// <summary>
        /// Logout endpoint.
        /// Log out the current logged in user.
        /// </summary>
        /// 
        /// <returns>
        /// Redirect the user to the home page.
        /// </returns>
        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();

            return RedirectToAction("Index", "Home");
        }

        /// <summary>
        /// Delete the user account currently logged in.
        /// </summary>
        /// 
        /// <returns>
        /// Home page view.
        /// </returns>
        [HttpPost]
        public async Task<IActionResult> DeleteAccount()
        {
            User? user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound();
            }

            await _signInManager.SignOutAsync();
            await _userManager.DeleteAsync(user);

            return RedirectToAction("Index", "Home");
        }

        // TODO: Implement Profile page
        [HttpGet]
        public IActionResult Profile()
        {
            return View();
        }
    }
}
