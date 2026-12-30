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

        foreach (var url in vm.GetMediaUrls())
        {
            if (url.Length > 500 || MediaLinkParser.ToEmbedUrl(url) == null)
                ModelState.AddModelError("MediaUrlsInput", $"Unsupported link: {url}");
            else
                media.Add(new ActivityMedia { MediaType = MediaType.EmbeddedVideo, Url = url });
        }
        if (!ModelState.IsValid) return null;

        foreach (var image in vm.Images ?? new())
            Add(await _fileService.SaveImageAsync(image), MediaType.Image, "Images");

        foreach (var video in vm.Videos ?? new())
            Add(await _fileService.SaveVideoAsync(video), MediaType.UploadedVideo, "Videos");

        if (ModelState.IsValid) return media;

        DeleteFiles(media);
        return null;

        void Add(FileUploadResult result, MediaType type, string field)
        {
            if (result.Success)
                media.Add(new ActivityMedia
                {
                    MediaType = type,
                    Url = result.Url!,
                    OriginalName = result.OriginalName
                });
            else
                ModelState.AddModelError(field, result.Error!);
        }
    }

    private void DeleteFiles(IEnumerable<ActivityMedia> media)
    {
        foreach (var m in media) _fileService.DeleteFile(m.Url);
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
    public async Task<IActionResult> Edit(int id, ActivityViewModel vm)
    {
        if (id != vm.Id) return NotFound();

        var activity = await _context.Activities
            .Include(a => a.Media)
            .FirstOrDefaultAsync(a => a.Id == id);
        if (activity == null) return NotFound();

        if (activity.OrganizerId != _userManager.GetUserId(User)) return Forbid();

        if (!ModelState.IsValid) return View(vm);

        var hasFiles = activity.Media.Any(m => m.MediaType != MediaType.EmbeddedVideo);
        var newMedia = await BuildMediaAsync(vm);
        if (newMedia == null) return View(vm);

        if (!hasFiles && newMedia.Count == 0)
        {
            ModelState.AddModelError("MediaUrlsInput", "Add at least one link, image or video.");
            return View(vm);
        }

        activity.Title = vm.Title;
        activity.Description = vm.Description;
        activity.StartDate = vm.StartDate;
        activity.EndDate = vm.EndDate;
        activity.Status = vm.Status;

        _context.ActivityMedia.RemoveRange(
            activity.Media.Where(m => m.MediaType == MediaType.EmbeddedVideo).ToList());
        foreach (var m in newMedia) activity.Media.Add(m);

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

        ViewBag.CanChangeStatus = await CanChangeStatusAsync(activity);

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
            .Include(a => a.Media)
            .FirstOrDefaultAsync(a => a.Id == id);
        if (activity == null) return NotFound();

        if (activity.Trip!.OrganizerId != _userManager.GetUserId(User)) return Forbid();

        var files = activity.Media.ToList();

        _context.Activities.Remove(activity);
        await _context.SaveChangesAsync();
        DeleteFiles(files);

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
    [HttpPost]
    public async Task<IActionResult> ChangeStatus(int id, ActivityStatus status)
    {
        var activity = await _context.Activities
            .Include(a => a.Trip)
            .FirstOrDefaultAsync(a => a.Id == id);
        if (activity == null) return NotFound();

        if (!await CanChangeStatusAsync(activity)) return Forbid();
        if (!ModelState.IsValid || !Enum.IsDefined(status)) return BadRequest();

        activity.Status = status;
        await _context.SaveChangesAsync();

        return RedirectToAction("Show", new { id });
    }

    // Organizer: any activity. Member: only activities assigned to them.
    private async Task<bool> CanChangeStatusAsync(Activity activity)
    {
        var userId = _userManager.GetUserId(User);
        if (activity.Trip!.OrganizerId == userId) return true;

        return await _context.UserActivities
                .AnyAsync(ua => ua.ActivityId == activity.Id && ua.UserId == userId)
            && await _context.UsersTrips
                .AnyAsync(ut => ut.TripId == activity.TripId && ut.UserId == userId);
    }
}