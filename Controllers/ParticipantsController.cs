using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TripPlanner.Data;
using TripPlanner.Models;

namespace TripPlanner.Controllers
{
    public class ParticipantsController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<User> _userManager;

        public ParticipantsController(
            ApplicationDbContext dbContext,
            UserManager<User> userManager
    
        )
        {
            _db = dbContext;
            _userManager = userManager;
        }

        /// <summary>
        /// Displays the participants for a trip.
        /// </summary>
        /// <param name="id">
        /// The identifier of the trip.
        /// </param>
        /// <returns>
        /// On success the view with the list of participants if the current logged in
        /// user is a member and if the current user is the organizer a control pannel for
        /// managing the user for the trip.
        /// On failure it returns NotFound for a invalid url request or access denied
        /// for users not part of the trip.
        /// </returns>
        [HttpGet]
        [Authorize(Roles = "Admin,User")]
        public async Task<IActionResult> ShowParticipants(int id)
        {
            if (TempData.ContainsKey("message"))
            {
                ViewBag.Message = TempData["message"];
                ViewBag.MessageType = TempData["messageType"];
            }

            // Search for the trip with the id given.
            Trip? trip = await _db.Trips.FindAsync(id);
            if (trip == null)
            {
                return NotFound();
            }

            // Get the current logged in user
            string userId = _userManager.GetUserId(User)!;
            User? user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return NotFound();
            }

            // Check for permission to view the participants list.
            bool isOrganizer = _userManager.GetUserId(User) == trip.OrganizerId;

            // Check if the user is a member of this trip.
            UserTrip? userTrip = await _db.UsersTrips
                .Include(ut => ut.User)
                .FirstOrDefaultAsync(ut => ut.UserId == user.Id && ut.TripId == trip.Id);

            bool isTripMember = userTrip != null;
            bool isAdmin = User.IsInRole("Admin");

            if (!isOrganizer && !isTripMember && !isAdmin)
            {
                TempData["message"] = "You don't have the rights to see the participants for this trip.";
                TempData["messageType"] = "alert-danger";
                return RedirectToAction("Show", "Trips", new { id });
            }

            // Get the organizer and the member list for the trip.
            User? organizer = await _db.Trips
                                .Where(t => t.Id == id)
                                .Select(t => t.Organizer)
                                .FirstOrDefaultAsync();

            var members = await _db.Users
                            .Join(
                                _db.UsersTrips,
                                u => u.Id,
                                ut => ut.UserId,
                                (u, ut) => new
                                {
                                    User = u,
                                    TripId = ut.TripId,
                                    JoinedAt = ut.JoinedAt
                                }
                            )
                            .Join(
                                _db.Trips,
                                ut => ut.TripId,
                                t => t.Id,
                                (ut, t) => new
                                { 
                                    User = ut.User,
                                    TripId = ut.TripId,
                                    JoinedAt = ut.JoinedAt
                                }
                            )
                            .Where(x => x.TripId == id && x.User != organizer)
                            .OrderBy(x => x.JoinedAt)
                            .Select(x => new
                            {
                                User = x.User,
                                JoinedAt = x.JoinedAt
                            })
                            .ToListAsync();   

            ViewBag.CurrentUser = _userManager.GetUserId(User);
            ViewBag.Organizer = organizer;
            int memberCount = members.Count + 1;
            ViewBag.MemberCount = memberCount;

            // Pagination settings
            const int MEMBERS_PER_PAGE = 10;
            int lastPage = (int)Math.Ceiling((double)memberCount / MEMBERS_PER_PAGE);

            // Adjust the current page value.
            int currentPage;
            if (!int.TryParse(HttpContext.Request.Query["page"], out currentPage) || currentPage < 1)
            {
                currentPage = 1;
            }

            if (lastPage > 0 && currentPage > lastPage)
            {
                currentPage = lastPage;
            }

            int offset = (currentPage - 1) * MEMBERS_PER_PAGE;

            // Add the organizer to be the first in the members list.
            members.Insert(0, new
            {
                User = organizer!,
                JoinedAt = trip.CreatedAt
            });
            ViewBag.Members = members.Skip(offset)
                                     .Take(MEMBERS_PER_PAGE);
            ViewBag.LastPage = lastPage;
            ViewBag.CurrentPage = currentPage;
            ViewBag.BaseUrl = "/Participants/ShowParticipants/" + id + "/?page";

