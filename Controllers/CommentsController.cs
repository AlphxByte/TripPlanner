using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TripPlanner.Data;
using TripPlanner.Models;
using TripPlanner.ViewModels;

namespace TripPlanner.Controllers;

[Authorize]
public class CommentsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<User> _userManager;

    public CommentsController(ApplicationDbContext context, UserManager<User> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // Organizator SAU participant la trip-ul activității
    private async Task<bool> CanAccessAsync(Activity activity, string userId)
    {
        if (activity.Trip!.OrganizerId == userId) return true;

        return await _context.UsersTrips
            .AnyAsync(ut => ut.TripId == activity.TripId && ut.UserId == userId);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CommentViewModel vm)
    {
        var activity = await _context.Activities
            .Include(a => a.Trip)
            .FirstOrDefaultAsync(a => a.Id == vm.ActivityId);
        if (activity == null) return NotFound();

        var userId = _userManager.GetUserId(User)!;
        if (!await CanAccessAsync(activity, userId)) return Forbid();

        if (!string.IsNullOrWhiteSpace(vm.Content))
        {
            _context.Comments.Add(new Comment
            {
                Content = vm.Content,
                UserId = userId,
                ActivityId = vm.ActivityId,
                CreatedAt = DateTime.UtcNow
            });
            await _context.SaveChangesAsync();
        }

        return RedirectToAction("Show", "Activities", new { id = vm.ActivityId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, int activityId)
    {
        var comment = await _context.Comments
            .FirstOrDefaultAsync(c => c.Id == id && c.ActivityId == activityId);
        if (comment == null) return NotFound();

        if (comment.UserId != _userManager.GetUserId(User)) return Forbid();

        return View(new CommentViewModel
        {
            Id = comment.Id,
            ActivityId = comment.ActivityId,
            Content = comment.Content
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(CommentViewModel vm)
    {
        var comment = await _context.Comments
            .FirstOrDefaultAsync(c => c.Id == vm.Id && c.ActivityId == vm.ActivityId);
        if (comment == null) return NotFound();

        if (comment.UserId != _userManager.GetUserId(User)) return Forbid();
        if (!ModelState.IsValid) return View(vm);

        comment.Content = vm.Content;
        comment.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return RedirectToAction("Show", "Activities", new { id = comment.ActivityId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, int activityId)
    {
        var comment = await _context.Comments
            .Include(c => c.Activity)
                .ThenInclude(a => a.Trip)
            .FirstOrDefaultAsync(c => c.Id == id && c.ActivityId == activityId);
        if (comment == null) return NotFound();

        var userId = _userManager.GetUserId(User);
        var isAuthor = comment.UserId == userId;
        var isOrganizer = comment.Activity.Trip!.OrganizerId == userId;
        if (!isAuthor && !isOrganizer) return Forbid();

        _context.Comments.Remove(comment);
        await _context.SaveChangesAsync();

        return RedirectToAction("Show", "Activities", new { id = activityId });
    }
}