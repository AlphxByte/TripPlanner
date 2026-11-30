using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Text.RegularExpressions;
using TripPlanner.Models;
using TripPlanner.ViewModels;

namespace TripPlanner.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<User> _userManager;
        private readonly SignInManager<User> _signInManager;

        public AccountController(UserManager<User> userManager, SignInManager<User> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel registerViewModel)
        {
            if (!ModelState.IsValid)
            {
                return View(registerViewModel);
            }

            // Get the first part of the email before '@'
            string displayName = registerViewModel.EmailAddress.Split('@')[0];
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
                Email = registerViewModel.EmailAddress,
                UserName = userName,
                DisplayName = displayName
            };

            var result = await _userManager.CreateAsync(
                user,
                registerViewModel.Password
            );

            // Check for result
            if (result.Succeeded)
            {
                return RedirectToAction("Login");
            }
            else
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(error.Code, error.Description);
                }
            }

            return View(registerViewModel);
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel loginViewModel)
        {
            if (!ModelState.IsValid)
            {
                return View(loginViewModel);
            }

            // Find the user by the user
            User? user = await _userManager.FindByEmailAsync(loginViewModel.EmailAddress);

            if (user == null)
            {
                ModelState.AddModelError(
                    "Login attempt failed.", 
                    "Invalid email or password."
                );
                return View(loginViewModel);
            }

            // Log in the user
            var result = await _signInManager.PasswordSignInAsync(
                user,
                loginViewModel.Password,
                loginViewModel.RememberMe,
                lockoutOnFailure: true
            );

            if (result.Succeeded)
            {
                return RedirectToAction("Index", "Home");
            }
            else if (result.IsLockedOut)
            {
                ModelState.AddModelError("Account locked.", "Your account has been temporarily locked due too many failed attempts. Try logging in again later.");
            }
            else if (result.IsNotAllowed)
            {
                ModelState.AddModelError("Account not allowed to log in.", "Your account is not allowed to log in. Please confirm your email.");
            }
            else if (result.RequiresTwoFactor)
            {
                return Redirect("LoginWith2FA");
            }
            else
            {
                ModelState.AddModelError("Login attempt failed", "Invalid email or password.");
            }

            return View(loginViewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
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
