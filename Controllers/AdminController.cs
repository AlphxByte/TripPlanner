using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TripPlanner.Data;
using TripPlanner.Models;

namespace TripPlanner.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<User> _userManager;

        public AdminController(
            ApplicationDbContext db,
            UserManager<User> userManager
        )
        {
            _db = db;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> Users()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> DeleteUser()
        {
            return RedirectToAction("Users");
        }

        [HttpPost]
        public async Task<IActionResult> BlockUser()
        {
            return RedirectToAction("Users");
        }

        [HttpPost]
        public async Task<IActionResult> ChangeUserRole()
        {
            return RedirectToAction("Users");
        }

        [HttpGet]
        public async Task<IActionResult> Trips()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ShowTrip(int id)
        {
            return RedirectToAction("Show", "Trips", new { id });
        }

        [HttpGet]
        public async Task<IActionResult> Comments()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> DeleteComment()
        {
            return RedirectToAction("Comments");
        }

        [HttpGet]
        public async Task<IActionResult> Statistics()
        {
            return View();
        }
    }
}
