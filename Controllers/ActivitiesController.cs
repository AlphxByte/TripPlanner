using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TripPlanner.Data;
using TripPlanner.Models;
using TripPlanner.ViewModels;
using TripPlanner.Services;
using Microsoft.AspNetCore.Authorization;



namespace TripPlanner.Controllers;

[Authorize]
public class ActivitiesController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<User> _userManager;
    private readonly IFileService _fileService;

    private readonly IWebHostEnvironment _env;

    // Procesează fișierele + linkurile; adaugă erorile în ModelState.
    // Returnează null dacă validarea a eșuat.
    
    public ActivitiesController(ApplicationDbContext context, UserManager<User> userManager,
        IFileService fileService, IWebHostEnvironment env) 
    {
        _context = context;
        _userManager = userManager;
        _fileService = fileService;
        _env = env;
    }

    private async Task<List<ActivityMedia>?> BuildMediaAsync(ActivityViewModel vm)
    {
        var media = new List<ActivityMedia>();
        if (vm.Images != null)
        {
            var allowed = new[] { ".jpg", ".jpeg", ".png", ".gif" };
            var folder = Path.Combine(_env.WebRootPath, "images");
            Directory.CreateDirectory(folder);

            foreach (var image in vm.Images.Where(f => f != null && f.Length > 0))
            {
                var extension = Path.GetExtension(image.FileName).ToLowerInvariant();
                if (!allowed.Contains(extension))
                {
                    ModelState.AddModelError("Images", "Sunt acceptate doar jpg, jpeg, png și gif.");
                    continue;
                }
                if (image.Length > 10 * 1024 * 1024)
                {
                    ModelState.AddModelError("Images", "Imaginea nu poate depăși 10 MB.");
                    continue;
                }

                var fileName = Guid.NewGuid() + extension;
                using (var stream = new FileStream(Path.Combine(folder, fileName), FileMode.Create))
                {
                    await image.CopyToAsync(stream);
                }

                media.Add(new ActivityMedia
                {
                    MediaType = MediaType.Image,
                    Url = "/images/" + fileName,
                    OriginalName = Path.GetFileName(image.FileName)
                });
            }
        }
            if (!ModelState.IsValid) return null;
            return media;
        }





    [HttpGet]
    public async Task<IActionResult> New(int tripId)
    {
        var trip = await _context.Trips.FindAsync(tripId);
        if (trip == null) return NotFound();

        if (trip.OrganizerId != _userManager.GetUserId(User))
            return Forbid();

        return View(new ActivityViewModel
        {
            TripId = tripId,
            StartDate = DateTime.Now,
            EndDate = DateTime.Now.AddHours(1)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> New(ActivityViewModel vm)
    {
        Console.WriteLine($"[DEBUG] New POST intrat. Images={vm.Images?.Count}, ModelState.IsValid={ModelState.IsValid}");

        var trip = await _context.Trips.FindAsync(vm.TripId);
        if (trip == null) return NotFound();

        var userId = _userManager.GetUserId(User);
        if (trip.OrganizerId != userId) return Forbid();

        if (!ModelState.IsValid) return View(vm);

        var media = await BuildMediaAsync(vm);
        if (media == null) return View(vm);

        var activity = new Activity
        {
            Title = vm.Title,
            Description = vm.Description,
            StartDate = vm.StartDate,
            EndDate = vm.EndDate,
            Status = ActivityStatus.ToDo,
            TripId = vm.TripId,
            OrganizerId = userId!,
            Media = media
        };

        _context.Activities.Add(activity);
        await _context.SaveChangesAsync();

        return RedirectToAction("Show", "Trips", new { id = vm.TripId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var activity = await _context.Activities
            .Include(a => a.Media)
            .FirstOrDefaultAsync(a => a.Id == id.Value);
        if (activity == null) return NotFound();

        if (activity.OrganizerId != _userManager.GetUserId(User)) return Forbid();

        var vm = new ActivityViewModel
        {
            Id = activity.Id,
            TripId = activity.TripId,
            Title = activity.Title,
            Description = activity.Description,
            StartDate = activity.StartDate,
            EndDate = activity.EndDate,
            Status = activity.Status,
            MediaUrlsInput = string.Join("\n", activity.Media
                .Where(m => m.MediaType == MediaType.EmbeddedVideo)
                .Select(m => m.Url))
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ActivityViewModel vm)
    {
        if (id != vm.Id) return NotFound();

        var activity = await _context.Activities
            .Include(a => a.Media)
            .FirstOrDefaultAsync(a => a.Id == id);
        if (activity == null) return NotFound();

        if (activity.OrganizerId != _userManager.GetUserId(User)) return Forbid();

        if (!ModelState.IsValid) return View(vm);

        activity.Title = vm.Title;
        activity.Description = vm.Description;
        activity.StartDate = vm.StartDate;
        activity.EndDate = vm.EndDate;
        activity.Status = vm.Status; 

        // Înlocuim linkurile embed cu cele din formular
        var oldEmbeds = activity.Media.Where(m => m.MediaType == MediaType.EmbeddedVideo).ToList();
        _context.ActivityMedia.RemoveRange(oldEmbeds);
        foreach (var url in vm.GetMediaUrls())
        {
            activity.Media.Add(new ActivityMedia
            {
                MediaType = MediaType.EmbeddedVideo,
                Url = url,
                ActivityId = activity.Id,
                UploadedAt = DateTime.UtcNow
            });
        }

        // ← NOU: adăugăm fișierele noi încărcate (imagini + video), fără a le suprascrie pe cele vechi
        var newFiles = await BuildMediaAsync(new ActivityViewModel
        {
            Images = vm.Images,
            Videos = vm.Videos
        });
        if (newFiles != null)
        {
            foreach (var m in newFiles.Where(m => m.MediaType != MediaType.EmbeddedVideo))
                activity.Media.Add(m);
        }

        await _context.SaveChangesAsync();
        return RedirectToAction("Show", "Trips", new { id = activity.TripId });
    }

    
    [HttpGet]
    public async Task<IActionResult> Show(int id)
    {
        var activity = await _context.Activities
            .Include(a => a.Media)
            .Include(a => a.Trip)
            .Include(a=> a.Comments)
                .ThenInclude(c => c.User)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (activity == null) return NotFound();

        var currentUserId = _userManager.GetUserId(User);
        var isOrganizer = activity.Trip!.OrganizerId == currentUserId;
        var isMember = isOrganizer || await _context.UsersTrips
            .AnyAsync(ut => ut.TripId == activity.TripId && ut.UserId == currentUserId);


        ViewBag.IsOrganizer = isOrganizer;
        ViewBag.CanComment = isMember;
        ViewBag.CurrentUserId = currentUserId;

        return View(activity);
  
    }



    [HttpGet]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var activity = await _context.Activities
            .Include(a => a.Trip)
            .FirstOrDefaultAsync(a => a.Id == id.Value);
        if (activity == null) return NotFound();

        if (activity.Trip!.OrganizerId != _userManager.GetUserId(User)) return Forbid();

        return View(activity);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var activity = await _context.Activities
            .Include(a => a.Trip)
            .FirstOrDefaultAsync(a => a.Id == id);
        if (activity == null) return NotFound();

        if (activity.Trip!.OrganizerId != _userManager.GetUserId(User)) return Forbid();

        _context.Activities.Remove(activity);
        await _context.SaveChangesAsync();

        return RedirectToAction("Show", "Trips", new { id = activity.TripId });
    }

    [HttpGet]
    public async Task<IActionResult> Assign(int id)
    {
        var activity = await _context.Activities
            .Include(a => a.AssignedUsers)
            .FirstOrDefaultAsync(a => a.Id == id);
        if (activity == null) return NotFound();

        if (activity.OrganizerId != _userManager.GetUserId(User)) return Forbid();

        var participants = await _context.UsersTrips
            .Where(ut => ut.TripId == activity.TripId)
            .Include(ut => ut.User)
            .ToListAsync();

        var assignedIds = activity.AssignedUsers.Select(ua => ua.UserId).ToHashSet();

        var vm = new AssignActivityViewModel
        {
            ActivityId = activity.Id,
            ActivityTitle = activity.Title,
            TripId = activity.TripId,
            participants = participants.Select(p => new ParticipantOption
            {
                UserId = p.UserId!,
                DisplayName = p.User?.DisplayName ?? p.User?.UserName ?? "necunoscut",
                IsAssigned = assignedIds.Contains(p.UserId!)
            }).ToList()
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Assign(int id, List<string>? selectedUserIds)
    {
        var activity = await _context.Activities
            .Include(a => a.AssignedUsers)
            .FirstOrDefaultAsync(a => a.Id == id);
        if (activity == null) return NotFound();

        if (activity.OrganizerId != _userManager.GetUserId(User)) return Forbid();

        selectedUserIds ??= new List<string>();

        // S2-15: acceptăm doar userii care chiar sunt participanți ai călătoriei,
        // indiferent ce ar fi trimis manual în request
        var validParticipantIds = await _context.UsersTrips
            .Where(ut => ut.TripId == activity.TripId)
            .Select(ut => ut.UserId!)
            .ToListAsync();

        var toAssign = selectedUserIds.Where(uid => validParticipantIds.Contains(uid)).ToHashSet();
        var currentlyAssigned = activity.AssignedUsers.Select(ua => ua.UserId).ToHashSet();

        var toRemove = activity.AssignedUsers.Where(ua => !toAssign.Contains(ua.UserId)).ToList();
        _context.UserActivities.RemoveRange(toRemove);

        foreach (var uid in toAssign.Except(currentlyAssigned))
        {
            _context.UserActivities.Add(new UserActivity
            {
                ActivityId = activity.Id,
                UserId = uid,
                AssignedAt = DateTime.UtcNow
            });
        }

        await _context.SaveChangesAsync();
        return RedirectToAction("Show", new { id = activity.Id });
    }


    [HttpGet]
    public async Task<IActionResult> MyActivities()
    {
        var userId = _userManager.GetUserId(User);

        var activities = await _context.Activities
             .Include(a => a.Trip)
            .Where(a => a.AssignedUsers.Any(ua => ua.UserId == userId))
            .Where(a => _context.UsersTrips.Any(ut => ut.UserId == userId && ut.TripId == a.TripId))
            .OrderBy(a => a.StartDate)
            .ToListAsync();

        if (!activities.Any())
        {
            ViewBag.Message = "You haven't been assigned to any activities yet.";
            ViewBag.Alert = "alert-info";
        }

        return View(activities);
    }
}