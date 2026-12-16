using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TripPlanner.Data;
using TripPlanner.Models;
using TripPlanner.ViewModels;
using TripPlanner.Services;


namespace TripPlanner.Controllers;


public class ActivitiesController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<User> _userManager;
    private readonly IFileService _fileService;

    public ActivitiesController(ApplicationDbContext context, UserManager<User> userManager,
        IFileService fileService) 
    {
        _context = context;
        _userManager = userManager;
        _fileService = fileService;
    }

    [HttpGet]
    public async Task<IActionResult> New(int tripId)
    {
        var trip = await _context.Trips.FindAsync(tripId);
        if (trip == null) return NotFound();

        if (trip.OrganizerId != _userManager.GetUserId(User))
            return Forbid();

        return View(new ActivityViewModel { TripId = tripId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> New(ActivityViewModel vm)
    {
        var trip = await _context.Trips.FindAsync(vm.TripId);
        if (trip == null) return NotFound();

        var userId = _userManager.GetUserId(User);
        if (trip.OrganizerId != userId) return Forbid();

        if (!ModelState.IsValid) return View(vm);

        var media = new List<ActivityMedia>();

        foreach (var link in vm.GetMediaUrls())
        {
            var embedUrl = MediaLinkParser.ToEmbedUrl(link);
            if (embedUrl == null)
            {
                ModelState.AddModelError("MediaUrlsInput",
                    $"Link nesuportat: {link}. Acceptăm doar YouTube și Vimeo.");
                continue;
            }

            media.Add(new ActivityMedia
            {
                MediaType = MediaType.EmbeddedVideo,
                Url = embedUrl,
                UploadedAt = DateTime.UtcNow
            });
        }

        if (!ModelState.IsValid) return View(vm);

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
        //var newFiles = await BuildMediaAsync(new ActivityViewModel
        //{
        //    Images = vm.Images,
        //    Videos = vm.Videos
        //});
        //if (newFiles != null)
        //{
        //    foreach (var m in newFiles.Where(m => m.MediaType != MediaType.EmbeddedVideo))
        //        activity.Media.Add(m);
        //}

        //await _context.SaveChangesAsync();
        return RedirectToAction("Show", "Trips", new { id = activity.TripId });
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

}