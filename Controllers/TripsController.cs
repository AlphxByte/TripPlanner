using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using TripPlanner.Data;
using TripPlanner.Models;
using TripPlanner.Services;

namespace TripPlanner.Controllers
{

    public class TripsController : Controller
    {
        // Only logged in users can acces this controller's actions
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            if(User.Identity == null || !User.Identity.IsAuthenticated)
            {
                context.Result = RedirectToAction("Login", "Account");
                return;
            }

            base.OnActionExecuting(context);
        }

        private readonly ApplicationDbContext _db;
        private readonly UserManager<User> _userManager;

        private readonly IFileService _fileService;

        public TripsController(ApplicationDbContext context, UserManager<User> userManager, IFileService fileService)
        {
            _db = context;
            _userManager = userManager;
            _fileService = fileService;

        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var trips = _db.Trips
                                 .Include(t => t.Organizer)
                                 .Include(t => t.UsersTrips)
                                 .OrderBy(t => t.StartDate);

            ViewBag.Trips = trips;

            if (TempData.ContainsKey("message"))
            {
                ViewBag.Message = TempData["message"];
                ViewBag.Alert = TempData["messageType"];
            }

            var search = HttpContext.Request.Query["search"].ToString().Trim();

            if (search != "")
            {
                List<int> tripIds = await _db.Trips
                                             .Where(t => t.Title.Contains(search)
                                                       || t.Description.Contains(search))
                                             .Select(t => t.Id)
                                             .ToListAsync();

                trips = _db.Trips.Where(t => tripIds.Contains(t.Id))
                                  .Include(t => t.Organizer)
                                  .Include(t => t.UsersTrips)
                                  .OrderBy(t => t.StartDate)
                                  .ThenBy(t => t.Id);
            }

            ViewBag.SearchString = search;

            int _perPage = 4;

            int totalItems = await trips.CountAsync();

            int lastPage = (int)Math.Ceiling((double)totalItems / _perPage);

            if (!int.TryParse(HttpContext.Request.Query["page"], out int currentPage) || currentPage < 1)
            {
                currentPage = 1;
            }

            if (lastPage > 0 && currentPage > lastPage)
            {
                currentPage = lastPage;
            }

            var offset = (currentPage - 1) * _perPage;

            var paginatedTrips = await trips.Skip(offset)
                                              .Take(_perPage)
                                              .ToListAsync();

            ViewBag.lastPage = lastPage;
            ViewBag.CurrentPage = currentPage;

            ViewBag.Trips = paginatedTrips;

            if (search != "")
            {
                ViewBag.PaginationBaseUrl = "/Trips/Index/?search="
                                            + Uri.EscapeDataString(search) + "&page";
            }
            else
            {
                ViewBag.PaginationBaseUrl = "/Trips/Index/?page";
            }


            return View();
        }

        [HttpGet]
        public async Task<IActionResult> Show(int? id)
        {
            Trip? trip = await _db.Trips
                                  .Include (t => t. Activities)
                                  .Include(t => t.Organizer)
                                  .Include(t => t.UsersTrips)
                                  .Include(t => t.TripsItems)
                                    .ThenInclude(ti => ti.Item)
                                  .Include(t => t.TripsItems)
                                    .ThenInclude(ti => ti.UserReady)
                                  .Where(t => t.Id == id)
                                  .FirstOrDefaultAsync();

            if (trip == null)
            {
                return NotFound();
            }
            /// Trebuie sa nu poata vedea detalile din calatorie, dar sa stie ca exista o calatorie
            if (!IsTripOrganizer(trip) && !User.IsInRole("Admin") && !await IsTripMember(trip))
            {
                TempData["message"] = "You haven't been added to this trip.";
                TempData["messageType"] = "alert-danger";
                return RedirectToAction("Index");
            }

            ViewBag.Trip = trip;

            ViewBag.Items = await _db.Items
                                     .OrderBy(i => i.Name)
                                     .ToListAsync();

            ViewBag.IsParticipant = await IsTripMember(trip);
            ViewBag.IsOrganizer = IsTripOrganizer(trip);

            SetAccessRights();

            ViewBag.LastSummary = await _db.TripSummaries
                .Where(s => s.TripId == trip.Id)
                .OrderByDescending(s => s.CreatedAt)
                .FirstOrDefaultAsync();

            if (TempData.ContainsKey("message"))
            {
                ViewBag.Message = TempData["message"];
                ViewBag.Alert = TempData["messageType"];
            }

            return View(trip);
        }

        [HttpGet]
        public async Task<IActionResult> New()
        {
            Trip trip = new Trip();

            return View(trip);
        }

