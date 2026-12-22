using System.ComponentModel.DataAnnotations;

namespace TripPlanner.Models;

public class Comment
{
    // PK compusă: (Id, ActivityId) - configurată în DbContext
    public int Id { get; set; }

    [Required(ErrorMessage = "Comentariul nu poate fi gol")]
    [StringLength(2000)]
    public string Content { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public string UserId { get; set; } = string.Empty;
    public User User { get; set; } = null!;

    public int ActivityId { get; set; }
    public Activity Activity { get; set; } = null!;
}