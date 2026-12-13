using System.ComponentModel.DataAnnotations;

namespace TripPlanner.Models;

public class UserActivity
{
    // PK compusă: (ActivityId, UserId)
    public int ActivityId { get; set; }
    public string UserId { get; set; } = string.Empty;

    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;

    // Navigații
    public Activity Activity { get; set; } = null!;
    public User User { get; set; } = null!;
}