            return View(trip);
        }

        /// <summary>
        /// Add member endpoint.
        /// Adds a user as a member in a trip. 
        /// </summary>
        /// <param name="id"> Trip id </param>
        /// <param name="userName"> Username of the user </param>
        /// <returns>
        /// On success the updated member list with a success message.
        /// On failure it returns on of the following:
        /// NotFound: for a invalid trip id
        /// Forbid: the user is not a member of this trip and it 
        /// Redirection to the ShowParticipants endpoint with an error message.
        /// </returns>
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> AddMember(int id, string? userName)
        {
            // Get the trip with the id given.
            Trip? trip = await _db.Trips.FirstOrDefaultAsync(t => t.Id == id);
            if (trip == null)
            {
                return NotFound();
            }

            // Check if the user is the organizer.
            string currentUserId = _userManager.GetUserId(User)!;
            bool isOrganizer = trip.OrganizerId == currentUserId;
            if (!isOrganizer)
            {
                return Forbid();
            }

            // Search for the user with the username given.
            User? user = await _db.Users.FirstOrDefaultAsync(u => u.UserName == userName);
            if (user == null)
            {
                TempData["message"] = "The user with the user name " + userName + " doesn't exist.";
                TempData["messageType"] = "alert-danger";
                return RedirectToAction("ShowParticipants", new { id });
            }
            string userId = await _userManager.GetUserIdAsync(user);

            // Check if the user is the organizer
            if (userId == trip.OrganizerId)
            {
                TempData["message"] = "You cannot add yourself.";
                TempData["messageType"] = "alert-danger";
                return RedirectToAction("ShowParticipants", new { id });
            }

            // Chack if the user is already a member
            UserTrip? ut = await _db.UsersTrips.FirstOrDefaultAsync(
                ut => ut.UserId == userId && ut.TripId == id
            );
            if (ut != null)
            {
                TempData["message"] = "The user " + userName + " is already in the member list.";
                TempData["messageType"] = "alert-warning";
                return RedirectToAction("ShowParticipants", new { id });
            }

            // Add the user to the member list.
            await _db.UsersTrips.AddAsync(new UserTrip
            {
                UserId = user.Id,
                TripId = id,
                JoinedAt = DateTime.Now
            });
            await _db.SaveChangesAsync();

            TempData["message"] = "User added!";
            TempData["messageType"] = "alert-success";

            return RedirectToAction("ShowParticipants", new { id });
        }

        /// <summary>
        /// Remove member endpoint.
        /// Removes a user from a trip. 
        /// </summary>
        /// <param name="id"> Trip id </param>
        /// <param name="userName"> Username of the user </param>
        /// <returns>
        /// On success the updated member list with a success message.
        /// On failure it returns on of the following:
        /// NotFound: for a invalid trip id
        /// Forbid: the user is not a member of this trip and it 
        /// Redirection to the ShowParticipants endpoint with an error message.
        /// </returns>
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> RemoveMember(int id, string? userName)
        {
            // Get the trip with the id given.
            Trip? trip = await _db.Trips.FirstOrDefaultAsync(t => t.Id == id);
            if (trip == null)
            {
                return NotFound();
            }

            // Check if the user is the organizer.
            string currentUserId = _userManager.GetUserId(User)!;
            bool isOrganizer = trip.OrganizerId == currentUserId;
            if (!isOrganizer)
            {
                return Forbid();
            }

            // Search for the user with the username given.
            User? user = await _db.Users.FirstOrDefaultAsync(u => u.UserName == userName);
            if (user == null)
            {
                TempData["message"] = "User with the user name " + userName + " doesn't exist.";
                TempData["messageType"] = "alert-danger";
                return RedirectToAction("ShowParticipants", new { id });
            }
            string userId = await _userManager.GetUserIdAsync(user);

            // Check if the user is the organizer.
            if (userId == trip.OrganizerId)
            {
                TempData["message"] = "You cannot remove yourself.";
                TempData["messageType"] = "alert-danger";
                return RedirectToAction("ShowParticipants", new { id });
            }

            // Check if the user is in the member list.
            UserTrip? userTrip = await _db.UsersTrips.FirstOrDefaultAsync(
                ut => ut.UserId == userId && ut.TripId == id
            );
            if (userTrip == null)
            {
                TempData["message"] = "User with the user name " + userName + " is not a member.";
                TempData["messageType"] = "alert-danger";
                return RedirectToAction("ShowParticipants", new { id });
            }

            // Remove the user from the assigned activities
            List<UserActivity>? userActivities = await _db.UserActivities
                                                    .Where(ua => ua.UserId == userId)
                                                    .ToListAsync();
            _db.UserActivities.RemoveRange(userActivities);

            // Remove the user from the member list.
            _db.UsersTrips.Remove(userTrip);
            await _db.SaveChangesAsync();

            TempData["message"] = "User removed!";
            TempData["messageType"] = "alert-success";

            return RedirectToAction("ShowParticipants", new { id });
        }
    }
}
