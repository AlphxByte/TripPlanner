using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Linq.Expressions;
using TripPlanner.Data;
using TripPlanner.Models;
using TripPlanner.Models.Filters;
using TripPlanner.Models.Sorters;
using TripPlanner.ViewModels;
using static System.Net.WebRequestMethods;

namespace TripPlanner.Controllers
{
    public class ParticipantsController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<User> _userManager;
        private const int MEMBERS_PER_PAGE = 10;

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

            // Get the current logged in user.
            string userId = _userManager.GetUserId(User)!;
            User? user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return NotFound();
            }

            // Get the applied filters and sorting options.
            UserFilter filter = GetUserFilter();
            UserSorter sorter = GetUserSorter();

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

            // Get trip members
            List<TripMemberViewModel> members = await GetTripMembers(id, organizer!, filter, sorter);

            // Pagination settings
            int memberCount = members.Count;
            int lastPage = (int)Math.Ceiling((double)memberCount / MEMBERS_PER_PAGE);

            // Members information
            ViewBag.CurrentUser = _userManager.GetUserId(User);
            ViewBag.Organizer = organizer;
            ViewBag.MemberCount = memberCount;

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
            ViewBag.Members = members.Skip(offset)
                                     .Take(MEMBERS_PER_PAGE);
            ViewBag.LastPage = lastPage;
            ViewBag.CurrentPage = currentPage;

            // Construct the base url based on if any filters or sorting options are applied 
            ViewBag.BaseUrl = ConstructUrl(id, filter, sorter);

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
        public async Task<IActionResult> AddMember(int id, string? userName, int page = 1)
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

            // Adjust the current page
            int currentPage = Math.Max(1, page);

            // Search for the user with the username given.
            User? user = await _db.Users.FirstOrDefaultAsync(u => u.UserName == userName);
            if (user == null)
            {
                TempData["message"] = "The user with the user name " + userName + " doesn't exist.";
                TempData["messageType"] = "alert-danger";
                return RedirectToAction("ShowParticipants", new { id, page = currentPage });
            }
            string userId = await _userManager.GetUserIdAsync(user);

            // Check if the user is the organizer
            if (userId == trip.OrganizerId)
            {
                TempData["message"] = "You cannot add yourself.";
                TempData["messageType"] = "alert-danger";
                return RedirectToAction("ShowParticipants", new { id, page = currentPage });
            }

            // Chack if the user is already a member
            UserTrip? ut = await _db.UsersTrips.FirstOrDefaultAsync(
                ut => ut.UserId == userId && ut.TripId == id
            );
            if (ut != null)
            {
                TempData["message"] = "The user " + userName + " is already in the member list.";
                TempData["messageType"] = "alert-warning";
                return RedirectToAction("ShowParticipants", new { id, page = currentPage });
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

            // Get the organizer and the member list for the trip.
            User? organizer = await _db.Trips
                                .Where(t => t.Id == id)
                                .Select(t => t.Organizer)
                                .FirstOrDefaultAsync();

            // Get trip members
            List<TripMemberViewModel> members = await GetTripMembers(
                id, 
                organizer!, 
                new UserFilter(),
                new UserSorter()
            );
            // If the added user needs a new page redirect the organizer to the new last page
            if (members.Count % MEMBERS_PER_PAGE == 0)
            {
                currentPage++;
            }

            return RedirectToAction("ShowParticipants", new { id, page = currentPage });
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
        public async Task<IActionResult> RemoveMember(int id, string? userName, int page = 1)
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

            // Adjust the current page
            int currentPage = Math.Max(1, page);

            // Search for the user with the username given.
            User? user = await _db.Users.FirstOrDefaultAsync(u => u.UserName == userName);
            if (user == null)
            {
                TempData["message"] = "User with the user name " + userName + " doesn't exist.";
                TempData["messageType"] = "alert-danger";
                return RedirectToAction("ShowParticipants", new { id, page = currentPage });
            }
            string userId = await _userManager.GetUserIdAsync(user);

            // Check if the user is the organizer.
            if (userId == trip.OrganizerId)
            {
                TempData["message"] = "You cannot remove yourself.";
                TempData["messageType"] = "alert-danger";
                return RedirectToAction("ShowParticipants", new { id, page = currentPage });
            }

            // Check if the user is in the member list.
            UserTrip? userTrip = await _db.UsersTrips.FirstOrDefaultAsync(
                ut => ut.UserId == userId && ut.TripId == id
            );
            if (userTrip == null)
            {
                TempData["message"] = "User with the user name " + userName + " is not a member.";
                TempData["messageType"] = "alert-danger";
                return RedirectToAction("ShowParticipants", new { id, page = currentPage });
            }

            // Remove the user from the assigned activities
            List<UserActivity>? userActivities = await _db.UserActivities
                                                    .Where(ua => ua.UserId == userId) //&& ua.Activity.TripId == id)
                                                    .ToListAsync();// am adugat asta pt ca  mi se stergeau membri din alte activitati
            _db.UserActivities.RemoveRange(userActivities);

            // Remove the user from the member list.
            _db.UsersTrips.Remove(userTrip);
            await _db.SaveChangesAsync();

            TempData["message"] = "User removed!";
            TempData["messageType"] = "alert-success";

            // Get the organizer and the member list for the trip.
            User? organizer = await _db.Trips
                                .Where(t => t.Id == id)
                                .Select(t => t.Organizer)
                                .FirstOrDefaultAsync();

            // Get trip members
            List<TripMemberViewModel> members = await GetTripMembers(
                id, 
                organizer!, 
                new UserFilter(),
                new UserSorter()
            );
            // If the removed user was on the last page alone redirect the organizer to the previous page
            if (members.Count % MEMBERS_PER_PAGE == MEMBERS_PER_PAGE - 1)
            {
                currentPage--;
            }

            return RedirectToAction("ShowParticipants", new { id, page = currentPage });
        }

        [NonAction]
        private async Task<List<TripMemberViewModel>> GetTripMembers(
            int tripId, 
            User organizer,
            UserFilter filter,
            UserSorter sorter
        )
        {
            var members = _db.Users
                            .Join(
                                _db.UsersTrips,
                                u => u.Id,
                                ut => ut.UserId,
                                (u, ut) => new
                                {
                                    User = u,
                                    IsBlocked = u.IsBlocked,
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
                                    IsBlocked = ut.User.IsBlocked,
                                    TripId = ut.TripId,
                                    JoinedAt = ut.JoinedAt
                                }
                            )
                            .Where(x => x.TripId == tripId)
                            .Select(x => new TripMemberViewModel
                            {
                                User = x.User,
                                IsBlocked = x.User.IsBlocked,
                                JoinedAt = x.JoinedAt
                            });

            // Apply filters
            ViewBag.AppliedFilters = false;
            if (filter.Name != null)
            {
                members = members.Where(m => m.User.DisplayName == filter.Name);
                ViewBag.AppliedFilters = true;
            }
            if (filter.EmailDomain != null)
            {
                members = members.Where(m => m.User.Email!.Contains("@" + filter.EmailDomain));
                ViewBag.AppliedFilters = true;
            }
            if (filter.StartDate != null)
            {
                members = members.Where(m => m.JoinedAt.Date >= filter.StartDate.Value.Date);
                ViewBag.AppliedFilters = true;
            }
            if (filter.EndDate != null)
            {
                members = members.Where(m => m.JoinedAt.Date <= filter.EndDate.Value.Date);
                ViewBag.AppliedFilters = true;
            }
            if (filter.IsBlocked != null)
            {
                members = members.Where(m => m.IsBlocked == filter.IsBlocked.Value);
                ViewBag.AppliedFilters = true;
            }

            // Construct sorting options
            List<(Expression<Func<TripMemberViewModel, object>>, bool)> sortConditions = new();

            if (sorter.Name.Item1)
            {
                sortConditions.Add((m => m.User.DisplayName, sorter.Name.Item2 ? true : false));
            }
            if (sorter.UserName.Item1)
            {
                sortConditions.Add((m => m.User.UserName!, sorter.Name.Item2 ? true : false));
            }
            if (sorter.Email.Item1)
            {
                sortConditions.Add((m => m.User.Email!, sorter.Name.Item2 ? true : false));
            }
            if (sorter.JoinedAt.Item1)
            {
                sortConditions.Add((m => m.JoinedAt, sorter.Name.Item2 ? true : false));
            }

            ViewBag.AppliedSorting = sortConditions.Count > 0;

            // Apply sorting
            IOrderedQueryable<TripMemberViewModel>? orderedMembers = null;
            foreach (var sortCond in sortConditions)
            {
                if (orderedMembers == null)
                {
                    orderedMembers = sortCond.Item2 
                        ? members.OrderBy(sortCond.Item1) 
                        : members.OrderByDescending(sortCond.Item1);
                }
                else
                {
                    orderedMembers = sortCond.Item2
                        ? orderedMembers.ThenBy(sortCond.Item1)
                        : orderedMembers.ThenByDescending(sortCond.Item1);
                }
            }

            if (orderedMembers != null)
            {
                members = orderedMembers;
            }

            return await members.ToListAsync();
        }

        [NonAction] 
        private UserFilter GetUserFilter()
        {
            // Parse filter variable values from the http request.
            string? name = HttpContext.Request.Query["filterByname"];
            if (name.IsNullOrEmpty())
            {
                name = null;
            }

            string? emailDomain = HttpContext.Request.Query["filterByEmailDomain"];
            if (emailDomain.IsNullOrEmpty())
            {
                emailDomain = null;
            }

            DateTime? startDate = null;
            if (DateTime.TryParse(HttpContext.Request.Query["filterByStartDate"], out DateTime parsedStartDate))
            {
                startDate = parsedStartDate;
            }

            DateTime? endDate = null;
            if (DateTime.TryParse(HttpContext.Request.Query["filterByEndDate"], out DateTime parsedEndDate))
            {
                endDate = parsedEndDate;
            }

            bool? isBlocked = null;
            if (bool.TryParse(HttpContext.Request.Query["filterByIsBlocked"], out bool parsedIsBlocked))
            {
                isBlocked = parsedIsBlocked;
            }

            // Construct the filter from the parsed variables.
            return new UserFilter
            {
                Name = name,
                EmailDomain = emailDomain,
                StartDate = startDate,
                EndDate = endDate,
                IsBlocked = isBlocked
            };
        }

        [NonAction]
        private UserSorter GetUserSorter()
        {
            // Parse sort variable values from the http request.
            string? sortByName = HttpContext.Request.Query["sortByName"];
            (bool, bool) name = 
            (
                !string.IsNullOrWhiteSpace(sortByName) ? true : false,
                sortByName == "ascending" ? true : false
            );

            string? sortByUserName = HttpContext.Request.Query["sortByUserName"];
            (bool, bool) userName =
            (
                !string.IsNullOrWhiteSpace(sortByUserName) ? true : false,
                sortByUserName == "ascending" ? true : false
            );

            string? sortByEmail = HttpContext.Request.Query["sortByEmail"];
            (bool, bool) email = 
            (
                !string.IsNullOrWhiteSpace(sortByEmail) ? true : false,
                sortByEmail == "ascending" ? true : false
            );

            string? sortByJoinedAt = HttpContext.Request.Query["sortByJoinedOn"];
            (bool, bool) joinedAt =
            (
                !string.IsNullOrWhiteSpace(sortByJoinedAt) ? true : false,
                sortByJoinedAt == "ascending" ? true : false
            );

            // Construct the sorter from the parsed variables.
            return new UserSorter
            {
                Name = name,
                UserName = userName,
                Email = email,
                JoinedAt = joinedAt
            };
        }

        [NonAction]
        private string ConstructUrl(int tripId, UserFilter filter, UserSorter sorter)
        {
            string baseUrl = $"/Participants/ShowParticipants/{tripId}";
            var queryParams = new Dictionary<string, string>();

            // Add filter variables
            if (filter.Name != null)
            {
                queryParams.Add("filterByName", filter.Name);
            }
            if (filter.EmailDomain != null)
            {
                queryParams.Add("filterByEmailDomain", filter.EmailDomain);
            }
            if (filter.StartDate != null)
            {
                queryParams.Add("filterByStartDate", filter.StartDate.Value.Date.ToString("MM-dd-yyyy"));
            }
            if (filter.EndDate != null)
            {
                queryParams.Add("filterByEndDate", filter.EndDate.Value.Date.ToString("MM-dd-yyyy"));
            }
            if (filter.IsBlocked != null)
            {
                queryParams.Add("filterByIsBlocked", filter.IsBlocked.Value.ToString());
            }

            // Add sorting variables
            if (sorter.Name.Item1)
            {
                queryParams.Add("sortByName", sorter.Name.Item2 ? "ascending" : "descending");
            }
            if (sorter.UserName.Item1)
            {
                queryParams.Add("sortByUserName", sorter.UserName.Item2 ? "ascending" : "descending");
            }
            if (sorter.Email.Item1)
            {
                queryParams.Add("sortByEmail", sorter.Email.Item2 ? "ascending" : "descending");
            }
            if (sorter.JoinedAt.Item1)
            {
                queryParams.Add("sortByJoinedOn", sorter.JoinedAt.Item2 ? "ascending" : "descending");
            }

            queryParams.Add("page", "");
            return QueryHelpers.AddQueryString(baseUrl, queryParams!);
        }
    }
}