        [HttpPost]
        public async Task<IActionResult> New(Trip trip)
        {
            trip.OrganizerId = _userManager.GetUserId(User);

            if (ModelState.IsValid)
            {
                UserTrip userTrip = new UserTrip
                {
                    UserId = trip.OrganizerId,
                    Trip = trip,
                    JoinedAt = trip.CreatedAt
                };

                _db.Trips.Add(trip);
                _db.UsersTrips.Add(userTrip);
                await _db.SaveChangesAsync();
                TempData["message"] = "Trip successfully created.";
                TempData["messageType"] = "alert-success";
                return RedirectToAction("Index");
            }
            else
            {
                return View(trip);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            Trip? trip = await _db.Trips
                                  .Include(t => t.Organizer)
                                  .FirstOrDefaultAsync(t => t.Id == id);

            if (trip is null)
            {
                return NotFound();
            }

            if (IsTripOrganizer(trip) || User.IsInRole("Admin"))
            {
                return View(trip);
            }
            else
            {
                TempData["message"] = "You don't have the rights to edit this trip.";
                TempData["messageType"] = "alert-danger";
                return RedirectToAction("Index");
            }
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, Trip requestTrip)
        {
            Trip? trip = await _db.Trips.FindAsync(id);

            if (trip == null)
            {
                return NotFound();
            }

            if (!IsTripOrganizer(trip) && !User.IsInRole("Admin"))
            {
                TempData["message"] = "You don't have the rights to edit this trip.";
                TempData["messageType"] = "alert-danger";
                return RedirectToAction("Index");
            }

            if (ModelState.IsValid)
            {
                trip.Title = requestTrip.Title;
                trip.Destination = requestTrip.Destination;
                trip.Description = requestTrip.Description;
                trip.StartDate = requestTrip.StartDate;
                trip.EndDate = requestTrip.EndDate;
                trip.CreatedAt = requestTrip.CreatedAt;

                await _db.SaveChangesAsync();
                TempData["message"] = "Trip has been successfully edited.";
                TempData["messageType"] = "alert-success";
                return RedirectToAction("Show", new { id = trip.Id }); 
            }
            else
            {
                return View(requestTrip);
            }
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            Trip? trip = await _db.Trips.FindAsync(id);

            if (trip is null)
            {
                return NotFound();
            }

            if (!IsTripOrganizer(trip) && !User.IsInRole("Admin"))
            {
                TempData["message"] = "You don't have the rights to delete this trip.";
                TempData["messageType"] = "alert-danger";
                return RedirectToAction("Index");
            }

            // in momentul in care sterg un tip raman fisiere media in uploads
            var fileUrls = await _db.Activities
                .Where(a => a.TripId == id)
                .SelectMany(a => a.Media)
                .Select(m => m.Url)
                .ToListAsync();

            _db.Trips.Remove(trip);
            await _db.SaveChangesAsync();

            foreach (var url in fileUrls)
                _fileService.DeleteFile(url);
            
            
            TempData["message"] = "Trip has been successfully deleted.";
            TempData["messageType"] = "alert-success";
            return RedirectToAction("Index");
        }

        [HttpGet]
        public async Task<IActionResult> MyTrips()
        {
            var userId = _userManager.GetUserId(User);

            var trips = await _db.Trips
                           .Include(t => t.Organizer)
                           .Include(t => t.UsersTrips)
                           .Where(t => t.UsersTrips.Any(ut => ut.UserId == userId))
                           .ToListAsync();

            if (!trips.Any())
            {
                ViewBag.Message = "You haven't joined any trips yet.";
                ViewBag.Alert = "alert-info";
                return View();
            }

            ViewBag.Trips = trips;

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> AddItem(int tripId, string itemName)
        {
            var trip = await _db.Trips
                                .FirstOrDefaultAsync(t => t.Id == tripId);

            if (trip == null)
            {
                return NotFound();
            }

            if (!(await IsTripMember(trip)) && !IsTripOrganizer(trip))
            {
                return Forbid();
            }

            if (string.IsNullOrWhiteSpace(itemName))
            {
                TempData["message"] = "Item name is required.";
                TempData["messageType"] = "alert-danger";
                return RedirectToAction("Show", new { id = tripId });
            }

            var existingItem = await _db.Items.FirstOrDefaultAsync(i => i.Name.ToLower() == itemName.Trim().ToLower());

            Item item;
            if (existingItem != null)
            {
                item = existingItem;
            }
            else
            {
                item = new Item { Name = itemName.Trim() };
                _db.Items.Add(item);
                await _db.SaveChangesAsync();
            }

            bool alreadyInTrip = await _db.TripsItems.AnyAsync(ti => ti.TripId == tripId && ti.ItemId == item.Id);

            if (!alreadyInTrip)
            {
                var tripItem = new TripItem
                {
                    TripId = tripId,
                    ItemId = item.Id,
                    IsReady = false,
                    UserReadyId = null
                };

                _db.TripsItems.Add(tripItem);
                await _db.SaveChangesAsync();
            }

            return RedirectToAction("Show", new { id = tripId });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteItem(int tripId, int itemId)
        {
            var trip = await _db.Trips.FirstOrDefaultAsync(t => t.Id == tripId);

            if (trip == null)
            {
                return NotFound();
            }

            if (!IsTripOrganizer(trip) && !User.IsInRole("Admin"))
            {
                TempData["message"] = "Only the trip organizer can delete items.";
                TempData["messageType"] = "alert-danger";
                return RedirectToAction("Show", new { id = tripId });
            }

            var tripItem = await _db.TripsItems.FirstOrDefaultAsync(ti => ti.TripId == tripId && ti.ItemId == itemId);

            if (tripItem == null)
            {
                return NotFound();
            }

            _db.TripsItems.Remove(tripItem);
            await _db.SaveChangesAsync();

            bool isUsed = await _db.TripsItems.AnyAsync(ti => ti.ItemId == itemId);

            if (!isUsed)
            {
                var item = await _db.Items.FindAsync(itemId);
                if (item != null)
                {
                    _db.Items.Remove(item);
                    await _db.SaveChangesAsync();
                }
            }

            TempData["message"] = "Item removed from the trip.";
            TempData["messageType"] = "alert-success";
            return RedirectToAction("Show", new { id = tripId });
        }

        [HttpPost]
        public async Task<IActionResult> ToggleItemReady(int tripId, int itemId)
        {
            Trip? trip = await _db.Trips.FirstOrDefaultAsync(t => t.Id == tripId);

            if (trip is null)
            {
                return NotFound();
            }

            if (!(await IsTripMember(trip)) && !IsTripOrganizer(trip))
            {
                return Forbid();
            }

            TripItem? tripItem = await _db.TripsItems.FirstOrDefaultAsync(ti => ti.TripId == tripId && ti.ItemId == itemId);

            if (tripItem is null)
            {
                return NotFound();
            }

            tripItem.IsReady = !tripItem.IsReady;
            tripItem.UserReadyId = tripItem.IsReady ? _userManager.GetUserId(User) : null;

            await _db.SaveChangesAsync();

            return RedirectToAction("Show", new { id = tripId });
        }

        /// <summary>
        /// Helper function to check if the current user is the organizer of the trip parameter.
        /// </summary>
        /// <param name="trip">Trip to check for OrganizerId.</param>
        /// <returns>If the current user is the trip organizer.</returns>
        [NonAction]
        private bool IsTripOrganizer(Trip trip)
        {
            return _userManager.GetUserId(User) == trip.OrganizerId;
        }

        /// <summary>
        /// Helper function to check if the current logged in user is a member of a trip.
        /// </summary>
        /// <param name="trip">
        /// Trip to check if the user is a member or not.
        /// </param>
        /// <returns>
        /// True if the current logged in user is a member and false if the user is not a member.
        /// </returns>
        [NonAction]
        private async Task<bool> IsTripMember(Trip trip)
        {
            string? userId = _userManager.GetUserId(User);
            if (userId == null)
            {
                return false;
            }

            UserTrip? userTrip = await _db.UsersTrips
                            .Include(ut => ut.User)
                            .FirstOrDefaultAsync(ut => ut.UserId == userId && trip.Id == ut.TripId);

            return (userTrip != null);
        }

        /// <summary>
        /// Sets the access rights for displaying the edit and delete buttons for the Show View.
        /// </summary>
        private void SetAccessRights()
        {
            ViewBag.ShowButtons = false;

            Trip trip = ViewBag.Trip;

            if (IsTripOrganizer(trip))
            {
                ViewBag.ShowButtons = true;
            }

            ViewBag.CurrentUser = _userManager.GetUserId(User);

            ViewBag.IsAdmin = User.IsInRole("Admin");

            ViewBag.ShowParticipantsButton = IsTripMember(trip).Result || User.IsInRole("Admin");
        }

        [HttpPost]
        public async Task<IActionResult> GenerateSummary(int id, [FromServices] IAiSummaryService ai)
        {
            var trip = await _db.Trips.Include(t => t.Activities)
                                     .FirstOrDefaultAsync(t => t.Id == id);
            if (trip == null) return NotFound();

            if (trip.OrganizerId != _userManager.GetUserId(User) && !User.IsInRole("Admin"))
                return Forbid();

            var prompt = SummaryPromptBuilder.Build(trip);

            var last = await _db.TripSummaries
                .Where(s => s.TripId == trip.Id)
                .OrderByDescending(s => s.CreatedAt)
                .FirstOrDefaultAsync();

            if (!trip.Activities.Any() || last?.SourcePrompt == prompt)
            {
                TempData["SummaryInfo"] = "There are no recent updates for this trip.";
                return RedirectToAction("Show", new { id });
            }

            var result = await ai.GenerateSummaryAsync(prompt);

            if (result.Success)
            {
                _db.TripSummaries.Add(new TripSummary
                {
                    TripId = trip.Id,
                    Content = result.Summary,
                    SourcePrompt = prompt,
                    CreatedAt = DateTime.Now
                });
                await _db.SaveChangesAsync();
            }
            else
            {
                TempData["SummaryError"] = "The summary could not be generated. Please try again.";
            }

            return RedirectToAction("Show", new { id });
        }
    }
}
