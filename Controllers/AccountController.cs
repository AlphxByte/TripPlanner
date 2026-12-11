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

        [HttpGet]
        public IActionResult Register()
        {
            return View(new RegisterViewModel());
        }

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

            // Get the first part of the email before '@' and remove any digits
            string displayName = registerViewModel.AuthCredentials.EmailAddress.Split('@')[0];
            displayName = Regex.Replace(displayName, @"\d", "");
            string userName = displayName;

            // Find the next available id for the userName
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

            /*
            // Check the result
            if (userResult.Succeeded && roleResult.Succeeded)
            {
                TempData["Message"] = "Account created successfully! Click the button below to confirm your email.";
                TempData["MessageType"] = "alert-success";

                // Generate code and redirect to ConfirmAccount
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
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }
            */

            return View(registerViewModel);
        }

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

        [AllowAnonymous]
        [HttpGet]
        public IActionResult AccountConfirmed()
        {
            TempData["Message"] = "Your account has been successfully confirmed! You can now log in.";
            TempData["MessageType"] = "alert-success";
            return View();
        }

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

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();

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
